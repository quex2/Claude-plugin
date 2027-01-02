using System.Diagnostics;
using System.Drawing;

namespace ClaudePromptStudio;

internal sealed class AccessGateForm : Form
{
    private readonly AuthenticationService _authentication = new();
    private readonly TextBox _apiKey = new();
    private readonly Label _status = new();
    private readonly Button _continue = new();
    private readonly ComboBox _tier = new();
    private bool _apiKeyVerified;
    private bool _claudeLoginVerified;

    public AppTier SelectedTier { get; private set; }

    public AccessGateForm()
    {
        Text = "Claude Prompt Studio - Giriş";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(640, 590);
        BackColor = Color.FromArgb(21, 26, 32);
        ForeColor = Color.FromArgb(232, 238, 242);
        Font = new Font("Segoe UI", 10);

        var layout = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(28),
            BackColor = BackColor
        };
        Controls.Add(layout);

        var heading = NewLabel("Giriş ve erişim doğrulaması", bold: true);
        heading.Font = new Font("Segoe UI Semibold", 20, FontStyle.Bold);
        layout.Controls.Add(heading);
        layout.Controls.Add(NewLabel("Devam etmek için Claude Code oturumu ve geçerli Anthropic API anahtarı gerekir."));

        var loginActions = new FlowLayoutPanel { AutoSize = true, BackColor = BackColor };
        var login = NewButton("Claude Code ile giriş yap");
        login.Click += (_, _) => StartLogin();
        loginActions.Controls.Add(login);
        var checkLogin = NewButton("Claude oturumunu doğrula");
        checkLogin.Click += async (_, _) => await CheckLoginAsync();
        loginActions.Controls.Add(checkLogin);
        layout.Controls.Add(loginActions);

        var docs = NewButton("Claude Code kurulum sayfası");
        docs.Click += (_, _) => Process.Start(new ProcessStartInfo("https://code.claude.com/docs/en/setup")
        {
            UseShellExecute = true
        });
        layout.Controls.Add(docs);

        layout.Controls.Add(NewLabel("Anthropic API anahtarı", bold: true));
        _apiKey.UseSystemPasswordChar = true;
        _apiKey.Width = 540;
        _apiKey.Height = 32;
        _apiKey.BorderStyle = BorderStyle.FixedSingle;
        _apiKey.BackColor = Color.FromArgb(35, 42, 49);
        _apiKey.ForeColor = ForeColor;
        _apiKey.TextChanged += (_, _) =>
        {
            _apiKeyVerified = false;
            UpdateContinueState();
        };
        layout.Controls.Add(_apiKey);
        var verify = NewButton("API anahtarını doğrula");
        verify.Click += async (_, _) => await VerifyApiKeyAsync();
        layout.Controls.Add(verify);
        layout.Controls.Add(NewLabel("Anahtar yalnızca api.anthropic.com'da doğrulanır; uygulama diske kaydetmez."));
        layout.Controls.Add(NewLabel("Bu kontrol API anahtarının geçerliliğini sınar, Claude abonelik planını değil."));

        layout.Controls.Add(NewLabel("Uygulama özellik profili (Anthropic planı/ödeme değildir)", bold: true));
        _tier.DropDownStyle = ComboBoxStyle.DropDownList;
        _tier.Width = 540;
        _tier.Items.AddRange([
            "Basic - prompt oluşturma",
            "Pro - prompt ve açık kaynak repo marketi",
            "Max - tüm uygulama özellikleri"
        ]);
        _tier.SelectedIndex = 0;
        layout.Controls.Add(_tier);

        _status.AutoSize = true;
        _status.MaximumSize = new Size(540, 0);
        _status.Text = "Önce Claude oturumunu ve API anahtarını doğrulayın.";
        _status.ForeColor = Color.FromArgb(155, 168, 177);
        layout.Controls.Add(_status);

        _continue.Text = "Uygulamaya devam et";
        _continue.AutoSize = true;
        _continue.Enabled = false;
        _continue.Click += (_, _) =>
        {
            SelectedTier = (AppTier)_tier.SelectedIndex;
            DialogResult = DialogResult.OK;
            Close();
        };
        layout.Controls.Add(_continue);
    }

    private async Task CheckLoginAsync()
    {
        _status.Text = "Claude Code oturumu kontrol ediliyor...";
        try
        {
            var result = await _authentication.CheckClaudeCodeLoginAsync();
            _claudeLoginVerified = result.IsAuthenticated;
            _status.Text = result.IsAuthenticated
                ? $"Claude Code girişi doğrulandı. {result.Details}"
                : $"Claude Code girişi gerekli: {result.Details}";
        }
        catch (Exception exception)
        {
            _claudeLoginVerified = false;
            _status.Text = exception.Message;
        }

        UpdateContinueState();
    }

    private async Task VerifyApiKeyAsync()
    {
        _status.Text = "API anahtarı Anthropic'te doğrulanıyor...";
        try
        {
            await _authentication.ValidateApiKeyAsync(_apiKey.Text);
            _apiKeyVerified = true;
            _status.Text = "Anthropic API anahtarı doğrulandı. Anahtar kaydedilmedi.";
        }
        catch (Exception exception)
        {
            _apiKeyVerified = false;
            _status.Text = exception.Message;
        }

        UpdateContinueState();
    }

    private void StartLogin()
    {
        try
        {
            _authentication.StartClaudeCodeLogin();
            _status.Text = "Açılan terminalde Claude Code girişini tamamlayın, sonra oturumu doğrulayın.";
        }
        catch (Exception exception)
        {
            _status.Text = exception.Message;
        }
    }

    private void UpdateContinueState() => _continue.Enabled = _apiKeyVerified && _claudeLoginVerified;

    private static Label NewLabel(string text, bool bold = false) => new()
    {
        Text = text,
        AutoSize = true,
        MaximumSize = new Size(540, 0),
        Margin = new Padding(0, 7, 0, 7),
        ForeColor = bold ? Color.FromArgb(232, 238, 242) : Color.FromArgb(155, 168, 177),
        Font = new Font(bold ? "Segoe UI Semibold" : "Segoe UI", 10, bold ? FontStyle.Bold : FontStyle.Regular)
    };

    private static Button NewButton(string text) => new()
    {
        Text = text,
        AutoSize = true,
        FlatStyle = FlatStyle.Flat,
        BackColor = Color.FromArgb(43, 58, 60),
        ForeColor = Color.FromArgb(120, 214, 174),
        Padding = new Padding(10, 5, 10, 5),
        Margin = new Padding(0, 5, 8, 8)
    };
}
