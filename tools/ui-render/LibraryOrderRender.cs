using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.UiRender;

/// <summary>227 A: the Library ordered by a header, the Desktop's part, on 70.000 synthetic clips (six characters, eight categories, doubtful
/// clips with their reasons, sounds without words, a few without a character or a category). Each header goes through its three clicks by its
/// own command: the rows must be in its order, the chosen clip stays chosen, the table still lays out only the rows in view, and each click is
/// timed. A refresh of the whole Library while ordered is timed too, and the project must keep the order through the real Host. Shots of the
/// table ordered by Personaje, in Spanish and English. Problems go to problems.txt and make the run fail.</summary>
sealed partial class Renderer
{
    public async Task<int> RunLibraryOrderAsync()
    {
        Directory.CreateDirectory(output);
        var bindings = new BindingErrors();
        PresentationTraceSources.DataBindingSource.Listeners.Add(bindings);
        PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
        var data = Path.Combine(_temp, "data");
        _data = data;
        _connection = new HostConnection(data);
        var fakes = new VoiceFakes();
        var host = HostApp.Build(new ClipperHostOptions { PipeName = _connection.PipeName, Engine = fakes.Options(data) });
        await host.StartAsync();
        try
        {
            await Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, Path.Combine(_temp, "Biblioteca")));
            Loc.Instance.SetLanguage(Languages.Spanish);
            _shell = new ShellViewModel(_connection, new Dialogs());
            Attach(new MainWindow { DataContext = _shell });
            var id = (await Client.CreateProjectAsync("Patrulla Galáctica", "game-communication")).Id;
            await CheckBelowAsync((await Client.CreateProjectAsync("Estación Boreal", "game-communication")).Id);
            await CheckSceneLinesAsync((await Client.CreateProjectAsync("Taller", "game-communication")).Id);
            await CheckOrderAsync(id);
        }
        finally
        {
            _source?.Dispose();
            await host.StopAsync();
            await host.DisposeAsync();
            PresentationTraceSources.DataBindingSource.Listeners.Remove(bindings);
            try { Directory.Delete(_temp, recursive: true); } catch (IOException) { }
        }
        _problems.AddRange(bindings.Errors.Distinct().Select(e => "binding: " + e));
        File.WriteAllLines(Path.Combine(output, "problems.txt"), _problems);
        Console.WriteLine(_problems.Count == 0 ? "no problems" : "problems:\n" + string.Join("\n", _problems));
        return _problems.Count == 0 ? 0 : 1;
    }

    /// <summary>«Aprobar y siguiente» and «Rechazar» with the table ordered by Estado, and «Aprobar y siguiente» in «Dudosos», which the approved
    /// clip leaves: the clip that was below the decided one is chosen, also when the Library is read again, with the decided clip already in its
    /// new place or out of the list, before the decision's own answer arrives. One that leaves is not the first, since the list's first is what a
    /// clip that leaves gives way to. The Host of these renders holds no clips, so the check answers those two calls itself, when it wants to;
    /// the rest goes to the Host.</summary>
    async Task CheckBelowAsync(Guid id)
    {
        var project = await ProjectTabAsync(id, p => p.IsLibraryTab = true);
        var library = project.Library;
        library.AudioSource = (_, _, length, _) => Task.FromResult(new byte[Math.Max(0, length) * 96]);
        library.CopyAudio = (_, _, length, _) => Task.FromResult(new byte[Math.Max(0, length) * 96]);
        var voice = Guid.NewGuid();
        var item = Guid.NewGuid();
        ClipDto Clip(int i, ClipState state) => new($"below-{i}", item, "S01E01", "Temporada 1", ClipKind.Speech, 1000L * i, 1000L * i + 900, $"Línea {i}", null, voice, "Kael", false,
            "yes", "Sí", null, state, state == ClipState.Pending ? [ClipReasons.All[0]] : [], "Qwen", true, 900, DateTimeOffset.UnixEpoch);
        ClipLibraryDto Library(long revision, IReadOnlyList<ClipDto> clips) => new(id, clips.Count(c => c.State != ClipState.Rejected),
            clips.Count(c => c.State == ClipState.Published), clips.Count(c => c.State == ClipState.Pending), clips, [new ClipOptionDto(voice.ToString("D"), "Kael", 1)],
            [new ClipOptionDto("yes", "Sí", 1)], Rejected: clips.Count(c => c.State == ClipState.Rejected), Revision: revision, CategoryChoices: [new ClipCategoryChoiceDto("yes", "Sí", "speech")]);

        var field = typeof(HostClient).GetField("_http", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var own = (HttpClient)field.GetValue(Client)!;
        var held = new HeldDecisions((HttpMessageHandler)typeof(HttpMessageInvoker).GetField("_handler", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(own)!);
        field.SetValue(Client, new HttpClient(held) { BaseAddress = own.BaseAddress, Timeout = own.Timeout });
        try
        {
            library.StateHeader.ClickCommand.Execute(null);
            await Settle(300);
            var revision = 100L;
            foreach (var (approve, doubtful, composed) in new[] { (true, false, false), (false, false, false), (true, true, false), (true, true, true) })
            foreach (var again in new[] { false, true })
            {
                var name = $"library order: {(approve ? "approve" : "reject")}{(composed ? " a composed line" : "")}{(doubtful ? " in Dudosos" : "")}{(again ? ", read again before the answer" : "")}";
                var before = Enumerable.Range(0, 7).Select(i => Clip(i, i is 2 or 4 or 5 ? ClipState.Pending : ClipState.Published)).ToList();
                // A composed line without a category gets it with its approval, which also changes what its editor starts from.
                if (composed) before = [.. before.Select(c => c.State == ClipState.Pending ? c with { ItemId = Guid.Empty, Composed = true, CategoryId = null, CategoryName = null } : c)];
                library.Apply(Library(++revision, before));
                if (doubtful) library.IsPending = true;
                else library.IsAll = true;
                await Settle(300);
                if (library.Order.Column != LibraryColumns.State || library.Rows.Count != (doubtful ? 3 : 7) || library.Rows[0].Dto.State != ClipState.Pending)
                {
                    _problems.Add($"{name}: the table is not ordered by state");
                    return;
                }
                var at = approve && !doubtful ? 0 : 1;
                library.Selected = library.Rows[at];
                await Settle(300);
                var (decided, below) = (library.Rows[at].Id, library.Rows[at + 1].Id);
                var after = before.Select(c => c.Id == decided ? c with { State = approve ? ClipState.Published : ClipState.Rejected, Reasons = [], Reviewed = true, CategoryId = "yes", CategoryName = "Sí" } : c).ToList();
                held.Answer = new TaskCompletionSource<ClipChangeDto>(TaskCreationOptions.RunContinuationsAsynchronously);
                var detail = library.Detail!;
                if (composed) detail.ComposedCategory = "yes";
                var deciding = approve ? library.SaveAsync(detail) : library.RejectAsync(detail);
                await Settle(200);
                var left = Library(++revision, after);
                if (again)
                {
                    library.Apply(left);
                    await Settle(200);
                    if (library.Rows.ToList().FindIndex(r => r.Id == decided) == at) _problems.Add($"{name}: the decided clip did not leave its place");
                }
                held.Answer.SetResult(new ClipChangeDto(left, [decided]));
                await deciding;
                await Settle(300);
                if (detail.HasSaveError) _problems.Add($"{name}: the decision failed");
                if (library.Selected?.Id != below) _problems.Add($"{name}: the chosen clip is {library.Selected?.Id}, not {below}, the one that was below {decided}");
            }
            Console.WriteLine("library order: the clip below after a decision checked");
        }
        finally { field.SetValue(Client, own); }
        project.IsSummaryTab = true;
        _shell.ShowProjects();
        await Settle(300);
    }

    /// <summary>Answers a clip's save and rejection with <see cref="Answer"/>, once it is given; every other call goes on to the Host.</summary>
    sealed class HeldDecisions(HttpMessageHandler host) : DelegatingHandler(host)
    {
        public TaskCompletionSource<ClipChangeDto> Answer { get; set; } = new();

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellation)
        {
            var path = request.RequestUri!.AbsolutePath;
            if (request.Method != HttpMethod.Post || !path.Contains("/clips/") || !(path.EndsWith("/save") || path.EndsWith("/reject"))) return await base.SendAsync(request, cancellation);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(await Answer.Task.WaitAsync(cancellation), options: HostClient.Json) };
        }
    }

    /// <summary>D317: the detail of a line joined inside one scene, with a pause and inside a word: its second part says how it is joined, and
    /// neither has other takes nor edges to move.</summary>
    async Task CheckSceneLinesAsync(Guid id)
    {
        var project = await ProjectTabAsync(id, p => p.IsLibraryTab = true);
        var library = project.Library;
        library.AudioSource = (_, _, length, _) => Task.FromResult(new byte[Math.Max(0, length) * 96]);
        library.CopyAudio = (_, _, length, _) => Task.FromResult(new byte[Math.Max(0, length) * 96]);
        var (voice, item) = (Guid.NewGuid(), Guid.NewGuid());
        ComposedPieceDto Piece(long start, long end, string text, string context, string? join) => new(item, "S01E01", "Temporada 1", start, end, text, context, false, 0,
            [new ComposedTakeDto(item, "S01E01", start, end, context)], text.ToLowerInvariant(), join);
        ClipDto Line(string clip, string text, params ComposedPieceDto[] pieces) => new(clip, Guid.Empty, "", "", ClipKind.Speech, 0, 3200, text, null, voice, "Kael", false,
            "yes", "Sí", null, ClipState.Pending, [], "Qwen", true, 3200, DateTimeOffset.UnixEpoch) { Composed = true, Pieces = pieces };
        List<ClipDto> clips =
        [
            Line("scene-pause", "Apaga el motor. Nadie sale de aquí.", Piece(61_000, 62_300, "Apaga el motor.", "Apaga el motor.", null),
                Piece(74_000, 75_500, "Nadie sale de aquí.", "Nadie sale de aquí.", "pause")),
            Line("scene-word", "Quiero la nave lista antes de comer.", Piece(80_000, 81_100, "Quiero la", "Quiero la llave.", null),
                Piece(92_000, 94_000, "nave lista antes de comer.", "Dejad la nave lista antes de comer.", "word")),
        ];
        library.Apply(new ClipLibraryDto(id, 2, 0, 2, clips, [new ClipOptionDto(voice.ToString("D"), "Kael", 2)], [new ClipOptionDto("yes", "Sí", 2)], Revision: 100, Composed: 2,
            CategoryChoices: [new ClipCategoryChoiceDto("yes", "Sí", "speech")]));
        foreach (var language in new[] { Languages.Spanish, Languages.English })
        {
            Loc.Instance.SetLanguage(language);
            foreach (var row in library.Rows.ToList())
            {
                library.Selected = row;
                await Settle(400);
                var pieces = library.Detail!.Pieces;
                var join = row.Id == "scene-pause" ? Loc.Text("Clips.Composed.JoinPause") : Loc.Format("Clips.Composed.JoinWord", ("word", "nave"));
                if (pieces.Count != 2 || pieces[1].TakeText != join || pieces.Any(p => p.HasEdges || p.HasTakes))
                    _problems.Add($"D317 ({language}): {row.Id}: {string.Join(" | ", pieces.Select(p => p.TakeText))}");
                Shot($"D317-{row.Id}-{language}");
            }
        }
        Loc.Instance.SetLanguage(Languages.Spanish);
        project.IsSummaryTab = true;
        _shell.ShowProjects();
        await Settle(300);
    }

    async Task CheckOrderAsync(Guid id)
    {
        var project = await ProjectTabAsync(id, p => p.IsLibraryTab = true);
        var library = project.Library;
        library.AudioSource = (_, _, length, _) => Task.FromResult(new byte[Math.Max(0, length) * 96]);
        library.CopyAudio = (_, _, length, _) => Task.FromResult(new byte[Math.Max(0, length) * 96]);
        var random = new Random(225);
        string[] names = ["Kael", "Bix", "Capitana Vega", "Doc Ruiz", "Zoiberg", "Álex"];
        var voices = names.Select(_ => Guid.NewGuid()).ToArray();
        string[] categories = ["yes", "no", "help", "follow", "thanks", "hold", "retreat", "insult"];
        string[] words = ["¡vamos", "aquí", "nadie", "quédate", "gracias", "ahora", "¿dónde", "rápido", "capitana", "la", "nave", "está", "lista", "no", "sí"];
        var items = Enumerable.Range(0, 100).Select(_ => Guid.NewGuid()).ToArray();
        ClipDto Real(int i)
        {
            var sound = i % 9 == 0;
            var who = random.Next(12) == 0 ? -1 : random.Next(names.Length);
            var category = random.Next(14) == 0 ? null : categories[random.Next(categories.Length)];
            var pending = random.Next(4) == 0;
            var text = sound ? "" : string.Join(' ', Enumerable.Range(0, 2 + random.Next(5)).Select(_ => words[random.Next(words.Length)]));
            return new ClipDto($"clip-{i:000000}", items[i % 100], $"S01E{i % 100:00}", "Temporada 1", sound ? ClipKind.Sound : ClipKind.Speech, 1000L * i, 1000L * i + 1500,
                text, null, who < 0 ? null : voices[who], who < 0 ? null : names[who], false, category, category, sound ? SoundGroups.All[random.Next(4)] : null,
                pending ? ClipState.Pending : ClipState.Published, pending ? [ClipReasons.All[random.Next(ClipReasons.All.Count - 1)]] : [], "Qwen", true, 1500,
                DateTimeOffset.UnixEpoch);
        }
        var clips = Enumerable.Range(0, 70_000).Select(Real).ToList();
        ClipLibraryDto Library(long revision) => new(id, clips.Count(c => c.State != ClipState.Rejected), clips.Count(c => c.State == ClipState.Published),
            clips.Count(c => c.State == ClipState.Pending), clips,
            [.. names.Select((n, i) => new ClipOptionDto(voices[i].ToString("D"), n, 1))], [.. categories.Select(c => new ClipOptionDto(c, c, 1))],
            Revision: revision, CategoryChoices: [.. categories.Select(c => new ClipCategoryChoiceDto(c, c, "speech"))]);

        var watch = Stopwatch.StartNew();
        library.Apply(Library(1000));
        Console.WriteLine($"library order: first Apply of {clips.Count} clips {watch.ElapsedMilliseconds} ms, «Más recientes primero»");
        await Settle(800);
        var table = Find<ListBox>(_host, l => AutomationProperties.GetAutomationId(l) == "LibraryClips");
        library.Selected = library.Rows[12_345];
        await Settle(400);
        var chosen = library.Selected;
        var newest = library.Rows.Select(r => r.Id).ToList();
        var place = newest.Select((clip, i) => (clip, i)).ToDictionary(x => x.clip, x => x.i);

        foreach (var header in new[] { library.ClipHeader, library.CharacterHeader, library.CategoryHeader, library.StateHeader })
        {
            var times = new List<string>();
            foreach (var (expected, descending) in new[] { (header.Column, false), (header.Column, true), ((string?)null, false) })
            {
                watch.Restart();
                header.ClickCommand.Execute(null);
                var orderMs = watch.Elapsed.TotalMilliseconds;
                watch.Restart();
                _host.UpdateLayout();
                var layoutMs = watch.Elapsed.TotalMilliseconds;
                times.Add($"{orderMs:0} + {layoutMs:0} ms");
                await Settle(300);
                var name = $"{header.Column} {(expected is null ? "newest" : descending ? "Z to A" : "A to Z")}";
                if (library.Order != new LibraryOrderDto(expected, descending)) _problems.Add($"library order: {name} is {library.Order}");
                if (header.IsOrdering != (expected is not null)) _problems.Add($"library order: {name}: the header's arrow");
                var tip = expected is null ? Loc.Text(header.Column switch
                    {
                        LibraryColumns.Clip => "Clips.Order.ByClip",
                        LibraryColumns.Character => "Clips.Order.ByCharacter",
                        LibraryColumns.Category => "Clips.Order.ByCategory",
                        _ => "Clips.Order.ByState",
                    })
                    : descending ? Loc.Text("Clips.Order.Next.Newest")
                    : Loc.Text(header.Column == LibraryColumns.State ? "Clips.Order.Next.PublishedFirst" : "Clips.Order.Next.Descending");
                if (header.Tip != tip) _problems.Add($"library order: {name}: the tooltip says «{header.Tip}»");
                if (library.Rows.Count != clips.Count) _problems.Add($"library order: {name}: {library.Rows.Count} rows");
                if (expected is null)
                {
                    if (!library.Rows.Select(r => r.Id).SequenceEqual(newest)) _problems.Add($"library order: {name}: not the Engine's order again");
                }
                else
                {
                    for (var i = 1; i < library.Rows.Count; i++)
                    {
                        var by = LibraryOrdering.Compare(library.Rows[i - 1].OrderKey(expected), library.Rows[i].OrderKey(expected), descending);
                        if (by > 0 || (by == 0 && place[library.Rows[i - 1].Id] > place[library.Rows[i].Id]))
                        {
                            _problems.Add($"library order: {name}: rows {i - 1} and {i} out of order");
                            break;
                        }
                    }
                }
                if (!ReferenceEquals(library.Selected, chosen) || table?.SelectedItem != chosen) _problems.Add($"library order: {name}: the chosen clip changed");
                var panel = table is null ? null : Find<VirtualizingStackPanel>(table, _ => true);
                if (panel is null || panel.Children.Count == 0 || panel.Children.Count > 60) _problems.Add($"library order: {name}: {panel?.Children.Count} rows laid out");
                if (header.Column == LibraryColumns.Character && expected is not null && !descending)
                {
                    Shot("227A-biblioteca-orden-personaje-es");
                    Loc.Instance.SetLanguage(Languages.English);
                    await Settle(400);
                    Shot("227A-biblioteca-orden-personaje-en");
                    Loc.Instance.SetLanguage(Languages.Spanish);
                    await Settle(400);
                }
            }
            Console.WriteLine($"library order: {header.Column}: A to Z {times[0]}, Z to A {times[1]}, newest {times[2]} (order + layout)");
        }

        // Ordered by Categoría, a whole read of the Library again (as every «clips.changed» of an extraction can bring) keeps the order.
        library.CategoryHeader.ClickCommand.Execute(null);
        await Settle(300);
        watch.Restart();
        library.Apply(Library(1001));
        Console.WriteLine($"library order: Apply of {clips.Count} clips ordered by category {watch.ElapsedMilliseconds} ms");
        if (library.Order != new LibraryOrderDto(LibraryColumns.Category) || library.Rows[0].Dto.CategoryName != "follow")
            _problems.Add($"library order: after a refresh the first row is {library.Rows[0].Dto.CategoryName}");
        await Settle(600);
        var kept = (await Client.ClipsAsync(id)).Order;
        if (kept != new LibraryOrderDto(LibraryColumns.Category)) _problems.Add($"library order: the project keeps {kept}");
        project.IsSummaryTab = true;
        _shell.ShowProjects();
        await Settle(400);
    }
}
