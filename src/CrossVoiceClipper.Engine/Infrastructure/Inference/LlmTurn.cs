namespace CrossVoiceClipper.Engine.Infrastructure.Inference;

/// <summary>M8 (study §1.5): the turn in front of the language model. llama-server has one slot, so a second request sent to it would wait inside
/// it with its own two minutes running; here requests wait for their turn before they are sent. One at a time; a person's (a question, the
/// Compositor) goes before the queue's next batch, and each in the order it came. A request that is cancelled while it waits leaves the
/// line at once.</summary>
internal sealed class LlmTurn
{
    /// <summary>A person waits for it: the assistant's questions and the Compositor's requests.</summary>
    public const bool Person = true;
    /// <summary>The extraction queue's own requests: classification, checks, translations and the automatic composition.</summary>
    public const bool Queue = false;

    readonly object _sync = new();
    readonly LinkedList<Waiting> _people = [], _queue = [];
    bool _busy, _busyWithPerson;

    sealed class Waiting(bool person)
    {
        public readonly bool Person = person;
        public readonly TaskCompletionSource<bool> Mine = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    /// <summary>Whether the request going on now is the extraction queue's: what a waiting question is waiting for.</summary>
    public bool QueueWorking
    {
        get { lock (_sync) return _busy && !_busyWithPerson; }
    }

    /// <summary>Whether a request is going on.</summary>
    public bool Busy
    {
        get { lock (_sync) return _busy; }
    }

    /// <summary>Requests waiting for their turn.</summary>
    public int Count
    {
        get { lock (_sync) return _people.Count + _queue.Count; }
    }

    /// <summary>Waits for the turn and holds it until the answer is disposed.</summary>
    public async Task<IDisposable> EnterAsync(bool person, CancellationToken cancellation)
    {
        cancellation.ThrowIfCancellationRequested();
        LinkedListNode<Waiting> node;
        lock (_sync)
        {
            if (!_busy)
            {
                (_busy, _busyWithPerson) = (true, person);
                return new Held(this);
            }
            node = (person ? _people : _queue).AddLast(new Waiting(person));
        }
        using var registration = cancellation.Register(() =>
        {
            lock (_sync)
            {
                // Already given its turn: it goes on, and the request itself sees the cancellation.
                if (node.List is null) return;
                node.List.Remove(node);
            }
            node.Value.Mine.TrySetCanceled(cancellation);
        });
        await node.Value.Mine.Task.ConfigureAwait(false);
        return new Held(this);
    }

    void Leave()
    {
        Waiting? next;
        lock (_sync)
        {
            next = _people.First?.Value ?? _queue.First?.Value;
            if (next is null)
            {
                _busy = false;
                return;
            }
            (next.Person ? _people : _queue).RemoveFirst();
            _busyWithPerson = next.Person;
        }
        next.Mine.TrySetResult(true);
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
