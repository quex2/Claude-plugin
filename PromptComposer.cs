namespace ClaudePromptStudio;

internal sealed record PromptSection(string Title, string Text, bool Enabled);

internal sealed record PromptOptions(
    string Request,
    IReadOnlyList<PromptSection> Sections,
    bool Compact);

internal static class PromptComposer
{
    public static string Compose(PromptOptions options)
    {
        var parts = new List<string>();
        var request = options.Request.Trim();
        if (request.Length > 0)
        {
            parts.Add(options.Compact ? $"Görev: {request}" : $"## Görev\n{request}");
        }

        foreach (var section in options.Sections)
        {
            var text = section.Text.Trim();
            if (!section.Enabled || text.Length == 0)
            {
                continue;
            }

            parts.Add(options.Compact
                ? $"{section.Title}: {text}"
                : $"## {section.Title}\n{text}");
        }

        if (parts.Count == 0)
        {
            return string.Empty;
        }

        parts.Add(options.Compact
            ? "Eksik bilgi varsa sor; olmayan ayrıntıları uydurma. Sonucu doğrudan ver."
            : "Eksik veya belirsiz bilgi varsa önce sor. Kaynakta olmayan ayrıntıları uydurma; sonucu istenen biçimde ve gereksiz tekrarsız ver.");
        return string.Join(options.Compact ? "\n" : "\n\n", parts);
    }

    public static int EstimateTokens(string text) => (int)Math.Ceiling(text.Length / 4d);
}
