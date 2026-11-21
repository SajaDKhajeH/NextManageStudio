namespace Studio.Application.Common.Interfaces;

/// <summary>Network details of the current HTTP caller, for audit trails. Values are caller-controlled and untrusted text.</summary>
public interface IClientInfoAccessor
{
    /// <summary>Remote address of the connection (never a client-supplied forwarding header); <c>null</c> outside a request.</summary>
    string IpAddress { get; }

    /// <summary>Raw <c>User-Agent</c> header; <c>null</c> when absent or outside a request.</summary>
    string UserAgent { get; }
}
