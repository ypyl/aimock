namespace Aimock;

/// <summary>Mode of operation: "fake", "record", or "replay".</summary>
public sealed class AimockOptions
{
    public string Mode { get; set; } = "fake";

    /// <summary>Directory where recordings are stored (one JSON file per request hash).</summary>
    public string RecordingsPath { get; set; } = "recordings";

    /// <summary>Base URL of the real OpenAI-compatible endpoint used in record mode.</summary>
    public string UpstreamBaseUrl { get; set; } = "https://api.openai.com/v1";

    /// <summary>API key sent upstream in record mode. When empty, the caller's
    /// Authorization header is forwarded as-is.</summary>
    public string? UpstreamApiKey { get; set; }

    /// <summary>Extra headers added to every upstream request in record mode.
    /// Some gateways require routing headers, e.g. x-opencode-session.</summary>
    public Dictionary<string, string> UpstreamHeaders { get; set; } = [];

    /// <summary>Model name advertised in fake responses and on /v1/models.</summary>
    public string FakeModel { get; set; } = "aimock-fake";

    /// <summary>When true, chat completions answer at any path ending in
    /// <c>chat/completions</c> and responses at any path ending in
    /// <c>responses</c>, so a client pointed at a gateway prefix or a deployment
    /// segment reaches aimock unchanged. When false, only
    /// <c>/v1/chat/completions</c> and <c>/v1/responses</c> are served.</summary>
    public bool AcceptAnyBasePath { get; set; } = true;

    /// <summary>Fraction (0..1) of fake-mode requests answered with a fault
    /// instead of a completion. Zero disables faulting.</summary>
    public double FaultRate { get; set; } = 0;

    /// <summary>Which fault a tripping request gets: "cycle", "429", "500",
    /// or "malformed". Cycle rotates by request hash.</summary>
    public string FaultKind { get; set; } = "cycle";

    public static string[] ValidModes => ["fake", "record", "replay"];
}
