namespace Controlify.Protocol;

/// <summary>An error that is reported to the client as <c>{"ok":false,"e":{code,msg}}</c>.</summary>
public sealed class ProtocolException : Exception
{
    public ProtocolException(string code, string message) : base(message) => Code = code;

    public ProtocolException() : this(ErrorCodes.Internal, "Internal error.") { }

    public ProtocolException(string message) : this(ErrorCodes.Internal, message) { }

    public ProtocolException(string message, Exception innerException) : base(message, innerException) => Code = ErrorCodes.Internal;

    public string Code { get; }
}
