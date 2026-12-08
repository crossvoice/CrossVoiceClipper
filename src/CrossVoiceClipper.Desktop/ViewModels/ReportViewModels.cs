using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using CrossVoiceClipper.Desktop.Localization;
using CrossVoiceClipper.Desktop.Ui;
using CrossVoiceClipper.Engine.Client;
using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Desktop.ViewModels;

/// <summary>An area a report can be about (D135), named in the interface language.</summary>
public sealed record ReportAreaItem(string Id)
{
    public string Label => Loc.Text("Report.Area." + Id);
    public override string ToString() => Label;
}

/// <summary>One error or warning of «Lo que se enviará» (102 B), with its replaced names marked.</summary>
public sealed record ReportEventRow(ReportEventDto Event, string Time, Geometry Icon, Brush IconBrush, string Message, string Code);

/// <summary>A report sent from this PC (sheet 104 case 3).</summary>
public sealed record SentReportRow(string When, string Subject, string Excerpt, string Reference);

/// <summary>The report form, screen 102 B (D138): what the user writes on the left, and on the right everything else the
/// report carries, gathered as a draft by the Engine with names and paths replaced. «Enviar informe» sends that draft, as
/// shown, and nothing sends it by itself (D33).</summary>
public sealed class ReportViewModel : ObservableObject
{
    readonly ShellViewModel _shell;
    string _type = ReportCatalog.Technical;
    ReportAreaItem? _area;
    string _text = "";
    string _contact = "";
    ReportPreviewDto? _preview;
    IReadOnlyList<ReportEventRow> _events = [];
    ReportEventRow? _selected;
    bool _loading = true;
    bool _sending;
    ReportSentDto? _sent;
    HostApiException? _error;
    int _sentCount;

    public ReportViewModel(ShellViewModel shell) : base(followLanguage: true)
    {
        _shell = shell;
        // When gathering the draft failed, the same button gathers it again (review of S10).
        SendCommand = new RelayCommand(async () => { if (_preview is null) await LoadAsync(); else await SendAsync(); }, () => CanSend || CanReload);
        Areas = Build(_type);
    }

    public ICommand SendCommand { get; }

    // ------------------------------------------------------------------ what the user writes

    public bool IsTechnical
    {
        get => _type == ReportCatalog.Technical;
        set { if (value) SetType(ReportCatalog.Technical); }
    }

    public bool IsSuggestion
    {
        get => _type == ReportCatalog.Suggestion;
        set { if (value) SetType(ReportCatalog.Suggestion); }
    }

    void SetType(string type)
    {
        if (_type == type) return;
        _type = type;
        Areas = Build(type);
        Area = null;
        Raise(nameof(IsTechnical));
        Raise(nameof(IsSuggestion));
        Raise(nameof(Areas));
    }

    static IReadOnlyList<ReportAreaItem> Build(string type) => ReportCatalog.AreasOf(type).Select(a => new ReportAreaItem(a)).ToList();

    public IReadOnlyList<ReportAreaItem> Areas { get; private set; }

    public ReportAreaItem? Area
    {
        get => _area;
        set { if (Set(ref _area, value)) Changed(); }
    }

    public string Text
    {
        get => _text;
        set
        {
            if (!Set(ref _text, value ?? "")) return;
            Raise(nameof(CounterText));
            Raise(nameof(TextTooLong));
            Changed();
        }
    }

    public string CounterText => Loc.Format("Report.Counter", ("count", _text.Length.ToString("N0", Loc.Instance.Culture)), ("max", ReportCatalog.MaxText.ToString("N0", Loc.Instance.Culture)));
    public bool TextTooLong => _text.Length > ReportCatalog.MaxText;

    public string Contact
    {
        get => _contact;
        set
        {
            if (!Set(ref _contact, value ?? "")) return;
            Raise(nameof(ContactInvalid));
            Changed();
        }
    }

    /// <summary>The email is optional and, when written, has to read as one (point 2).</summary>
    public bool ContactInvalid => _contact.Trim().Length > 0 && !System.Text.RegularExpressions.Regex.IsMatch(_contact.Trim(),
        @"\A[A-Za-z0-9.!#$%&'*+/=?^_`{|}~-]+@[A-Za-z0-9](?:[A-Za-z0-9.-]{0,251}[A-Za-z0-9])?\.[A-Za-z]{2,63}\z");

    /// <summary>Something written that closing would lose (point 8).</summary>
    public bool HasText => _text.Trim().Length > 0 || _contact.Trim().Length > 0;

    void Changed()
    {
        // A change after a failed send starts over: the error belonged to what was sent. A draft that could not be gathered
        // keeps its error until «Reintentar» gathers it again.
        if (_error is not null && _preview is not null) Error = null;
        CommandManager.InvalidateRequerySuggested();
        Raise(nameof(CanSend));
        Raise(nameof(HasText));
    }

    // ------------------------------------------------------------------ what the report carries

    public bool Loading
    {
        get => _loading;
        private set
        {
            if (!Set(ref _loading, value)) return;
            Raise(nameof(CanSend));
            Raise(nameof(EventsTitle));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public ReportPreviewDto? Preview
    {
        get => _preview;
        private set
        {
            Set(ref _preview, value);
            Raise(nameof(ClipperText));
            Raise(nameof(WindowsText));
            Raise(nameof(GpuText));
            Raise(nameof(EventsTitle));
            Raise(nameof(EventsNote));
            Raise(nameof(NoEvents));
            Raise(nameof(SizeText));
            Raise(nameof(CanSend));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public string ClipperText => _preview is null ? "" : _preview.System.ClipperVersion + " · " + Loc.Text("Lang." + _preview.System.Language);
    public string WindowsText => _preview?.System.OperatingSystem ?? "";
    public string GpuText => _preview?.System is not { } s ? "" : s.GpuName is null ? Loc.Text("Report.NoGpu")
        : string.Join(" · ", new[] { s.GpuName, s.GpuMemoryBytes is long m ? Display.GpuMemory(m) : null, s.GpuDriver is { } d ? Loc.Format("Report.Driver", ("version", d)) : null }.Where(t => t is not null));

    public string EventsTitle => _preview is null ? Loc.Text(_loading ? "Report.Events.Title.Loading" : "Report.Events.Title.Failed")
        : Loc.Format("Report.Events.Title", ("count", _preview.Events.Count.ToString("N0", Loc.Instance.Culture)));

    /// <summary>When the last 7 days hold more than the report takes, it says how many are left out.</summary>
    public string? EventsNote => _preview is { } p && p.Errors + p.Warnings > p.Events.Count
        ? Loc.Format("Report.Events.Newest", ("count", p.Events.Count.ToString("N0", Loc.Instance.Culture)), ("total", (p.Errors + p.Warnings).ToString("N0", Loc.Instance.Culture)))
        : null;

    public bool NoEvents => _preview is { Events.Count: 0 };

    /// <summary>About how much the report weighs, as the mockup shows («≈ 6 KB»).</summary>
    public string SizeText => _preview is null ? "" : Loc.Format("Report.Size", ("size", Display.Bytes(JsonSerializer.SerializeToUtf8Bytes(_preview).LongLength + Encoding.UTF8.GetByteCount(_text))));

    public IReadOnlyList<ReportEventRow> Events
    {
        get => _events;
        private set => Set(ref _events, value);
    }

    public ReportEventRow? SelectedEvent
    {
        get => _selected;
        set
        {
            if (Set(ref _selected, value)) Raise(nameof(SelectedDetails));
        }
    }

    /// <summary>The selected event exactly as it goes: its time, its data with the replaced names, and its detail or that a
    /// tool's text was left out.</summary>
    public string SelectedDetails
    {
        get
        {
            if (_selected?.Event is not { } item) return "";
            var text = new StringBuilder();
            void Line(string key, string value) => text.Append(Loc.Text(key).PadRight(10)).AppendLine(value);
            Line("Report.Field.Time", item.Time.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture));
            if (item.Args.Count > 0) Line("Report.Field.Data", string.Join(" · ", item.Args.Select(a => a.Key + " = " + a.Value)));
            if (item.DetailRemoved) Line("Report.Field.Detail", "‹" + Loc.Text("Report.DetailRemoved") + "›");
            else if (item.Detail is { Length: > 0 } detail) Line("Report.Field.Detail", detail.Replace("\r", "").Replace("\n", "\n" + new string(' ', 10)));
            return text.ToString().TrimEnd();
        }
    }

    // ------------------------------------------------------------------ sending

    public bool Sending
    {
        get => _sending;
        private set
        {
            if (!Set(ref _sending, value)) return;
            Raise(nameof(CanSend));
            Raise(nameof(CanEdit));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    public bool CanEdit => !_sending && _sent is null;

    /// <summary>The draft could not be gathered: «Reintentar» gathers it again.</summary>
    public bool CanReload => _preview is null && !_loading && !_sending;

    public bool CanSend => !_sending && _sent is null && _preview is not null && !Loading && _text.Trim().Length > 0 && !TextTooLong
        && _area is not null && !ContactInvalid;

    public ReportSentDto? Sent
    {
        get => _sent;
        private set
        {
            Set(ref _sent, value);
            Raise(nameof(IsSent));
            Raise(nameof(SentTitle));
            Raise(nameof(CanSend));
            Raise(nameof(CanEdit));
        }
    }

    public bool IsSent => _sent is not null;

    public string SentTitle => _sent is null ? "" : _sent.Reference is { } reference
        ? Loc.Format("Report.Sent.Title", ("reference", reference)) : Loc.Text("Report.Sent.TitleNoReference");

    public HostApiException? Error
    {
        get => _error;
        private set
        {
            Set(ref _error, value);
            Raise(nameof(ErrorText));
            Raise(nameof(ErrorStatus));
            Raise(nameof(HasError));
            Raise(nameof(IsLimit));
        }
    }

    public bool HasError => _error is not null;
    public bool IsLimit => _error?.Code == ErrorCodes.ReportLimit;

    /// <summary>A failed send: its title and help, and that the text stays in the form (sheet 104 cases 4 and 5).</summary>
    public string ErrorText => _error is null ? "" : Display.ErrorTitle(_error.Code, _error.Error.Args) + " " + Display.ErrorHelp(_error.Code, _error.Error.Args);

    /// <summary>What the service answered, shown in the form itself: the diagnostics window is behind it (review of S10).</summary>
    public string? ErrorStatus => _error?.Error.Args.GetValueOrDefault("status") is { Length: > 0 } status ? Loc.Format("Report.ErrorStatus", ("status", status)) : null;

    public int SentCount
    {
        get => _sentCount;
        private set
        {
            Set(ref _sentCount, value);
            Raise(nameof(SentLinkText));
        }
    }

    public string SentLinkText => Loc.Format("Report.SentLink", ("count", _sentCount.ToString("N0", Loc.Instance.Culture)));

    /// <summary>Gathers the draft: what the report will carry besides what the user writes.</summary>
    public async Task LoadAsync()
    {
        Loading = true;
        Error = null;
        try
        {
            var words = ReportCatalog.TokenKinds.ToDictionary(k => k, k => Loc.Text("Report.Token." + k));
            Preview = await _shell.Client.PreviewReportAsync(new ReportPreviewRequest(Loc.Instance.Language, words));
            Events = Preview.Events.Select(Row).ToList();
            SelectedEvent = Events.FirstOrDefault();
            SentCount = (await _shell.Client.SentReportsAsync()).Count;
        }
        catch (HostApiException ex)
        {
            Error = ex;
        }
        finally
        {
            Loading = false;
        }
    }

    ReportEventRow Row(ReportEventDto item)
    {
        var (icon, brush) = item.Level == DiagnosticLevels.Error ? (Icons.Alert, "Clipper.Error") : (Icons.Alert, "Clipper.Warning");
        var message = Display.EventMessage(new DiagnosticEventDto(item.Time, item.Level, item.Code, item.Args, item.Detail, "host"));
        return new ReportEventRow(item, Time(item.Time), icon, (Brush)Application.Current.FindResource(brush), message, item.Code);
    }

    static string Time(DateTimeOffset when)
    {
        var local = when.ToLocalTime();
        return local.Date == DateTime.Today ? local.ToString("t", Loc.Instance.Culture) : local.ToString("d MMM", Loc.Instance.Culture);
    }

    async Task SendAsync()
    {
        if (!CanSend || _preview is null || _area is null) return;
        Sending = true;
        Error = null;
        try
        {
            // The reader of the report gets each event's text in English (D138 point 3).
            var texts = _preview.Events.Select(e => new ReportEventTextDto(
                Display.EventTitleIn(e.Code, e.Args, Languages.English), Display.EventHelpIn(e.Code, e.Args, Languages.English))).ToList();
            var contact = _contact.Trim();
            Sent = await _shell.Client.SendReportAsync(new ReportSendRequest(_preview.DraftId, _type, _area.Id, _text, contact.Length == 0 ? null : contact, texts));
            SentCount++;
        }
        catch (HostApiException ex)
        {
            // A draft the Host no longer has (a restarted Host) is gathered again, so «Reintentar» can send it; the message stays.
            if (ex.Code == ErrorCodes.ReportDraftExpired) await LoadAsync();
            Error = ex;
        }
        finally
        {
            Sending = false;
        }
    }

    /// <summary>The reports sent from this PC (sheet 104 case 3).</summary>
    public async Task<IReadOnlyList<SentReportRow>> SentReportsAsync()
    {
        try
        {
            var sent = await _shell.Client.SentReportsAsync();
            return sent.Select(r => new SentReportRow(Display.DateAndTime(r.SentUtc),
                Loc.Text("Report.Type." + r.Type) + " · " + Loc.Text("Report.Area." + r.Area), "«" + r.Excerpt + "»", r.Reference ?? "—")).ToList();
        }
        catch (HostApiException) { return []; }
    }
}
