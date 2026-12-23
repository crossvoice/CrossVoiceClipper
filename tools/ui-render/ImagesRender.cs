using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Desktop.ViewModels;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.UiRender;

/// <summary>D292, in Spanish and English, or in any of the 30 with «--languages»: images with a question (248 A, 251 A, 249). Three in the box, numbered; the question with its thumbnails and its answer; the
/// looks at the images while it zooms; the second image opened over the conversation; the first wait while the model starts with its image reader; a model that reads no images;
/// ten in the box and one more left out; and the floor's limit of four. The images are the design sheets' drawn screens; they go to the real Host, the conversation is given as
/// the Host's contracts.</summary>
sealed partial class Renderer
{
    static string Sheet(string relative)
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "CrossVoiceClipper.slnx"))) folder = folder.Parent;
        return Path.Combine(folder?.FullName ?? throw new DirectoryNotFoundException("the repository"), "docs", "design", relative);
    }

    static readonly string[] Captures =
    [
        "s5-extraction-20261119/png/61-extraccion-A-etapas.png", "m4-library-covers-20261221/png/182-cuadricula-B-compacta-aparte.png", "s5-extraction-20261119/png/62-biblioteca-A-tabla.png",
    ];

    static readonly System.Collections.Concurrent.ConcurrentDictionary<int, Lazy<byte[]>> SmallCaptures = new();

    /// <summary>The command of Ctrl + V on the box and on a button of the panel, with what a capture, a browser and the Explorer copy. The clipboard is not touched.</summary>
    async Task PasteAsync(AssistantViewModel assistant, byte[] png)
    {
        var box = InPanel<TextBox>("AssistantInput")!;
        DependencyObject at = box;
        while (at is not Desktop.Views.AssistantView) at = VisualTreeHelper.GetParent(at);
        var view = (Desktop.Views.AssistantView)at;
        var clipboard = view.Copied;
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.StreamSource = new MemoryStream(png);
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.EndInit();
        async Task Paste(string what, IInputElement target, Action<DataObject> copy)
        {
            var data = new DataObject();
            copy(data);
            view.Copied = () => data;
            var can = System.Windows.Input.ApplicationCommands.Paste.CanExecute(null, target);
            Check(can, $"{what}: nothing can be pasted");
            if (!can) return;
            System.Windows.Input.ApplicationCommands.Paste.Execute(null, target);
            await Until(() => assistant.Images.Count == 1, $"{what}: pasted");
            assistant.Images[0].RemoveCommand.Execute(null);
            await Settle(200);
        }
        try
        {
            await Paste("a capture", box, d => d.SetImage(bitmap));
            await Paste("a browser's image", box, d => d.SetData("PNG", new MemoryStream(png)));
            await Paste("a copied file", box, d => d.SetData(DataFormats.FileDrop, new[] { Sheet(Captures[0]) }));
            var button = InPanel<Button>("AssistantImageButton")!;
            await Paste("a capture, on a button", button, d => d.SetImage(bitmap));
            view.Copied = () => new DataObject(DataFormats.UnicodeText, "text");
            Check(!System.Windows.Input.ApplicationCommands.Paste.CanExecute(null, button), "a text is pasted on a button");
        }
        finally { view.Copied = clipboard; }
    }

    async Task ShootImagesAsync(string language, Guid project)
    {
        var es = language == "es";
        // What it says is known in Spanish and English; in another language (D286), that it says something.
        bool Said(string said, string spanish, string english) => language switch { "es" => said.Contains(spanish, StringComparison.Ordinal), "en" => said.Contains(english, StringComparison.Ordinal), _ => said.Length > 0 };
        var assistant = _shell.Assistant;
        (_host.Width, _host.Height) = (2048, 1152);
        assistant.IsOpen = false;
        _shell.ShowProjects();
        await Settle(600);
        assistant.IsOpen = true;
        await Settle(600);
        assistant.SetWidth(620, keep: false);
        assistant.NewCommand.Execute(null);
        await Settle(500);
        var info = assistant.Info!;
        Check(info.Images is { State: AssistantImageStates.Ready, Most: 10 }, $"the Host says images go: {info.Images}");
        Func<byte[]> Capture(int i) => () => PastedImaging.FromFile(Sheet(Captures[i % Captures.Length]));
        // The narrow windows add seventy images a language: a quarter of the size draws the same thumbnails, read once.
        Func<byte[]> Small(int i) => () => SmallCaptures.GetOrAdd(i % Captures.Length, n => new Lazy<byte[]>(() =>
        {
            var whole = new BitmapImage(new Uri(Sheet(Captures[n])));
            var png = new PngBitmapEncoder { Frames = { BitmapFrame.Create(new TransformedBitmap(whole, new ScaleTransform(.25, .25))) } };
            using var written = new MemoryStream();
            png.Save(written);
            return written.ToArray();
        })).Value;

        await PasteAsync(assistant, Capture(0)());

        // 251 A: three in the box, numbered, with the question.
        await assistant.AddImagesAsync([Capture(0), Capture(1), Capture(2)]);
        assistant.Text = es ? "¿Qué hago con los 17 pendientes?" : "What do I do with the 17 pending ones?";
        await Settle(600);
        Check(assistant.Images.Select(i => i.Number).SequenceEqual([1, 2, 3]) && assistant.CanSend && Said(assistant.ImagesCount, "3 imágenes", "3 images")
            && Said(assistant.ImagesMost, "hasta 10 por pregunta", "up to 10 a question") && InPanel<StackPanel>("AssistantImages") is not null, $"the box: «{assistant.ImagesCount}» «{assistant.ImagesMost}»");
        Shot($"251A-caja-{language}");
        var images = assistant.Images.Select(i => i.Dto).ToList();
        assistant.Images[1].RemoveCommand.Execute(null);
        await Settle(300);
        Check(assistant.Images.Select(i => (i.Number, i.Dto.Id)).SequenceEqual([(1, images[0].Id), (2, images[2].Id)]), "«×» takes one out and the others are numbered again");
        while (assistant.Images.Count > 0) assistant.Images[0].RemoveCommand.Execute(null);
        assistant.Text = "";

        AssistantTurnDto Asked(AssistantTurnState state, params AssistantBlockDto[] blocks) =>
            new(Guid.NewGuid(), project, "Mandalorian", es ? "¿Qué hago con los 17 pendientes?" : "What do I do with the 17 pending ones?", state, DateTimeOffset.UtcNow, blocks, Language: language, Images: images);
        AssistantLookDto Zoom(int number, AssistantLookState state) => new(AssistantLookKinds.Zoom, [], number.ToString(System.Globalization.CultureInfo.InvariantCulture), null, state);
        AssistantLookDto Guide(AssistantLookState state) => new(AssistantLookKinds.Guide, [], es ? "dudosos" : "doubtful", state == AssistantLookState.Done ? 3 : null, state);
        AssistantLooksDto Looks(bool ended, params AssistantLookDto[] looks) => new(!ended, false, ended, looks.Length, 10, looks);

        // 249: the first image after the model loads waits while it starts again with its image reader.
        Talk(Asked(AssistantTurnState.Loading));
        await Settle(600);
        var turn = assistant.Turns[^1];
        Check(Said(turn.WaitingText, "Preparando el modelo para leer imágenes", "Getting the model ready to read images") && turn.ShowWaitingNote
            && InPanel<TextBlock>("AssistantWaitingNote") is not null, $"the first wait: «{turn.WaitingText}»");
        Shot($"249-espera-{language}");

        // Its looks while it zooms on the second image and searches the guide.
        Talk(Asked(AssistantTurnState.Writing, new AssistantBlockDto(Looks: Looks(false, Zoom(2, AssistantLookState.Done), Guide(AssistantLookState.Going)))));
        await Settle(600);
        var looks = assistant.Turns[^1].Blocks.OfType<AssistantLooks>().Single();
        Check(Said(looks.Title, "Mirando las imágenes", "Looking at the images") && Said(looks.Looks[0].Kind, "Se acerca", "Zooms in")
            && Said(looks.Looks[0].About, "a la imagen 2", "on image 2") && Said(looks.Rules, "Solo mira las imágenes", "It only looks at the images"),
            $"the looks: «{looks.Title}» «{looks.Looks[0].Kind} {looks.Looks[0].About}»");
        Shot($"251A-mira-{language}");

        // Answered: the thumbnails above the words, the answer and its looks.
        Talk(Asked(AssistantTurnState.Done,
            new AssistantBlockDto(Lines: [Line(es ? "En la |*primera imagen|, la Extracción de Mandalorian dice |*17 pendientes|: son clips que esperan en la Biblioteca a que los revises. En la |*segunda| tienes uno elegido, el de Mando, como |*Dudoso|: escúchalo y, si es |follow|, pulsa |*Aprobar y siguiente|."
                : "In the |*first image|, Mandalorian's Extraction says |*17 pending|: clips waiting in the Library for you to review them. In the |*second| one is selected, Mando's, as |*Doubtful|: listen to it and, if it is |follow|, press |*Approve and next|.")]),
            new AssistantBlockDto(Looks: Looks(true, Zoom(2, AssistantLookState.Done), Guide(AssistantLookState.Done)))));
        await Settle(1200);
        turn = assistant.Turns[^1];
        Check(turn.Images.Count == 3 && turn.Images.All(i => i.Thumbnail is not null) && InPanel<ItemsControl>("AssistantQuestionImages") is not null, "the question's thumbnails");
        Shot($"251A-respuesta-{language}");

        // A click on the second: larger, over the conversation.
        turn.Images[1].OpenCommand.Execute(null);
        await Settle(900);
        Check(assistant.Viewer is { Number: 2, HasMore: true, Picture: not null } viewer && Said(viewer.Title, "Imagen 2 de 3", "Image 2 of 3") && InPanel<Grid>("AssistantImageViewer") is not null,
            $"the viewer: «{assistant.Viewer?.Title}»");
        Shot($"251A-visor-{language}");
        assistant.Viewer!.Move(1);
        await Settle(300);
        Check(assistant.Viewer is { Number: 3 }, "→ goes to the next one");
        assistant.CloseViewer();
        await Settle(300);

        // 249: a model that reads no images: the thumbnail dimmed, why, and the question cannot go.
        assistant.SetInfo(info with { Images = info.Images! with { State = AssistantImageStates.Model } });
        await assistant.AddImagesAsync([Capture(1)]);
        assistant.Text = es ? "¿Por qué este clip sale como dudoso?" : "Why is this clip doubtful?";
        await Settle(600);
        Check(assistant is { IsImagesDim: true, CanSend: false, ImagesNoteWarns: true } && Said(assistant.ImagesNote, "no lee imágenes", "does not read images"),
            $"a model that reads none: «{assistant.ImagesNote}»");
        Shot($"249-modelo-{language}");
        while (assistant.Images.Count > 0) assistant.Images[0].RemoveCommand.Execute(null);

        // 251: ten in the box, and one more left out.
        assistant.SetInfo(info);
        await assistant.AddImagesAsync([.. Enumerable.Range(0, 11).Select(Capture)]);
        assistant.Text = es ? "¿Cuál de estas tiene algo mal?" : "Which of these has something wrong?";
        await Settle(800);
        Check(assistant.Images.Count == 10 && !assistant.CanAddImages && assistant.ImagesNote == Loc.Plural("Assistant.Image.Left", 1, ("most", 10)), $"ten: «{assistant.ImagesNote}»");
        Shot($"251-diez-{language}");
        while (assistant.Images.Count > 0) assistant.Images[0].RemoveCommand.Execute(null);

        // 251: the floor's context holds four.
        assistant.SetInfo(info with { Images = info.Images! with { Most = 4 } });
        await assistant.AddImagesAsync([Capture(0), Capture(1), Capture(2), Capture(0), Capture(1)]);
        assistant.Text = es ? "¿Qué ha cambiado entre estas?" : "What changed between these?";
        await Settle(800);
        Check(assistant.Images.Count == 4 && Said(assistant.ImagesMost, "hasta 4 por pregunta en este equipo", "up to 4 a question on this PC"), $"four: «{assistant.ImagesMost}»");
        Shot($"251-cuatro-{language}");
        while (assistant.Images.Count > 0) assistant.Images[0].RemoveCommand.Execute(null);
        assistant.Text = "";
        assistant.SetInfo(info);
        await CheckNarrowImagesAsync(language, info, Small);
    }

    /// <summary>D284: ten images in the box with the internet's chip beside its buttons, and the viewer, in a vertical, a narrow and the smallest window, with the panel at its usual
    /// width and at its smallest. Nothing is cut, and the box's buttons, a line of the conversation, and the viewer's «‹ ›» and note are in sight.</summary>
    async Task CheckNarrowImagesAsync(string language, AssistantDto info, Func<int, Func<byte[]>> capture)
    {
        var assistant = _shell.Assistant;
        FrameworkElement Named(string id) => Find<FrameworkElement>(_host, e => e.IsVisible && AutomationProperties.GetAutomationId(e) == id) ?? throw new InvalidOperationException("no " + id);
        Rect At(FrameworkElement e) => e.TransformToAncestor(_host).TransformBounds(new Rect(0, 0, e.ActualWidth, e.ActualHeight));
        void Within(string id, Rect room, string where)
        {
            var at = At(Named(id));
            if (at.Left < room.Left - 1 || at.Right > room.Right + 1 || at.Top < room.Top - 1 || at.Bottom > room.Bottom + 1)
                _problems.Add($"images {where} ({language}): {id} at {at.Left:0}–{at.Right:0} × {at.Top:0}–{at.Bottom:0} leaves {room.Left:0}–{room.Right:0} × {room.Top:0}–{room.Bottom:0}");
        }
        assistant.SetInfo(info with { Internet = AssistantModes.Auto, Mode = AssistantModes.Auto });
        var asked = assistant.Turns[^1];
        var zoomed = Loc.Format("Assistant.Looks.Zoom.Text", ("number", "2"));
        foreach (var (width, height) in V3Sizes)
            foreach (var panel in new[] { AssistantViewModel.UsualWidth, AssistantViewModel.MinWidth })
            {
                (_host.Width, _host.Height) = (width, height);
                await Settle(300);
                assistant.SetWidth(panel, keep: false);
                await assistant.AddImagesAsync([.. Enumerable.Range(0, 10).Select(capture)]);
                await Settle(400);
                _host.UpdateLayout();
                var where = $"{width}x{height}-{panel}";
                var inPanel = At(Named("AssistantPanel"));
                if (Cut(Named("AssistantPanel")) is { Count: > 0 } cut) _problems.Add($"images {where} ({language}): cut: {string.Join("; ", cut.Take(6))}");
                foreach (var id in new[] { "AssistantMode", "AssistantImageButton", "AssistantInternetChip", "AssistantSend", "AssistantImagesCount", "AssistantImagesPrivate", "AssistantInput" }) Within(id, inPanel, where);
                if (At(Named("AssistantMessages")).Height < 60) _problems.Add($"images {where} ({language}): {At(Named("AssistantMessages")).Height:0} left for the conversation");
                // What the model did to an image is read whole in the list of looks, and no word is broken in two.
                if (Trimmed(Named("AssistantLooksList")).Where(t => t.StartsWith("«" + zoomed + "»", StringComparison.Ordinal)).ToList() is { Count: > 0 } trimmed) _problems.Add($"images {where} ({language}): trimmed: {string.Join("; ", trimmed)}");
                if (language is not ("ja" or "zh-Hans" or "zh-Hant" or "th") && Broken(Named("AssistantPanel")) is { Count: > 0 } broken) _problems.Add($"images {where} ({language}): broken: {string.Join("; ", broken.Take(6))}");
                Shot($"estrecha-caja-{where}-{language}");
                while (assistant.Images.Count > 0) assistant.Images[0].RemoveCommand.Execute(null);

                assistant.OpenViewer(asked.Images, 1);
                await Settle(500);
                _host.UpdateLayout();
                var viewer = At(Named("AssistantImageViewer"));
                foreach (var id in new[] { "AssistantImageViewerTitle", "AssistantImageViewerClose", "AssistantImageViewerImage", "AssistantImageViewerPrevious", "AssistantImageViewerNext" }) Within(id, viewer, where + " viewer");
                if (Cut(Named("AssistantImageViewer")) is { Count: > 0 } lost) _problems.Add($"images {where} viewer ({language}): cut: {string.Join("; ", lost.Take(6))}");
                Shot($"estrecha-visor-{where}-{language}");
                assistant.CloseViewer();
                await Settle(200);
            }
        foreach (var (name, images) in new[] { ("model", info.Images! with { State = AssistantImageStates.Model }), ("missing", info.Images! with { State = AssistantImageStates.Missing }), ("four", info.Images! with { Most = 4 }) })
        {
            assistant.SetInfo(info with { Images = images });
            await assistant.AddImagesAsync([.. Enumerable.Range(0, 5).Select(capture)]);
            await Settle(300);
            _host.UpdateLayout();
            if (Cut(Named("AssistantPanel")) is { Count: > 0 } cut) _problems.Add($"images note {name} ({language}): cut: {string.Join("; ", cut.Take(6))}");
            Within("AssistantImagesNote", At(Named("AssistantPanel")), "note " + name);
            Within("AssistantSend", At(Named("AssistantPanel")), "note " + name);
            Shot($"estrecha-nota-{name}-{language}");
            while (assistant.Images.Count > 0) assistant.Images[0].RemoveCommand.Execute(null);
        }
        (_host.Width, _host.Height) = (2048, 1152);
        assistant.SetInfo(info);
        await Settle(200);
    }

    /// <summary>The words that a wrapped text has no room for, so they go on in the next line without a hyphen.</summary>
    static List<string> Broken(FrameworkElement root)
    {
        var found = new List<string>();
        void Walk(DependencyObject node)
        {
            if (node is FrameworkElement { IsVisible: false }) return;
            if (node is TextBlock { TextWrapping: TextWrapping.Wrap } text && text.ActualWidth > 0)
                foreach (var word in text.Text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
                {
                    var width = new FormattedText(word, System.Globalization.CultureInfo.CurrentUICulture, text.FlowDirection, new Typeface(text.FontFamily, text.FontStyle, text.FontWeight, text.FontStretch),
                        text.FontSize, Brushes.White, 1.0).Width;
                    if (width > text.ActualWidth - text.Padding.Left - text.Padding.Right + 1 && !word.Contains('-', StringComparison.Ordinal)) found.Add($"«{word}» {width:0}→{text.ActualWidth:0}");
                }
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++) Walk(VisualTreeHelper.GetChild(node, i));
        }
        Walk(root);
        return found;
    }
}
