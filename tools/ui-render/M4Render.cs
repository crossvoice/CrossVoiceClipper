using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Services;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Desktop.Views;
using CrossVoiceClipper.Engine.Contracts;
using CrossVoiceClipper.Host;

namespace CrossVoiceClipper.UiRender;

/// <summary>M4 (D254), in Spanish and English: the grid of published clips by category under the Library's editor and the editor's
/// decision moved up (182 B), at 1440p, 1080p and 900 lines; a project's cover (183 A): the pencil on the banner, «Editar portada» empty,
/// framing, whole and with a file that is not an image, the banner and Proyectos with covers; and the cover in Exportación (184 A). The
/// covers go through the real Host. It also checks how an image is read (a photo's orientation, its limits), framed and written.
/// Problems go to problems.txt and make the run fail.</summary>
sealed partial class Renderer
{
    public async Task<int> RunGridAndCoversAsync(IReadOnlyList<string> languages)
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
            CheckCoverImaging();
            await Client.CompleteFirstStartAsync(new FirstStartRequest(Languages.Spanish, Path.Combine(_temp, "Biblioteca")));
            Loc.Instance.SetLanguage(Languages.Spanish);
            _shell = new ShellViewModel(_connection, new Dialogs());
            Attach(new MainWindow { DataContext = _shell });
            await Client.CreateProjectAsync("Collinfurze", "game-communication");
            await Client.CreateProjectAsync("Escape from Tarkov", "squire-boy");
            var rick = (await Client.CreateProjectAsync("Rick and Mory", "game-communication")).Id;
            var mandalorian = (await Client.CreateProjectAsync("Mandalorian", "game-communication")).Id;
            await Client.SetProjectCoverAsync(rick, CoverImaging.Encode(Picture(400, 400, Colors.SeaGreen, Colors.GreenYellow), new Int32Rect(0, 0, 400, 400)));
            foreach (var language in languages)
            {
                await Client.SetLanguageAsync(language);
                Loc.Instance.SetLanguage(language);
                await Settle(1200);
                await ShootGridAsync(language, mandalorian);
                await ShootCoverAsync(language, mandalorian);
            }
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
        File.WriteAllLines(Path.Combine(output, languages.Count == 1 ? $"problems-{languages[0]}.txt" : "problems.txt"), _problems);
        Console.WriteLine(_problems.Count == 0 ? "no problems" : "problems:\n" + string.Join("\n", _problems));
        return _problems.Count == 0 ? 0 : 1;
    }

    // ------------------------------------------------------------------ 182 B: the Library

    static readonly string[] Lines = ["On me.", "Keep up.", "Stay behind me.", "Move.", "This way.", "With me, now."];

    /// <summary>S7's illustrative Library with every category of «Game communication» and more published clips: 71 of Mando's, 11 of others.</summary>
    async Task<ClipLibraryDto> GridLibraryAsync(Guid project, string language)
    {
        var library = S7Data.Library(project, language);
        var choices = (await Client.TemplateAsync("game-communication")).Categories.Select(c => new ClipCategoryChoiceDto(c.Id, c.Name, CategoryKinds.Speech)).ToList();
        var clips = library.Clips.ToList();
        var like = clips.First(c => c is { State: ClipState.Published, Kind: ClipKind.Speech, VoiceName: "Mando" });
        for (var i = 0; i < choices.Count - 3; i++)
            for (var n = 0; n < 1 + i * 5 % 9; n++)
                clips.Add(like with
                {
                    Id = $"grid-{i}-{n}", Text = Lines[(i + n) % Lines.Length], Translation = null, CategoryId = choices[i].Id, CategoryName = choices[i].Name,
                    StartMs = like.StartMs + 100_000L * (i + 1) + n * 5_000, EndMs = like.StartMs + 100_000L * (i + 1) + n * 5_000 + 1_200, DurationMs = 1_200, Reviewed = false, UndoSteps = 0,
                });
        ClipOptionDto[] listed = [.. choices.Where(c => clips.Any(x => x.CategoryId == c.Id)).Select(c => new ClipOptionDto(c.Id, c.Name, 1))];
        return library with
        {
            Clips = clips, CategoryChoices = choices, Categories = [.. listed, .. library.Categories.Where(c => listed.All(l => l.Id != c.Id))],
            Total = clips.Count(c => c.State != ClipState.Rejected), Published = clips.Count(c => c.State == ClipState.Published),
        };
    }

    async Task ShootGridAsync(string language, Guid id)
    {
        var project = await ProjectTabAsync(id, p => p.IsLibraryTab = true);
        var library = project.Library;
        library.AudioSource = S5Data.AudioOrFailure;
        library.CopyAudio = (item, start, length, stop) => S5Data.Audio(item.ToString("N"), start, length, stop);
        library.LevelSource = (_, _) => Task.FromResult(new ClipLevelDto(true, 21.3));
        var data = await GridLibraryAsync(id, language);
        library.Apply(data);
        library.Character = library.Characters[0];
        library.Category = library.Categories[0];
        await Settle(400);
        library.Selected = library.Rows.First(r => r.Dto is { State: ClipState.Published, Kind: ClipKind.Speech });

        // Every character: the published clips with one, in an active category.
        var active = data.CategoryChoices!.Select(c => c.Id).ToHashSet();
        bool Counts(ClipDto c) => c is { State: ClipState.Published, VoiceId: not null, CategoryId: not null } && active.Contains(c.CategoryId);
        var all = data.Clips.Count(Counts);
        if (library.CategoryGrid.Count != active.Count || library.CategoryGrid.Sum(c => c.Count) != all)
            _problems.Add($"182B ({language}): {library.CategoryGrid.Count} cells with {library.CategoryGrid.Sum(c => c.Count)} clips, not {active.Count} with {all}");
        if (library.CategoryGridTotal != Loc.Format("Library.Grid.Total", ("who", Loc.Text("Clips.Filter.AllCharacters")), ("count", all.ToString("N0", Loc.Instance.Culture))))
            _problems.Add($"182B ({language}): the total reads «{library.CategoryGridTotal}»");
        await SizeShotAsync($"182B-biblioteca-1440-{language}", 2560, 1400);

        // One character, and a category from its cell: the list shows it, and its cell is chosen.
        var mando = library.Characters.First(o => o.Name == "Mando");
        library.Character = mando;
        var own = data.Clips.Count(c => Counts(c) && c.VoiceId?.ToString("D") == mando.Id);
        if (own >= all || library.CategoryGrid.Sum(c => c.Count) != own) _problems.Add($"182B ({language}): Mando's grid counts {library.CategoryGrid.Sum(c => c.Count)}, not {own}");
        var cell = library.CategoryGrid.Where(c => c.Count > 0).MaxBy(c => c.Count)!;
        cell.FilterCommand.Execute(null);
        await Settle(300);
        if (library.Category?.Id != cell.Id || !cell.IsSelected || library.CategoryGrid.Count(c => c.IsSelected) != 1) _problems.Add($"182B ({language}): the cell did not choose its category");
        if (Find<RadioButton>(_host, b => ReferenceEquals(b.DataContext, cell)) is not { IsChecked: true }) _problems.Add($"182B ({language}): the cell does not say it is chosen");
        if (library.Rows.Count == 0 || library.Rows.Any(r => r.Dto.CategoryId != cell.Id || r.Dto.VoiceId?.ToString("D") != mando.Id)) _problems.Add($"182B ({language}): the table shows other clips");
        var none = library.CategoryGrid.FirstOrDefault(c => data.Clips.All(x => x.CategoryId != c.Id));
        if (none is null || !none.IsEmpty || none.FilterCommand.CanExecute(null)) _problems.Add($"182B ({language}): a category without clips can be clicked");
        await SizeShotAsync($"182B-un-personaje-1080-{language}", 1920, 1040);
        library.Category = library.Categories[0];
        if (library.CategoryGrid.Any(c => c.IsSelected)) _problems.Add($"182B ({language}): a cell stays chosen after «Todas las categorías»");

        // A doubtful clip in a low window: the whole decision in sight without scrolling, and the grid with it.
        library.Character = library.Characters[0];
        library.Selected = library.Rows.First(r => r.Dto is { State: ClipState.Pending, Kind: ClipKind.Speech });
        await Settle(900);
        var scroll = Find<ScrollViewer>(_host, s => AutomationProperties.GetAutomationId(s) == "ClipEditorScroll");
        if (scroll is null || Find<Button>(_host, b => AutomationProperties.GetAutomationId(b) == "EditorReject") is not { } reject)
            _problems.Add($"182B ({language}): no editor");
        else
        {
            var bottom = reject.TranslatePoint(new Point(0, reject.ActualHeight), scroll).Y;
            if (bottom > scroll.ViewportHeight + 1) _problems.Add($"182B ({language}): at 1600 × 900 «Rechazar» ends at {bottom:0} of {scroll.ViewportHeight:0}");
        }
        Shot($"182B-ventana-baja-{language}");
        // Another clip opens at its top, wherever this one was left; the same clip read again stays where it is.
        if (scroll is not null)
        {
            scroll.ScrollToEnd();
            await Settle(200);
            var left = scroll.VerticalOffset;
            library.Apply(data);
            await Settle(300);
            if (left <= 0 || Math.Abs(scroll.VerticalOffset - left) > 1) _problems.Add($"182B ({language}): the same clip read again moves the editor from {left:0} to {scroll.VerticalOffset:0}");
            library.Selected = library.Rows.First(r => r.Dto is { State: ClipState.Pending, Kind: ClipKind.Speech } && r.Dto.Id != library.Selected?.Dto.Id);
            await Settle(300);
            if (scroll.VerticalOffset > 0) _problems.Add($"182B ({language}): another clip opens {scroll.VerticalOffset:0} below its top");
        }
        library.IsCoverage = true;
        await Settle(400);
        if (library.ShowCategoryGrid) _problems.Add($"182B ({language}): «Cobertura» shows the grid too");
        library.IsClipsView = true;
        library.Leave();
    }

    async Task SizeShotAsync(string name, double width, double height)
    {
        (_host.Width, _host.Height) = (width, height);
        await Settle(900);
        Shot(name);
        (_host.Width, _host.Height) = (1600, 900);
        await Settle(400);
    }

    // ------------------------------------------------------------------ 183 A, 184 A: the cover

    async Task ShootCoverAsync(string language, Guid id)
    {
        var jpeg = Path.Combine(_temp, "mandalorian-poster.jpg");
        SaveJpeg(jpeg, Picture(1920, 1080, Colors.MidnightBlue, Colors.SandyBrown), 1);
        var text = Path.Combine(_temp, "notas.txt");
        await File.WriteAllTextAsync(text, "nothing to see");

        // 183 A1: the initials with the pencil (the pointer cannot hover off screen: it is shown by hand for the picture).
        await Client.RemoveProjectCoverAsync(id);
        var project = await ProjectTabAsync(id, p => p.IsSummaryTab = true);
        // The render follows no Host events: the page is read again as they would.
        await project.RefreshAsync();
        await Settle(400);
        if (project.Item.CoverImage is not null) _problems.Add($"183A ({language}): a project without a cover has an image");
        if (Find<Button>(_host, b => AutomationProperties.GetAutomationId(b) == "ProjectCover") is not { } cover) _problems.Add($"183A1 ({language}): no cover button");
        else
        {
            if (cover.ToolTip as string != Loc.Text("Project.Cover.Edit") || !ReferenceEquals(cover.Command, project.EditCoverCommand)) _problems.Add($"183A1 ({language}): the cover does not open «Editar portada»");
            var parts = new[] { "Edge", "Pencil" }.Select(n => cover.Template.FindName(n, cover) as FrameworkElement).OfType<FrameworkElement>().ToList();
            foreach (var part in parts) part.Visibility = Visibility.Visible;
            await Settle(200);
            Shot($"183A1-lapiz-{language}");
            foreach (var part in parts) part.ClearValue(UIElement.VisibilityProperty);
        }

        // 183 A2: the panel, empty; a file that is not an image; the framing, and the whole image.
        await CoverDialogAsync(await Client.ProjectAsync(id), async (dialog, holder) =>
        {
            T? Named<T>(string name) where T : DependencyObject => Find<T>(holder, e => AutomationProperties.GetAutomationId(e) == name);
            Shot($"183A2-vacio-{language}", holder);
            if (Named<Button>("CoverSave") is not { IsEnabled: false }) _problems.Add($"183A2 ({language}): «Guardar portada» without an image");
            if (Named<Button>("CoverRemove") is { Visibility: Visibility.Visible }) _problems.Add($"183A2 ({language}): «Quitar portada» without a cover");
            await dialog.UseFileAsync(text);
            await Settle(200);
            if (dialog.Problem != CoverProblem.NotImage || dialog.Framing is not null) _problems.Add($"183A2 ({language}): a text file gives {dialog.Problem}");
            Shot($"183A2-no-es-imagen-{language}", holder);
            await dialog.UseFileAsync(jpeg);
            await Settle(300);
            if (dialog.Framing is not { } framing) { _problems.Add($"183A2 ({language}): the image is not framed"); return; }
            if (dialog.Problem is not null || framing.Region is not { Width: 1080, Height: 1080, X: 420, Y: 0 }) _problems.Add($"183A2 ({language}): the image starts at {framing.Region}");
            if (Named<Button>("CoverSave") is not { IsEnabled: true }) _problems.Add($"183A2 ({language}): the framed image cannot be saved");
            Shot($"183A2-encuadre-{language}", holder);
            Named<Button>("CoverWhole")!.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            await Settle(200);
            if (framing.Region is not { Width: 1920, Height: 1080 }) _problems.Add($"183A2 ({language}): «Mostrar imagen completa» keeps {framing.Region}");
            Shot($"183A2-imagen-completa-{language}", holder);
        });

        // Saved through the Host as the panel does: the banner, the panel again with the cover, Proyectos and Exportación show it.
        var picture = CoverImaging.Read(CoverImaging.ReadFile(jpeg)).Image;
        var framed = new CoverFraming(picture.PixelWidth, picture.PixelHeight);
        var saved = await Client.SetProjectCoverAsync(id, CoverImaging.Encode(picture, framed.Region));
        if (saved.Cover is null) _problems.Add($"183A ({language}): the saved project has no cover");
        project = await ProjectTabAsync(id, p => p.IsSummaryTab = true);
        await project.RefreshAsync();
        await Settle(900);
        if (project.Item.CoverImage is not { Width: > 0 } shown || Math.Abs(shown.Width - shown.Height) > 1) _problems.Add($"183A ({language}): the banner has no square image");
        Shot($"183A4-en-el-proyecto-{language}");
        await CoverDialogAsync(await Client.ProjectAsync(id), (dialog, holder) =>
        {
            if (Find<Button>(holder, b => AutomationProperties.GetAutomationId(b) == "CoverRemove") is not { Visibility: Visibility.Visible }) _problems.Add($"183A2 ({language}): the cover cannot be removed");
            if (dialog.Framing is not null) _problems.Add($"183A2 ({language}): the current cover is framed again");
            Shot($"183A2-portada-actual-{language}", holder);
            return Task.CompletedTask;
        });

        project = await ProjectTabAsync(id, p => p.IsExportTab = true);
        var folder = Path.Combine(_temp, "Exportaciones", "Mandalorian");
        var state = new ExportStateDto(id, await Client.ExportProfilesAsync(), new ExportFolderDto(Path.Combine(_temp, "Exportaciones"), false), "overlay", Mando, false, null, []);
        project.Export.Apply(state, new ExportPreviewDto(id, "overlay", ExportTarget.Cvo, Mando, Path.Combine(folder, "CrossVoice Overlay"), "Mando.cvo", 69, MandoPage(),
            18, 0, 0, null, Characters(), null, null, "Mando · Mandalorian"));
        await Settle(600);
        if (!project.Export.ShowsCover || project.Export.ProfileName != "Mando · Mandalorian") _problems.Add($"184A ({language}): the .cvo's cover is not shown");
        Shot($"184A-exportacion-{language}");

        _shell.ShowProjects();
        await Settle(1200);
        if (_shell.Projects.Items.Count(i => i.CoverImage is not null) != 2) _problems.Add($"183A3 ({language}): {_shell.Projects.Items.Count(i => i.CoverImage is not null)} covers in Proyectos");
        Shot($"183A3-en-proyectos-{language}");
    }

    async Task CoverDialogAsync(ProjectDto project, Func<ProjectCoverDialog, FrameworkElement, Task> shoot)
    {
        var dialog = new ProjectCoverDialog(_shell, project);
        var content = (FrameworkElement)dialog.Content;
        dialog.Content = null;
        var holder = new Border { Width = dialog.Width, Child = content, Background = new SolidColorBrush(Color.FromRgb(0x10, 0x10, 0x12)) };
        holder.SetResourceReference(TextElement.FontFamilyProperty, "Clipper.Font");
        using var source = new HwndSource(new HwndSourceParameters("clipper-ui-render-dialog") { Width = (int)dialog.Width, Height = 1000, PositionX = -30000, PositionY = -30000, WindowStyle = WsPopup })
        {
            RootVisual = holder,
            SizeToContent = SizeToContent.Height,
        };
        dialog.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent, dialog));
        await Settle(700);
        await shoot(dialog, holder);
        holder.Child = null;
    }

    // ------------------------------------------------------------------ the image itself

    /// <summary>A sky over dunes with two suns, the first one near the left third: enough to see a framing and an orientation.</summary>
    static BitmapSource Picture(int width, int height, Color sky, Color sand)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(new LinearGradientBrush(sky, sand, 90), null, new Rect(0, 0, width, height));
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(0xFF, 0xE3, 0xA3)), null, new Point(width * 0.42, height * 0.45), height * 0.14, height * 0.14);
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(0xFF, 0xC2, 0x7A)), null, new Point(width * 0.6, height * 0.56), height * 0.07, height * 0.07);
            dc.DrawGeometry(new SolidColorBrush(Color.FromRgb(0x4A, 0x23, 0x28)), null, Geometry.Parse(FormattableString.Invariant(
                $"M0,{height * 0.8} Q{width * 0.3},{height * 0.66} {width * 0.6},{height * 0.8} T{width},{height * 0.74} V{height} H0 Z")));
        }
        var bitmap = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();
        return bitmap;
    }

    static void SaveJpeg(string path, BitmapSource image, ushort orientation, ColorContext? profile = null)
    {
        var metadata = new BitmapMetadata("jpg");
        metadata.SetQuery("/app1/ifd/{ushort=274}", orientation);
        metadata.SetQuery("/app1/ifd/{ushort=271}", "A camera");
        var encoder = new JpegBitmapEncoder { QualityLevel = 90 };
        encoder.Frames.Add(BitmapFrame.Create(image, null, metadata, profile is null ? null : new([profile])));
        using var file = File.Create(path);
        encoder.Save(file);
    }

    /// <summary>A color profile with sRGB's primaries, red and green exchanged: what it says is red is green, so applying it shows.</summary>
    static byte[] ExchangedProfile()
    {
        static byte[] Number(int value) => [(byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value];
        static byte[] Xyz(params double[] values) => [.. "XYZ "u8, .. new byte[4], .. values.SelectMany(v => Number((int)Math.Round(v * 65536)))];
        byte[] name = [.. "exchanged"u8, 0];
        byte[] curve = [.. "curv"u8, .. new byte[4], .. Number(1), 0x02, 0x33, 0, 0];
        (string Tag, byte[] Data)[] tags =
        [
            ("desc", [.. "desc"u8, .. new byte[4], .. Number(name.Length), .. name, .. new byte[4 + 4 + 2 + 1 + 67 + 3]]), ("cprt", [.. "text"u8, .. new byte[4], .. name, 0, 0]),
            ("wtpt", Xyz(0.9642, 1, 0.8249)), ("rXYZ", Xyz(0.3851, 0.7169, 0.0971)), ("gXYZ", Xyz(0.4360, 0.2225, 0.0139)), ("bXYZ", Xyz(0.1431, 0.0606, 0.7141)),
            ("rTRC", curve), ("gTRC", curve), ("bTRC", curve),
        ];
        var table = new List<byte>(Number(tags.Length));
        var data = new List<byte>();
        foreach (var (tag, bytes) in tags)
        {
            table.AddRange([.. Encoding.ASCII.GetBytes(tag), .. Number(128 + 4 + 12 * tags.Length + data.Count), .. Number(bytes.Length)]);
            data.AddRange(bytes);
            while (data.Count % 4 != 0) data.Add(0);
        }
        byte[] header = [.. Number(128 + table.Count + data.Count), .. new byte[4], .. Number(0x02100000), .. "mntrRGB XYZ "u8, 0x07, 0xEA, 0, 12, 0, 21, 0, 0, 0, 0, 0, 0,
            .. "acspMSFT"u8, .. new byte[24], .. Xyz(0.9642, 1, 0.8249)[8..]];
        return [.. header, .. new byte[128 - header.Length], .. table, .. data];
    }

    static Color At(BitmapSource image, double x, double y)
    {
        var pixel = new byte[4];
        image.CopyPixels(new Int32Rect((int)(x * (image.PixelWidth - 1)), (int)(y * (image.PixelHeight - 1)), 1, 1), pixel, 4, 0);
        return Color.FromArgb(pixel[3], pixel[2], pixel[1], pixel[0]);
    }

    void CheckCoverImaging()
    {
        Directory.CreateDirectory(_temp);
        // Four quarters of a color each, so a turn or a mirror shows: red and green above, blue and white below.
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(Brushes.Red, null, new Rect(0, 0, 60, 40));
            dc.DrawRectangle(Brushes.Lime, null, new Rect(60, 0, 60, 40));
            dc.DrawRectangle(Brushes.Blue, null, new Rect(0, 40, 60, 40));
            dc.DrawRectangle(Brushes.White, null, new Rect(60, 40, 60, 40));
        }
        var quarters = new RenderTargetBitmap(120, 80, 96, 96, PixelFormats.Pbgra32);
        quarters.Render(visual);
        // What each orientation's upright top-left and top-right corners are: the stored image turned and mirrored as Exif says.
        (ushort Orientation, Color Left, Color Right)[] upright =
        [
            (1, Colors.Red, Colors.Lime), (2, Colors.Lime, Colors.Red), (3, Colors.White, Colors.Blue), (4, Colors.Blue, Colors.White),
            (5, Colors.Red, Colors.Blue), (6, Colors.Blue, Colors.Red), (7, Colors.White, Colors.Lime), (8, Colors.Lime, Colors.White),
        ];
        foreach (var (orientation, left, right) in upright)
        {
            var path = Path.Combine(_temp, $"o{orientation}.jpg");
            SaveJpeg(path, quarters, orientation);
            var read = CoverImaging.Read(CoverImaging.ReadFile(path)).Image;
            static bool Near(Color a, Color b) => Math.Abs(a.R - b.R) < 40 && Math.Abs(a.G - b.G) < 40 && Math.Abs(a.B - b.B) < 40;
            var turned = orientation >= 5;
            if (read.PixelWidth != (turned ? 80 : 120) || !Near(At(read, 0.2, 0.2), left) || !Near(At(read, 0.8, 0.2), right))
                _problems.Add($"cover: orientation {orientation} reads {read.PixelWidth} × {read.PixelHeight}, {At(read, 0.2, 0.2)} and {At(read, 0.8, 0.2)}");
        }
        // A photo's own colors are converted, as a browser does.
        var profile = Path.Combine(_temp, "exchanged.icc");
        File.WriteAllBytes(profile, ExchangedProfile());
        SaveJpeg(Path.Combine(_temp, "profile.jpg"), quarters, 1, new ColorContext(new Uri(profile)));
        var converted = CoverImaging.Read(CoverImaging.ReadFile(Path.Combine(_temp, "profile.jpg"))).Image;
        if (At(converted, 0.2, 0.2) is not { G: > 200, R: < 60 } || At(converted, 0.8, 0.2) is not { R: > 200, G: < 60 } || At(converted, 0.8, 0.8) is not { R: > 240, G: > 240, B: > 240 })
            _problems.Add($"cover: a photo's color profile reads {At(converted, 0.2, 0.2)}, {At(converted, 0.8, 0.2)} and {At(converted, 0.8, 0.8)}");
        // A large photo is framed smaller, and says the size it has.
        SaveJpeg(Path.Combine(_temp, "large.jpg"), Picture(6000, 60, Colors.Navy, Colors.Orange), 6);
        var tall = CoverImaging.Read(CoverImaging.ReadFile(Path.Combine(_temp, "large.jpg")));
        if (tall is not { Width: 60, Height: 6000, Image: { PixelHeight: 4096, PixelWidth: 41 } })
            _problems.Add($"cover: 6000 × 60 turned reads {tall.Width} × {tall.Height}, framed at {tall.Image.PixelWidth} × {tall.Image.PixelHeight}");
        void Refused(string what, byte[] bytes, CoverProblem expected)
        {
            try
            {
                CoverImaging.Read(bytes);
                _problems.Add($"cover: {what} was read");
            }
            catch (CoverProblemException ex) { if (ex.Problem != expected) _problems.Add($"cover: {what} gives {ex.Problem}, not {expected}"); }
        }
        var png = CoverImaging.Encode(quarters, new Int32Rect(0, 0, 120, 80));
        Refused("a GIF", "GIF89a....."u8.ToArray(), CoverProblem.NotImage);
        Refused("a cut PNG", png[..40], CoverProblem.Damaged);
        Refused("a cut JPEG", File.ReadAllBytes(Path.Combine(_temp, "o1.jpg"))[..200], CoverProblem.Damaged);
        try { CoverImaging.ReadFile(Path.Combine(_temp, "gone.png")); _problems.Add("cover: a missing file was read"); }
        catch (CoverProblemException ex) { if (ex.Problem != CoverProblem.Unreadable) _problems.Add($"cover: a missing file gives {ex.Problem}"); }

        // The framing: it starts filled, zooms around a point, stays inside and keeps the whole image when asked.
        var framing = new CoverFraming(1920, 1080);
        if (framing.Region is not { X: 420, Y: 0, Width: 1080, Height: 1080 }) _problems.Add($"cover: the framing starts at {framing.Region}");
        framing.MoveTo(-500, 5000);
        if (framing.Region is not { X: 0, Y: 0, Width: 1080, Height: 1080 }) _problems.Add($"cover: moved out, the framing is {framing.Region}");
        framing.ZoomTo(framing.Zoom * 2, new Point(200, 200));
        if (framing.Region is not { Width: 540, Height: 540 } || Math.Abs(framing.Region.X - 100) > 1 || Math.Abs(framing.Region.Y - 100) > 1) _problems.Add($"cover: zoomed at a point, the framing is {framing.Region}");
        framing.ZoomTo(1000);
        if (framing.Region.Width < 32) _problems.Add($"cover: the closest framing keeps {framing.Region.Width} pixels");
        framing.ShowWhole();
        if (framing.Region is not { X: 0, Y: 0, Width: 1920, Height: 1080 }) _problems.Add($"cover: whole, the framing is {framing.Region}");
        // Written: at most 1024 per side, the image's own proportion, and what was framed.
        var large = Picture(3000, 1500, Colors.Navy, Colors.Orange);
        var whole = CoverImaging.Read(CoverImaging.Encode(large, new Int32Rect(0, 0, 3000, 1500))).Image;
        if (whole is not { PixelWidth: 1024, PixelHeight: 512 }) _problems.Add($"cover: 3000 × 1500 is written {whole.PixelWidth} × {whole.PixelHeight}");
        var corner = CoverImaging.Read(CoverImaging.Encode(quarters, new Int32Rect(60, 0, 40, 40))).Image;
        if (corner is not { PixelWidth: 40, PixelHeight: 40 } || At(corner, 0.5, 0.5) != Colors.Lime) _problems.Add($"cover: the framed part is {At(corner, 0.5, 0.5)}");
    }
}
