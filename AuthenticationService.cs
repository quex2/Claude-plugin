using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace ClaudePromptStudio;

internal sealed class AuthenticationService
{
    private static readonly HttpClient Client = new();

    public async Task ValidateApiKeyAsync(string apiKey)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            throw new InvalidOperationException("Anthropic API anahtarını girin.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.anthropic.com/v1/models");
        request.Headers.Add("x-api-key", apiKey.Trim());
        request.Headers.Add("anthropic-version", "2023-06-01");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var response = await Client.SendAsync(request);
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            throw new InvalidOperationException("API anahtarı geçersiz veya iptal edilmiş.");
        }

        var details = await response.Content.ReadAsStringAsync();
        throw new InvalidOperationException(
            $"Anthropic API doğrulaması başarısız ({(int)response.StatusCode}): {details}");
    }

    public async Task<(bool IsAuthenticated, string Details)> CheckClaudeCodeLoginAsync()
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "claude",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        startInfo.ArgumentList.Add("auth");
        startInfo.ArgumentList.Add("status");

        using var process = new Process { StartInfo = startInfo };
        try
        {
            if (!process.Start())
            {
                throw new InvalidOperationException("Claude Code oturum kontrolü başlatılamadı.");
            }
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            throw new InvalidOperationException(
                "Claude Code CLI bulunamadı. Önce kurup PATH'e ekleyin.",
                exception);
        }

        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        var result = string.Join(Environment.NewLine, new[] {
            (await outputTask).Trim(),
            (await errorTask).Trim()
        }.Where(value => value.Length > 0));
        var normalized = result.ToLowerInvariant();
        var explicitlySignedOut = normalized.Contains("not logged in", StringComparison.Ordinal) ||
                                  normalized.Contains("logged out", StringComparison.Ordinal) ||
                                  normalized.Contains("unauthenticated", StringComparison.Ordinal) ||
                                  normalized.Contains("\"loggedin\":false", StringComparison.Ordinal) ||
                                  normalized.Contains("\"loggedin\": false", StringComparison.Ordinal);
        var explicitlySignedIn = normalized.Contains("logged in", StringComparison.Ordinal) ||
                                 normalized.Contains("authenticated", StringComparison.Ordinal) ||
                                 normalized.Contains("\"loggedin\":true", StringComparison.Ordinal) ||
                                 normalized.Contains("\"loggedin\": true", StringComparison.Ordinal);
        var jsonLoginState = ReadJsonLoginState(result);

        if (process.ExitCode == 0 &&
            !explicitlySignedOut &&
            (explicitlySignedIn || jsonLoginState == true))
        {
            return (true, string.IsNullOrWhiteSpace(result) ? "Claude Code oturumu açık." : result);
        }

        return (false, string.IsNullOrWhiteSpace(result)
            ? "Claude Code oturumu bulunamadı veya doğrulanamadı. Giriş yapıp tekrar kontrol edin."
            : result);
    }

    private static bool? ReadJsonLoginState(string output)
    {
        try
        {
            using var document = JsonDocument.Parse(output);
            return document.RootElement.ValueKind == JsonValueKind.Object &&
                   document.RootElement.TryGetProperty("loggedIn", out var loggedIn) &&
                   loggedIn.ValueKind is JsonValueKind.True or JsonValueKind.False
                ? loggedIn.GetBoolean()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public void StartClaudeCodeLogin()
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = "/k claude auth login",
            UseShellExecute = true
        });
    }
}
