using System.Text.Json;
using System.Text.Json.Serialization;
using ActionTrack.Core.Items;

namespace ActionTrack.Core.Storage;

/// <summary>Thrown when the data file exists but cannot be used. The message names the file.</summary>
public sealed class DataFileException(string message) : Exception(message);

/// <summary>Reads and writes the items JSON file (REQ-STO-1). Output is stable: same items, same bytes (REQ-NFR-5).</summary>
public sealed class DataStore(string path)
{
    private const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public string FilePath => path;

    /// <summary>The stored items, or an empty list when the file does not exist yet. Throws <see cref="DataFileException"/> for a damaged file.</summary>
    public IReadOnlyList<ActionItem> Load()
    {
        if (!File.Exists(path))
        {
            return [];
        }

        DataFile? file;
        try
        {
            file = JsonSerializer.Deserialize<DataFile>(File.ReadAllText(path), JsonOptions);
        }
        catch (JsonException error)
        {
            throw new DataFileException($"{path}: not a valid actiontrack data file ({error.Message})");
        }

        if (file is null || file.Version != CurrentVersion)
        {
            throw new DataFileException($"{path}: unsupported data file version {file?.Version}, expected {CurrentVersion}");
        }

        return file.Items;
    }

    /// <summary>Writes the items, sorted by id. Writes a temp file first so a crash cannot leave a half-written data file.</summary>
    public void Save(IEnumerable<ActionItem> items)
    {
        DataFile file = new(CurrentVersion, items.OrderBy(item => item.Id, StringComparer.Ordinal).ToList());
        string json = JsonSerializer.Serialize(file, JsonOptions);

        string? folder = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path));
        if (folder is not null)
        {
            Directory.CreateDirectory(folder);
        }

        string tempPath = $"{path}.tmp";
        File.WriteAllText(tempPath, json + "\n");
        File.Move(tempPath, path, overwrite: true);
    }

    private sealed record DataFile(int Version, IReadOnlyList<ActionItem> Items);
}
