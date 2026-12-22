using System.Diagnostics;
using System.IO;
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
