using System.Diagnostics;

namespace ClaudePromptStudio;

internal sealed class ClaudeCli
{
    public async Task<string> RunAsync(IReadOnlyList<string> arguments)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "claude",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = new Process { StartInfo = startInfo };
        try
        {
            if (!process.Start())
            {
                throw new InvalidOperationException("Claude Code başlatılamadı.");
            }
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            throw new InvalidOperationException(
                "Claude Code bulunamadı. Önce Claude Code'u kurup terminalde `claude` komutunun çalıştığını doğrulayın.",
                exception);
        }

        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        var output = await outputTask;
        var error = await errorTask;
        var result = string.Join(Environment.NewLine, new[] { output.Trim(), error.Trim() }
            .Where(value => value.Length > 0));

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                string.IsNullOrWhiteSpace(result)
                    ? $"Claude Code işlemi {process.ExitCode} koduyla başarısız oldu."
                    : result);
        }

        return string.IsNullOrWhiteSpace(result) ? "İşlem tamamlandı." : result;
    }
}
