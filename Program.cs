namespace ClaudePromptStudio;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var accessGate = new AccessGateForm();
        if (accessGate.ShowDialog() == DialogResult.OK)
        {
            Application.Run(new MainForm(accessGate.SelectedTier));
        }
    }
}
