using System.Diagnostics;
using System.Drawing;

namespace ClaudePromptStudio;

internal sealed class MainForm : Form
{
    private static readonly Color BackgroundColor = Color.FromArgb(18, 22, 27);
    private static readonly Color PanelColor = Color.FromArgb(27, 33, 40);
    private static readonly Color AccentColor = Color.FromArgb(120, 214, 174);
    private static readonly Color TextColor = Color.FromArgb(232, 238, 242);
    private static readonly Color MutedColor = Color.FromArgb(155, 168, 177);
    private readonly ClaudeCli _claude = new();
    private readonly RepositoryCatalog _catalog = new();
    private readonly WorkspaceStore _workspaceStore = new();
    private readonly TextBox _request = NewTextBox(multiline: true);
    private readonly TextBox _role = NewTextBox(multiline: true);
    private readonly TextBox _context = NewTextBox(multiline: true);
    private readonly TextBox _style = NewTextBox(multiline: true);
    private readonly TextBox _format = NewTextBox(multiline: true);
    private readonly TextBox _constraints = NewTextBox(multiline: true);
    private readonly TextBox _result = NewTextBox(multiline: true, readOnly: true);
    private readonly CheckBox _roleEnabled = NewToggle("Rol", true);
    private readonly CheckBox _contextEnabled = NewToggle("Bağlam", true);
    private readonly CheckBox _styleEnabled = NewToggle("Üslup", true);
    private readonly CheckBox _formatEnabled = NewToggle("Çıktı biçimi", true);
    private readonly CheckBox _constraintsEnabled = NewToggle("Kısıtlar", true);
    private readonly CheckBox _compactEnabled = NewToggle("Kısa prompt (daha az token)", true);
    private readonly Label _tokenCount = NewLabel("Yaklaşık token: 0", bold: true);
    private readonly TextBox _pluginId = NewTextBox();
    private readonly TextBox _marketplaceSource = NewTextBox();
    private readonly TextBox _projectDirectory = NewTextBox();
    private readonly TextBox _pluginLog = NewTextBox(multiline: true, readOnly: true);
    private readonly TextBox _repoQuery = NewTextBox();
    private readonly TextBox _repoParent = NewTextBox();
    private readonly TextBox _repoStatus = NewTextBox(multiline: true, readOnly: true);
    private readonly TextBox _quickLaunchKeyword = NewTextBox();
    private readonly TextBox _quickLaunchInput = NewTextBox();
    private readonly CheckBox _quickLaunchEnabled = NewToggle("Tek kelimeyle repo açma etkin", true);
    private readonly DataGridView _repositories = new();
    private readonly ListBox _workspaces = new();
    private readonly ComboBox _preset = new();
    private readonly Panel _content = new();
    private readonly AppTier _tier;
    private int _repoPage = 1;
    private bool _darkTheme = true;

    public MainForm(AppTier tier)
    {
        _tier = tier;
        Text = $"Claude Prompt Studio - {tier}";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1000, 680);
        Size = new Size(1240, 820);
        BackColor = BackgroundColor;
        ForeColor = TextColor;
        Font = new Font("Segoe UI", 10);

        var shell = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = BackgroundColor
        };
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230));
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        Controls.Add(shell);

        shell.Controls.Add(BuildSidebar(), 0, 0);
        _content.Dock = DockStyle.Fill;
        _content.AutoScroll = true;
        shell.Controls.Add(_content, 1, 0);
        ShowPromptPage();
    }

    private Control BuildSidebar()
    {
        var sidebar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(18),
            BackColor = Color.FromArgb(23, 28, 34)
        };
        var brand = NewLabel("CLAUDE\nPROMPT STUDIO", bold: true);
        brand.Font = new Font("Segoe UI Semibold", 16, FontStyle.Bold);
        brand.ForeColor = AccentColor;
        brand.Size = new Size(190, 64);
        sidebar.Controls.Add(brand);
        sidebar.Controls.Add(NewLabel("Prompt ve eklenti asistanı"));
        AddNavButton(sidebar, "Prompt oluştur", ShowPromptPage);
        if (_tier != AppTier.Basic)
        {
            AddNavButton(sidebar, "Open-source repo market", ShowRepositoryPage);
            AddNavButton(sidebar, "Ücretsiz görsel araçlar", ShowToolsPage);
        }
        if (_tier == AppTier.Max)
        {
            AddNavButton(sidebar, "Eklenti yönetimi", ShowPluginPage);
        }
        AddNavButton(sidebar, "Arayüz ayarları", ShowSettingsPage);
        return sidebar;
    }

    private void AddNavButton(Control parent, string text, Action action)
    {
        var button = NewButton(text);
        button.Width = 190;
        button.Height = 44;
        button.TextAlign = ContentAlignment.MiddleLeft;
        button.Click += (_, _) => action();
        parent.Controls.Add(button);
    }

    private void ShowPromptPage()
    {
        _content.Controls.Clear();
        var page = NewPage();
        AddPageHeading(page, "Düz metinden kullanışlı prompt", "Bölümleri ihtiyacına göre aç/kapat; kısa mod gereksiz metni azaltır.");

        _preset.DropDownStyle = ComboBoxStyle.DropDownList;
        _preset.Items.Clear();
        _preset.Items.AddRange(["Genel", "Gerçekçi yazı", "Görsel tasarım", "Kod"]);
        _preset.SelectedIndex = 0;
        _preset.SelectedIndexChanged -= OnPresetChanged;
        _preset.SelectedIndexChanged += OnPresetChanged;
        page.Controls.Add(Card("Şablon", LabeledControl("Prompt türü", _preset)));

        var inputCard = NewCard();
        var inputLayout = NewVerticalLayout();
        inputLayout.Controls.Add(NewLabel("Ne yapmak istiyorsun?", bold: true));
        _request.PlaceholderText = "Örn. Yağmurlu bir akşamda geçen, gündelik ayrıntıları doğal ve inandırıcı olan kısa bir hikâye yaz.";
        _request.Height = 92;
        inputLayout.Controls.Add(_request);
        inputCard.Controls.Add(inputLayout);
        page.Controls.Add(inputCard);

        var sections = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = BackgroundColor
        };
        AddPromptSection(sections, _roleEnabled, _role, "Rol / yaklaşım", "Dikkatli bir yazar gibi davran; doğal ve inandırıcı ayrıntılar kullan.");
        if (_tier != AppTier.Basic)
        {
            AddPromptSection(sections, _contextEnabled, _context, "Bağlam", "Kaynak bilgileri ve hedef kitle: ");
            AddPromptSection(sections, _styleEnabled, _style, "Üslup", "Sade, akıcı ve gerçekçi; klişelerden kaçın.");
            AddPromptSection(sections, _formatEnabled, _format, "Çıktı biçimi", "İstenen uzunluk ve yapı: ");
        }
        if (_tier == AppTier.Max)
        {
            AddPromptSection(sections, _constraintsEnabled, _constraints, "Kısıtlar", "Olmayan bilgileri uydurma; tekrarları ve gereksiz süslemeleri çıkar.");
        }
        page.Controls.Add(sections);

        var options = new FlowLayoutPanel
        {
            AutoSize = true,
            Dock = DockStyle.Top,
            BackColor = BackgroundColor
        };
        options.Controls.Add(_compactEnabled);
        var generate = NewButton("Prompt oluştur");
        generate.Click += (_, _) => GeneratePrompt();
        options.Controls.Add(generate);
        var copy = NewButton("Kopyala");
        copy.Click += (_, _) => CopyPrompt();
        options.Controls.Add(copy);
        var launch = NewButton("Claude'i bu repoda aç");
        launch.Click += (_, _) => OpenClaudeWithPrompt();
        options.Controls.Add(launch);
        options.Controls.Add(_tokenCount);
        page.Controls.Add(Card("Üretim", options));

        _result.Height = 205;
        page.Controls.Add(Card("Hazır prompt", _result));
        _content.Controls.Add(page);
        ApplyThemeTo(_content, _darkTheme);
    }

    private void ShowRepositoryPage()
    {
        _content.Controls.Clear();
        var page = NewPage();
        AddPageHeading(page, "Open-source repo market", "GitHub'da ara, lisansı tanınan açık kaynak repoları klonla ve Claude Code ile o klasörde çalış.");

        var searchLayout = NewVerticalLayout();
        searchLayout.Controls.Add(NewLabel("Repository, konu veya anahtar kelime", bold: true));
        _repoQuery.PlaceholderText = "Örn. claude code plugin";
        searchLayout.Controls.Add(_repoQuery);
        var searchActions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, BackColor = PanelColor };
        var search = NewButton("GitHub'da ara");
        search.Click += async (_, _) =>
        {
            _repoPage = 1;
            await SearchRepositoriesAsync();
        };
        searchActions.Controls.Add(search);
        var previous = NewButton("Önceki");
        previous.Click += async (_, _) =>
        {
            if (_repoPage > 1)
            {
                _repoPage--;
                await SearchRepositoriesAsync();
            }
        };
        searchActions.Controls.Add(previous);
        var next = NewButton("Sonraki");
        next.Click += async (_, _) =>
        {
            _repoPage++;
            await SearchRepositoriesAsync();
        };
        searchActions.Controls.Add(next);
        searchLayout.Controls.Add(searchActions);
        page.Controls.Add(Card("GitHub araması", searchLayout));

        _repositories.Columns.Clear();
        _repositories.Columns.Add("Name", "Repository");
        _repositories.Columns.Add("License", "Lisans");
        _repositories.Columns.Add("Stars", "Stars");
        _repositories.Columns.Add("Description", "Açıklama");
        _repositories.Columns[0].FillWeight = 22;
        _repositories.Columns[1].FillWeight = 12;
        _repositories.Columns[2].FillWeight = 8;
        _repositories.Columns[3].FillWeight = 58;
        _repositories.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _repositories.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _repositories.MultiSelect = false;
        _repositories.ReadOnly = true;
        _repositories.AllowUserToAddRows = false;
        _repositories.RowHeadersVisible = false;
        _repositories.Height = 300;
        _repositories.BackgroundColor = PanelColor;
        _repositories.GridColor = Color.FromArgb(62, 70, 77);
        _repositories.DefaultCellStyle.BackColor = Color.FromArgb(35, 42, 49);
        _repositories.DefaultCellStyle.ForeColor = TextColor;
        _repositories.DefaultCellStyle.SelectionBackColor = Color.FromArgb(43, 82, 67);
        _repositories.DefaultCellStyle.SelectionForeColor = TextColor;
        page.Controls.Add(Card("Sonuçlar (açık kaynak lisansı tanınanlar)", _repositories));

        var cloneLayout = NewVerticalLayout();
        cloneLayout.Controls.Add(NewLabel("Klonlama hedefi (üst klasör)", bold: true));
        _repoParent.Text = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var targetRow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, BackColor = PanelColor };
        _repoParent.Width = 620;
        targetRow.Controls.Add(_repoParent);
        var chooseParent = NewButton("Hedef seç");
        chooseParent.Click += (_, _) =>
        {
            using var dialog = new FolderBrowserDialog { Description = "Repository'lerin klonlanacağı üst klasörü seçin" };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                _repoParent.Text = dialog.SelectedPath;
            }
        };
        targetRow.Controls.Add(chooseParent);
        var clone = NewButton("Seçili repoyu klonla");
        clone.Click += async (_, _) => await CloneSelectedRepositoryAsync();
        targetRow.Controls.Add(clone);
        cloneLayout.Controls.Add(targetRow);
        page.Controls.Add(Card("Repo ekle", cloneLayout));

        var workspaceLayout = NewVerticalLayout();
        _workspaces.Height = 110;
        _workspaces.Width = 780;
        _workspaces.BackColor = Color.FromArgb(35, 42, 49);
        _workspaces.ForeColor = TextColor;
        workspaceLayout.Controls.Add(_workspaces);
        var workspaceActions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, BackColor = PanelColor };
        var addLocal = NewButton("Mevcut klasörü ekle");
        addLocal.Click += (_, _) => AddLocalWorkspace();
        workspaceActions.Controls.Add(addLocal);
        var openClaude = NewButton("Seçili repoda Claude'i aç");
        openClaude.Click += (_, _) => OpenSelectedWorkspace();
        workspaceActions.Controls.Add(openClaude);
        workspaceLayout.Controls.Add(workspaceActions);
        page.Controls.Add(Card("Eklenen repolar", workspaceLayout));

        _quickLaunchKeyword.Text = "open";
        _quickLaunchInput.PlaceholderText = "Tetikleme kelimesini yazıp Enter'a bas";
        _quickLaunchInput.Width = 430;
        _quickLaunchInput.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter)
            {
                return;
            }

            e.SuppressKeyPress = true;
            if (_quickLaunchEnabled.Checked &&
                _quickLaunchInput.Text.Trim().Equals(_quickLaunchKeyword.Text.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                OpenSelectedWorkspace();
            }
            else
            {
                _repoStatus.Text = $"Tetikleme kelimesi eşleşmedi. Ayarlı kelime: {_quickLaunchKeyword.Text}";
            }
        };
        var quickLayout = NewVerticalLayout();
        quickLayout.Controls.Add(_quickLaunchEnabled);
        quickLayout.Controls.Add(NewLabel("Tetikleme kelimesi"));
        quickLayout.Controls.Add(_quickLaunchKeyword);
        quickLayout.Controls.Add(_quickLaunchInput);
        page.Controls.Add(Card("Hızlı Claude açılışı", quickLayout));

        _repoStatus.Height = 80;
        page.Controls.Add(Card("İşlem durumu", _repoStatus));
        _content.Controls.Add(page);
        RefreshWorkspaceList();
        ApplyThemeTo(_content, _darkTheme);
    }

    private async Task SearchRepositoriesAsync()
    {
        _repoStatus.Text = "GitHub'dan arıyor...";
        try
        {
            var results = await _catalog.SearchAsync(_repoQuery.Text.Trim(), _repoPage);
            _repositories.Rows.Clear();
            foreach (var repository in results)
            {
                var rowIndex = _repositories.Rows.Add(
                    repository.FullName,
                    repository.License,
                    repository.Stars,
                    repository.Description ?? "");
                _repositories.Rows[rowIndex].Tag = repository;
            }
            _repoStatus.Text = $"{results.Count} açık kaynak repo gösteriliyor (sayfa {_repoPage}). GitHub araması en fazla 50 sonuç/sayfa döndürür.";
        }
        catch (Exception exception)
        {
            _repoStatus.Text = $"Arama hatası: {exception.Message}";
        }
    }

    private async Task CloneSelectedRepositoryAsync()
    {
        if (_repositories.SelectedRows.Count == 0 ||
            _repositories.SelectedRows[0].Tag is not PublicRepository repository)
        {
            MessageBox.Show(this, "Önce listeden bir repository seçin.", "Repo seçilmedi",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var parent = _repoParent.Text.Trim();
        if (!Directory.Exists(parent))
        {
            MessageBox.Show(this, "Klonlama hedef klasörü bulunamadı.", "Geçersiz klasör",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var destination = Path.Combine(parent, repository.FullName.Split('/').Last());
        if (Directory.Exists(destination))
        {
            MessageBox.Show(this, $"Hedef klasör zaten var: {destination}", "Klasör mevcut",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _repoStatus.Text = $"{repository.FullName} klonlanıyor...";
        try
        {
            await _catalog.CloneAsync(repository, destination);
            _workspaceStore.Add(destination);
            _projectDirectory.Text = destination;
            RefreshWorkspaceList();
            _workspaces.SelectedItem = destination;
            _repoStatus.Text = $"Repo eklendi: {destination}";
        }
        catch (Exception exception)
        {
            _repoStatus.Text = $"Klonlama hatası: {exception.Message}";
        }
    }

    private void AddLocalWorkspace()
    {
        using var dialog = new FolderBrowserDialog { Description = "Claude Code ile kullanmak istediğiniz repo klasörünü seçin" };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _workspaceStore.Add(dialog.SelectedPath);
            _projectDirectory.Text = dialog.SelectedPath;
            RefreshWorkspaceList();
            _workspaces.SelectedItem = dialog.SelectedPath;
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "Repo eklenemedi",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RefreshWorkspaceList()
    {
        _workspaces.Items.Clear();
        try
        {
            foreach (var path in _workspaceStore.Load())
            {
                _workspaces.Items.Add(path);
            }
        }
        catch (Exception exception)
        {
            _repoStatus.Text = $"Kayıtlı repo listesi okunamadı: {exception.Message}";
        }
    }

    private void OpenSelectedWorkspace()
    {
        if (_workspaces.SelectedItem is not string path)
        {
            MessageBox.Show(this, "Önce eklenen repo listesinden bir klasör seçin.", "Repo seçilmedi",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _projectDirectory.Text = path;
        OpenClaudeTerminal();
    }

    private void OpenClaudeWithPrompt()
    {
        if (string.IsNullOrWhiteSpace(_result.Text))
        {
            MessageBox.Show(this, "Önce prompt oluşturun.", "Prompt hazır değil",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Clipboard.SetText(_result.Text);
        MessageBox.Show(this, "Prompt panoya kopyalandı. Claude Code açılınca yapıştırabilirsiniz.",
            "Prompt hazır", MessageBoxButtons.OK, MessageBoxIcon.Information);
        OpenClaudeTerminal();
    }

    private static void AddPromptSection(Control parent, CheckBox toggle, TextBox input, string title, string initialText)
    {
        if (string.IsNullOrWhiteSpace(input.Text))
        {
            input.Text = initialText;
        }
        input.Height = 58;
        var layout = NewVerticalLayout();
        layout.Controls.Add(toggle);
        layout.Controls.Add(input);
        parent.Controls.Add(Card(title, layout));
    }

    private void OnPresetChanged(object? sender, EventArgs e)
    {
        switch (_preset.SelectedItem?.ToString())
        {
            case "Gerçekçi yazı":
                _role.Text = "Dikkatli bir yazar gibi davran; doğal ve inandırıcı ayrıntılar kullan.";
                _style.Text = "Sade, akıcı ve gerçekçi; gündelik ayrıntılar ekle, klişelerden kaçın.";
                _format.Text = "Kısa sahneler ve doğal diyaloglar kullan; olay akışını tutarlı tut.";
                break;
            case "Görsel tasarım":
                _role.Text = "Deneyimli bir görsel tasarım danışmanı gibi düşün.";
                _style.Text = "Uygulanabilir, özgün ve görsel olarak tutarlı öneriler sun.";
                _format.Text = "Renk paleti, kompozisyon ve uygulanabilir adımlar halinde yanıtla.";
                break;
            case "Kod":
                _role.Text = "Kıdemli bir yazılım geliştirici gibi düşün.";
                _style.Text = "Mevcut proje kalıplarına uy; en basit güvenilir çözümü tercih et.";
                _format.Text = "Önce çözümü, sonra ilgili kodu ve doğrulama adımlarını ver.";
                break;
        }
    }

    private void GeneratePrompt()
    {
        var prompt = PromptComposer.Compose(new PromptOptions(
            _request.Text,
            [
                new PromptSection("Rol", _role.Text, _roleEnabled.Checked),
                new PromptSection("Bağlam", _context.Text, _contextEnabled.Checked),
                new PromptSection("Üslup", _style.Text, _styleEnabled.Checked),
                new PromptSection("Çıktı biçimi", _format.Text, _formatEnabled.Checked),
                new PromptSection("Kısıtlar", _constraints.Text, _constraintsEnabled.Checked)
            ],
            _compactEnabled.Checked));
        _result.Text = prompt;
        _tokenCount.Text = $"Yaklaşık token: {PromptComposer.EstimateTokens(prompt)}";
    }

    private void CopyPrompt()
    {
        if (string.IsNullOrWhiteSpace(_result.Text))
        {
            MessageBox.Show(this, "Önce bir prompt oluşturun.", "Kopyalanacak metin yok",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Clipboard.SetText(_result.Text);
    }

    private void ShowPluginPage()
    {
        _content.Controls.Clear();
        var page = NewPage();
        AddPageHeading(page, "Claude Code eklentileri", "Komutlar Claude Code CLI üzerinden çalışır; eklentileri yalnızca güvendiğin kaynaklardan kur.");
        var installCard = NewCard();
        var installLayout = NewVerticalLayout();
        installLayout.Controls.Add(NewLabel("Eklenti adı veya eklenti@marketplace", bold: true));
        _pluginId.PlaceholderText = "Örn. plugin-name@marketplace-name";
        installLayout.Controls.Add(_pluginId);
        var actions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, BackColor = PanelColor };
        AddPluginAction(actions, "Kur", "install");
        AddPluginAction(actions, "Etkinleştir", "enable");
        AddPluginAction(actions, "Devre dışı bırak", "disable");
        AddPluginAction(actions, "Kaldır", "uninstall");
        var list = NewButton("Kurulu eklentileri listele");
        list.Click += async (_, _) => await RunPluginCommandAsync(["plugin", "list"]);
        actions.Controls.Add(list);
        installLayout.Controls.Add(actions);
        installCard.Controls.Add(installLayout);
        page.Controls.Add(installCard);

        var marketplaceCard = NewCard();
        var marketplaceLayout = NewVerticalLayout();
        marketplaceLayout.Controls.Add(NewLabel("Marketplace GitHub deposu, Git URL'si veya yerel kaynak", bold: true));
        _marketplaceSource.PlaceholderText = "Örn. owner/repo veya https://...";
        marketplaceLayout.Controls.Add(_marketplaceSource);
        var marketplaceActions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, BackColor = PanelColor };
        var addMarketplace = NewButton("Marketplace ekle");
        addMarketplace.Click += async (_, _) =>
        {
            var source = _marketplaceSource.Text.Trim();
            if (source.Length == 0)
            {
                MessageBox.Show(this, "Marketplace kaynağını girin.", "Kaynak gerekli",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            await RunPluginCommandAsync(["plugin", "marketplace", "add", source]);
        };
        marketplaceActions.Controls.Add(addMarketplace);
        var listMarketplaces = NewButton("Marketplace'leri listele");
        listMarketplaces.Click += async (_, _) => await RunPluginCommandAsync(["plugin", "marketplace", "list"]);
        marketplaceActions.Controls.Add(listMarketplaces);
        var removeMarketplace = NewButton("Marketplace kaldır");
        removeMarketplace.Click += async (_, _) =>
        {
            var name = _marketplaceSource.Text.Trim();
            if (name.Length == 0)
            {
                MessageBox.Show(this, "Kaldırılacak marketplace adını girin.", "Ad gerekli",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            await RunPluginCommandAsync(["plugin", "marketplace", "remove", name]);
        };
        marketplaceActions.Controls.Add(removeMarketplace);
        marketplaceLayout.Controls.Add(marketplaceActions);
        marketplaceCard.Controls.Add(marketplaceLayout);
        page.Controls.Add(marketplaceCard);

        var terminalCard = NewCard();
        var terminalLayout = NewVerticalLayout();
        terminalLayout.Controls.Add(NewLabel("Proje klasöründe Claude Code terminali aç", bold: true));
        var directoryRow = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, BackColor = PanelColor };
        _projectDirectory.ReadOnly = true;
        _projectDirectory.Width = 620;
        _projectDirectory.PlaceholderText = "Önce bir proje klasörü seçin";
        directoryRow.Controls.Add(_projectDirectory);
        var chooseFolder = NewButton("Klasör seç");
        chooseFolder.Click += (_, _) =>
        {
            using var dialog = new FolderBrowserDialog { Description = "Claude Code ile açılacak proje klasörünü seçin" };
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                _projectDirectory.Text = dialog.SelectedPath;
            }
        };
        directoryRow.Controls.Add(chooseFolder);
        terminalLayout.Controls.Add(directoryRow);
        var openTerminal = NewButton("Terminalde Claude Code'u başlat");
        openTerminal.Click += (_, _) => OpenClaudeTerminal();
        terminalLayout.Controls.Add(openTerminal);
        terminalCard.Controls.Add(terminalLayout);
        page.Controls.Add(terminalCard);

        _pluginLog.Height = 280;
        page.Controls.Add(Card("Claude Code çıktısı", _pluginLog));
        _content.Controls.Add(page);
        ApplyThemeTo(_content, _darkTheme);
    }

    private void AddPluginAction(Control parent, string text, string command)
    {
        var button = NewButton(text);
        button.Click += async (_, _) =>
        {
            var id = _pluginId.Text.Trim();
            if (id.Length == 0)
            {
                MessageBox.Show(this, "Önce eklenti adını girin.", "Eklenti adı gerekli",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            await RunPluginCommandAsync(["plugin", command, id]);
        };
        parent.Controls.Add(button);
    }

    private void OpenClaudeTerminal()
    {
        var directory = _projectDirectory.Text.Trim();
        if (directory.Length == 0 || !Directory.Exists(directory))
        {
            MessageBox.Show(this, "Önce geçerli bir proje klasörü seçin.", "Klasör gerekli",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            var confirm = MessageBox.Show(this,
                "Claude Code bu repository'deki dosyaları okuyabilir/değiştirebilir ve araç çalıştırabilir. Yalnızca güvendiğiniz projelerde devam edin.",
                "Claude Code erişimini onayla", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (confirm != DialogResult.Yes)
            {
                return;
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = "/k claude",
                WorkingDirectory = directory,
                UseShellExecute = true
            });
        }
        catch (Exception exception)
        {
            MessageBox.Show(this, exception.Message, "Terminal açılamadı",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task RunPluginCommandAsync(IReadOnlyList<string> arguments)
    {
        _pluginLog.Text = "Komut çalıştırılıyor...";
        try
        {
            _pluginLog.Text = await _claude.RunAsync(arguments);
        }
        catch (Exception exception)
        {
            _pluginLog.Text = $"Hata: {exception.Message}";
        }
    }

    private void ShowToolsPage()
    {
        _content.Controls.Clear();
        var page = NewPage();
        AddPageHeading(page, "Ücretsiz görsel araçlar", "Adobe gerektirmeyen ücretsiz seçenekler; indirme sayfalarını resmi sitelerinden aç.");
        AddToolCard(page, "GIMP", "Ücretsiz, açık kaynaklı fotoğraf düzenleme.", "https://www.gimp.org/downloads/");
        AddToolCard(page, "Krita", "Ücretsiz, açık kaynaklı çizim ve illüstrasyon.", "https://krita.org/en/download/");
        AddToolCard(page, "Blender", "Ücretsiz, açık kaynaklı 3B modelleme ve görsel tasarım.", "https://www.blender.org/download/");
        _content.Controls.Add(page);
        ApplyThemeTo(_content, _darkTheme);
    }

    private void ShowSettingsPage()
    {
        _content.Controls.Clear();
        var page = NewPage();
        AddPageHeading(page, "Arayüz ayarları", "Görünümü değiştirebilirsin; prompt bölümlerinin aç/kapa seçenekleri Prompt oluştur sayfasındadır.");
        page.Controls.Add(NewLabel($"Etkin yerel özellik profili: {_tier}. Bu seçim Anthropic hesabının aboneliğini doğrulamaz.", bold: true));
        var theme = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
        theme.Items.AddRange(["Koyu", "Açık"]);
        theme.SelectedIndex = _darkTheme ? 0 : 1;
        theme.SelectedIndexChanged += (_, _) =>
        {
            _darkTheme = theme.SelectedIndex == 0;
            ApplyThemeTo(this, _darkTheme);
        };
        var appearance = NewVerticalLayout();
        appearance.Controls.Add(LabeledControl("Renk görünümü", theme));
        appearance.Controls.Add(_quickLaunchEnabled);
        appearance.Controls.Add(LabeledControl("Tek kelimeyle açılış tetikleyicisi", _quickLaunchKeyword));
        page.Controls.Add(Card("Görünüm ve kısayollar", appearance));
        _content.Controls.Add(page);
        ApplyThemeTo(_content, _darkTheme);
    }

    private void ApplyThemeTo(Control root, bool dark)
    {
        var background = dark ? BackgroundColor : Color.FromArgb(242, 245, 247);
        var panel = dark ? PanelColor : Color.White;
        var foreground = dark ? TextColor : Color.FromArgb(28, 35, 40);
        var muted = dark ? MutedColor : Color.FromArgb(75, 88, 98);
        var input = dark ? Color.FromArgb(35, 42, 49) : Color.FromArgb(250, 252, 253);
        var button = dark ? Color.FromArgb(43, 58, 60) : Color.FromArgb(222, 239, 230);
        var accent = dark ? AccentColor : Color.FromArgb(23, 112, 78);

        void Visit(Control control)
        {
            switch (control)
            {
                case TextBox:
                case ListBox:
                    control.BackColor = input;
                    control.ForeColor = foreground;
                    break;
                case DataGridView grid:
                    grid.BackgroundColor = panel;
                    grid.DefaultCellStyle.BackColor = input;
                    grid.DefaultCellStyle.ForeColor = foreground;
                    grid.DefaultCellStyle.SelectionBackColor = dark ? Color.FromArgb(43, 82, 67) : Color.FromArgb(197, 228, 211);
                    grid.DefaultCellStyle.SelectionForeColor = foreground;
                    break;
                case Button:
                    control.BackColor = button;
                    control.ForeColor = accent;
                    break;
                case CheckBox:
                    control.BackColor = panel;
                    control.ForeColor = foreground;
                    break;
                case Label:
                    control.BackColor = panel;
                    control.ForeColor = foreground;
                    break;
                case FlowLayoutPanel:
                case TableLayoutPanel:
                case Panel:
                case Form:
                    control.BackColor = control == _content || control == this
                        ? background
                        : panel;
                    control.ForeColor = foreground;
                    break;
                default:
                    control.BackColor = panel;
                    control.ForeColor = muted;
                    break;
            }

            foreach (Control child in control.Controls)
            {
                Visit(child);
            }
        }

        Visit(root);
    }

    private static void AddToolCard(Control parent, string name, string description, string url)
    {
        var layout = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, BackColor = PanelColor };
        layout.Controls.Add(NewLabel(description));
        var button = NewButton($"{name} indirme sayfasını aç");
        button.Click += (_, _) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        layout.Controls.Add(button);
        parent.Controls.Add(Card(name, layout));
    }

    private static Panel NewPage() => new()
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        Padding = new Padding(28),
        BackColor = BackgroundColor
    };

    private static void AddPageHeading(Control parent, string title, string subtitle)
    {
        var heading = NewVerticalLayout();
        var titleLabel = NewLabel(title, bold: true);
        titleLabel.Font = new Font("Segoe UI Semibold", 22, FontStyle.Bold);
        titleLabel.ForeColor = TextColor;
        heading.Controls.Add(titleLabel);
        heading.Controls.Add(NewLabel(subtitle));
        parent.Controls.Add(heading);
    }

    private static Control Card(string title, Control content)
    {
        var card = NewCard();
        var layout = NewVerticalLayout();
        layout.Controls.Add(NewLabel(title, bold: true));
        content.Dock = DockStyle.Top;
        layout.Controls.Add(content);
        card.Controls.Add(layout);
        return card;
    }

    private static Panel NewCard() => new()
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        Padding = new Padding(14),
        Margin = new Padding(0, 8, 0, 8),
        BackColor = PanelColor
    };

    private static FlowLayoutPanel NewVerticalLayout() => new()
    {
        Dock = DockStyle.Top,
        AutoSize = true,
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        BackColor = PanelColor
    };

    private static TextBox NewTextBox(bool multiline = false, bool readOnly = false) => new()
    {
        Multiline = multiline,
        ReadOnly = readOnly,
        ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None,
        BorderStyle = BorderStyle.FixedSingle,
        BackColor = Color.FromArgb(35, 42, 49),
        ForeColor = TextColor,
        Font = new Font("Segoe UI", 10),
        Width = 780,
        Height = 30,
        Margin = new Padding(0, 5, 0, 8),
        AcceptsReturn = multiline
    };

    private static CheckBox NewToggle(string text, bool isChecked) => new()
    {
        Text = text,
        Checked = isChecked,
        AutoSize = true,
        ForeColor = TextColor,
        BackColor = PanelColor,
        Margin = new Padding(0, 6, 0, 3)
    };

    private static Label NewLabel(string text, bool bold = false) => new()
    {
        Text = text,
        AutoSize = true,
        ForeColor = bold ? TextColor : MutedColor,
        Font = new Font(bold ? "Segoe UI Semibold" : "Segoe UI", 10, bold ? FontStyle.Bold : FontStyle.Regular),
        Margin = new Padding(0, 5, 0, 5)
    };

    private static Button NewButton(string text) => new()
    {
        Text = text,
        AutoSize = true,
        FlatStyle = FlatStyle.Flat,
        BackColor = Color.FromArgb(43, 58, 60),
        ForeColor = AccentColor,
        Padding = new Padding(10, 5, 10, 5),
        Margin = new Padding(3, 5, 8, 5)
    };

    private static Control LabeledControl(string label, Control control)
    {
        var layout = NewVerticalLayout();
        layout.Controls.Add(NewLabel(label));
        layout.Controls.Add(control);
        return layout;
    }
}
