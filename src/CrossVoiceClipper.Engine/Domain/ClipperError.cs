using CrossVoiceClipper.Engine.Contracts;

namespace CrossVoiceClipper.Engine.Domain;

/// <summary>A typed failure: a stable code (see <see cref="ErrorCodes"/>), named arguments for
/// the localized message, and technical detail kept for diagnostics only.</summary>
public sealed class ClipperException : Exception
{
    public ClipperException(string code, string? detail = null, IReadOnlyDictionary<string, string>? args = null, Exception? inner = null)
        : base(detail is null ? code : code + ": " + detail, inner)
    {
        Code = code;
        Detail = detail ?? inner?.Message;
        Args = args ?? new Dictionary<string, string>();
    }

    public string Code { get; }
    public string? Detail { get; }
    public IReadOnlyDictionary<string, string> Args { get; }

    public ApiErrorDto ToDto() => new(Code, Args, Detail);

    public static Dictionary<string, string> Arg(string name, string value) => new() { [name] = value };
}
