using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ClaudePromptStudio;

internal sealed record PublicRepository(
    string FullName,
    string HtmlUrl,
    string CloneUrl,
    string? Description,
    int Stars,
    string License);

internal sealed class RepositoryCatalog
{
    private static readonly HttpClient Client = CreateClient();

    public async Task<IReadOnlyList<PublicRepository>> SearchAsync(string query, int page)
    {
        var terms = string.IsNullOrWhiteSpace(query) ? "is:public archived:false" : $"{query} is:public archived:false";
        var uri = $"https://api.github.com/search/repositories?q={Uri.EscapeDataString(terms)}&sort=stars&order=desc&per_page=50&page={page}";
        using var response = await Client.GetAsync(uri);
        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException(
                $"GitHub araması başarısız ({(int)response.StatusCode}): {detail}");
        }

        await using var stream = await response.Content.ReadAsStreamAsync();
        var result = await JsonSerializer.DeserializeAsync<SearchResponse>(stream);
        return (result?.Items ?? [])
            .Where(item =>
                !string.IsNullOrWhiteSpace(item.License?.Key) &&
                item.License.Key != "other" &&
                item.License.SpdxId != "NOASSERTION")
            .Select(item => new PublicRepository(
                item.FullName,
                item.HtmlUrl,
                item.CloneUrl,
                item.Description,
                item.StargazersCount,
                item.License!.SpdxId ?? item.License.Key!.ToUpperInvariant()))
            .ToArray();
    }

    public async Task CloneAsync(PublicRepository repository, string destination)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "git",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        startInfo.ArgumentList.Add("clone");
        startInfo.ArgumentList.Add("--");
        startInfo.ArgumentList.Add(repository.CloneUrl);
        startInfo.ArgumentList.Add(destination);

        using var process = new Process { StartInfo = startInfo };
        try
        {
            if (!process.Start())
            {
                throw new InvalidOperationException("Git clone işlemi başlatılamadı.");
            }
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            throw new InvalidOperationException("Git bulunamadı. Git'i kurup PATH'e ekleyin.", exception);
        }

        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        var output = await outputTask;
        var error = await errorTask;
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                string.Join(Environment.NewLine, new[] { output.Trim(), error.Trim() }
                    .Where(line => line.Length > 0)));
        }
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("ClaudePromptStudio", "1.0"));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return client;
    }

    private sealed class SearchResponse
    {
        [JsonPropertyName("items")]
        public List<RepositoryItem>? Items { get; set; }
    }

    private sealed class RepositoryItem
    {
        [JsonPropertyName("full_name")]
        public string FullName { get; set; } = "";

        [JsonPropertyName("html_url")]
        public string HtmlUrl { get; set; } = "";

        [JsonPropertyName("clone_url")]
        public string CloneUrl { get; set; } = "";

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("stargazers_count")]
        public int StargazersCount { get; set; }

        [JsonPropertyName("license")]
        public RepositoryLicense? License { get; set; }
    }

    private sealed class RepositoryLicense
    {
        [JsonPropertyName("key")]
        public string? Key { get; set; }

        [JsonPropertyName("spdx_id")]
        public string? SpdxId { get; set; }
    }
}
