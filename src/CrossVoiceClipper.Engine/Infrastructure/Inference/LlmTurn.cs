namespace CrossVoiceClipper.Engine.Infrastructure.Inference;

/// <summary>M8 (study §1.5): the turn in front of the language model. A request sent while llama-server is busy would wait inside it with its
/// own two minutes running; here requests wait for their turn before they are sent. A person's (a question, the Compositor) goes before the
/// queue's next one, and each in the order it came. A request that is cancelled while it waits leaves the line at once.
/// Every request goes alone, except the classifier's, which are short: up to <see cref="Together"/> of those are answered at the same time.</summary>
internal sealed class LlmTurn
{
    /// <summary>A person waits for it: the assistant's questions and the Compositor's requests.</summary>
    public const bool Person = true;
    /// <summary>The extraction queue's own requests: classification, checks, translations and the automatic composition.</summary>
    public const bool Queue = false;

    readonly object _sync = new();
    readonly LinkedList<Waiting> _people = [], _queue = [];
    int _going, _together = 1;
    bool _goingPerson, _goingTogether;

    sealed class Waiting(bool person, bool together)
    {
        public readonly bool Person = person, Together = together;
        public readonly TaskCompletionSource<bool> Mine = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    /// <summary>How many of the classifier's requests the loaded model answers at the same time (<see cref="LlmContext.Together"/>); 1 while
    /// none is loaded, so the first one loads it alone.</summary>
    public int Together
    {
        get { lock (_sync) return _together; }
        set
        {
            List<Waiting> admitted;
            lock (_sync)
            {
                _together = Math.Max(1, value);
                admitted = Admit();
            }
            Start(admitted);
        }
    }

    /// <summary>Whether what is going on now is the extraction queue's: what a waiting question is waiting for.</summary>
    public bool QueueWorking
    {
        get { lock (_sync) return _going > 0 && !_goingPerson; }
    }

    /// <summary>Whether a request is going on.</summary>
    public bool Busy
    {
        get { lock (_sync) return _going > 0; }
    }

    /// <summary>Requests waiting for their turn.</summary>
    public int Count
    {
        get { lock (_sync) return _people.Count + _queue.Count; }
    }

    /// <summary>Waits for the turn and holds it until the answer is disposed. <paramref name="together"/>: a request of the queue's that may be
    /// answered beside others like it.</summary>
    public async Task<IDisposable> EnterAsync(bool person, CancellationToken cancellation, bool together = false)
    {
        cancellation.ThrowIfCancellationRequested();
        var mine = new Waiting(person, together && !person);
        LinkedListNode<Waiting> node;
        List<Waiting> admitted;
        lock (_sync)
        {
            node = (person ? _people : _queue).AddLast(mine);
            admitted = Admit();
        }
        Start(admitted);
        using var registration = cancellation.Register(() =>
        {
            List<Waiting> next;
            lock (_sync)
            {
                // Already given its turn: it goes on, and the request itself sees the cancellation.
                if (node.List is null) return;
                node.List.Remove(node);
                // The ones behind it may have been waiting only for it.
                next = Admit();
            }
            mine.Mine.TrySetCanceled(cancellation);
            Start(next);
        });
        await mine.Mine.Task.ConfigureAwait(false);
        return new Held(this);
    }

    /// <summary>Gives the turn to the first of the line, and to the ones after it while they can go together; nobody passes the first.
    /// Called inside the lock; the ones admitted start outside it.</summary>
    List<Waiting> Admit()
    {
        var admitted = new List<Waiting>();
        while ((_people.First ?? _queue.First) is { } first)
        {
            var next = first.Value;
            if (_going > 0 && !(next.Together && _goingTogether && _going < _together)) break;
            first.List!.Remove(first);
            _going++;
            (_goingPerson, _goingTogether) = (next.Person, next.Together);
            admitted.Add(next);
        }
        return admitted;
    }

    static void Start(List<Waiting> admitted)
    {
        foreach (var one in admitted) one.Mine.TrySetResult(true);
    }

    void Leave()
    {
        List<Waiting> admitted;
        lock (_sync)
        {
            _going--;
            admitted = Admit();
        }
        Start(admitted);
    }

    sealed class Held(LlmTurn turn) : IDisposable
    {
        int _left;
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _left, 1) == 0) turn.Leave();
        }
    }
}
