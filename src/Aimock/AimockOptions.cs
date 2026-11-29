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

    public static string[] ValidModes => ["fake", "record", "replay"];
}
