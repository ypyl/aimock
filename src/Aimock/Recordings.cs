using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Aimock;

public sealed class Recording
{
    /// <summary>SHA-256 hex of the raw request body. File name and lookup key.</summary>
    public string Hash { get; set; } = "";

    /// <summary>Raw request body, kept for debugging recordings.</summary>
    public string Request { get; set; } = "";

    public int Status { get; set; }

    public string? ContentType { get; set; }

    /// <summary>Raw upstream response body.</summary>
    public string Response { get; set; } = "";
}

/// <summary>One JSON file per request hash under RecordingsPath.</summary>
public sealed class RecordingsStore(IOptions<AimockOptions> options)
{
    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
    };

    private readonly string _path = options.Value.RecordingsPath;

    private string FileFor(string hash) => Path.Combine(_path, hash + ".json");

    public Recording? Find(string hash)
    {
        var file = FileFor(hash);
        return File.Exists(file)
            ? JsonSerializer.Deserialize<Recording>(File.ReadAllText(file))
            : null;
    }

    public void Save(Recording recording)
    {
        Directory.CreateDirectory(_path);
        File.WriteAllText(FileFor(recording.Hash), JsonSerializer.Serialize(recording, Json));
    }
}
