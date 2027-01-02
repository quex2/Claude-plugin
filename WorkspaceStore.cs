using System.Text.Json;

namespace ClaudePromptStudio;

internal sealed class WorkspaceStore
{
    private readonly string _filePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ClaudePromptStudio",
        "workspaces.json");

    public IReadOnlyList<string> Load()
    {
        if (!File.Exists(_filePath))
        {
            return [];
        }

        return JsonSerializer.Deserialize<List<string>>(File.ReadAllText(_filePath))?
            .Where(Directory.Exists)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray() ?? [];
    }

    public void Add(string path)
    {
        if (!Directory.Exists(path))
        {
            throw new DirectoryNotFoundException($"Klasör bulunamadı: {path}");
        }

        var paths = Load().ToList();
        if (paths.Contains(path, StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        paths.Add(path);
        Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);
        File.WriteAllText(_filePath, JsonSerializer.Serialize(paths, new JsonSerializerOptions { WriteIndented = true }));
    }
}
