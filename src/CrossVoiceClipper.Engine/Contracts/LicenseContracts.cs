namespace CrossVoiceClipper.Engine.Contracts;

/// <summary>S11.1 (D175, D176 112 A): Clipper's own license and the components of other authors it includes or downloads, as Ajustes'
/// «Licencias» shows them in both clients. <see cref="Notices"/> is the whole text of THIRD-PARTY-NOTICES.txt («Copiar todo»).</summary>
public sealed record LicensesDto(
    string Version,
    string License,
    string LicenseText,
    string Notice,
    IReadOnlyList<LicenseItemDto> Included,
    IReadOnlyList<LicenseItemDto> Downloaded,
    string Notices);

/// <summary>One component: its notice, and the full license text when Clipper ships it (included components) or the upstream address
/// where it lives (components the first start downloads with their own license files).</summary>
public sealed record LicenseItemDto(string Name, string? Version, string License, string Notice, string? Text, string? Url);
