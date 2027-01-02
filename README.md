# Claude Prompt Studio

Windows masaüstü uygulaması: GitHub açık kaynak repo araması/klonlama, Claude Code terminali, Claude eklenti-marketplace yönetimi ve token tasarruflu prompt oluşturmayı tek araçta birleştirir. Adobe yazılımları içermez; ücretsiz GIMP, Krita ve Blender indirme sayfalarına bağlantılar sunar.

## Giriş ve özellik profilleri

Uygulama açılırken Claude Code CLI oturumu (`claude auth status`) ve Anthropic API anahtarı ayrı ayrı doğrulanır. Giriş ekranından CLI oturumu başlatılabilir; API anahtarı Anthropic'in `GET /v1/models` endpoint'ine gönderilir, diske yazılmaz ve doğrulama tamamlanınca saklanmaz. Bu API kontrolü Claude.ai aboneliğini veya ödeme durumunu doğrulamaz.

Basic, Pro ve Max bu sürümde yalnızca yerel özellik profilleridir; Anthropic aboneliği, ödeme veya güvenli sunucu tarafı yetkilendirme değildir. Basic prompt oluşturma, Pro repo marketi ve ücretsiz araçlar, Max tüm özellikleri (eklenti marketplace yönetimi dahil) açar. Kullanıcı profili yerel olarak seçebildiğinden, bu profiller ücretli plan/paywall olarak kullanılmamalıdır.

## Kullanım

- **Prompt oluştur:** isteğini yaz, gerçekçi yazı/görsel tasarım/kod şablonlarından birini seç, kullanmak istemediğin bölümleri kapat ve promptu kopyala. Token sayısı yaklaşık olarak karakter sayısının dörtte biriyle hesaplanır; gerçek model tokenizasyonu değildir.
- **Repo market:** GitHub'ın public repository aramasında sorgu yapar; GitHub'ın lisans tanıdığı repo sonuçlarını listeler, seçileni `git clone` ile indirir ve repo yolunu yerel listeye kaydeder. Arama GitHub API limitlerine tabidir ve her sorguda en fazla 50 sonucu gösterir.
- **Eklenti ve marketplace yönetimi (Max profili):** Claude Code'un kurulu olması ve `claude` komutunun PATH üzerinde bulunması gerekir. Marketplace kaynağı ekleyip marketplace'leri listeleyebilir/kaldırabilir; eklentileri kurabilir, etkinleştirebilir, devre dışı bırakabilir veya kaldırabilirsin.
- **Claude terminali:** seçilen/klonlanan proje klasöründe `claude` komutunu Windows terminalinde başlatır. Repo sayfasındaki varsayılan `open` tetikleyicisini yazıp Enter'a basarak da seçili repoda Claude'u açabilirsin. Üretilen prompt panoya kopyalanıp Claude açılabilir. Uygulama Claude Code'u veya kimlik doğrulamayı kendisi kurmaz; resmi Claude Code kurulumunu ve hesabını önceden hazırla.
- **Arayüz:** koyu/açık tema değiştirilebilir, hızlı açılış tetikleyicisi düzenlenebilir. Prompt bölümleri ayrı ayrı açılıp kapatılabilir.
- **Ücretsiz görsel araçlar:** uygulama resmi GIMP, Krita ve Blender indirme sayfalarını açar.

Repo marketi tüm GitHub verisini kendi sunucusunda indekslemez; sorguları GitHub'ın API'sine gönderir. Claude Code ve repository/eklenti içeriği güvenilir olmayabilir: Claude'a repo açmadan veya marketplace eklentisi kurmadan önce kaynağı incele. Uygulama kendi başına binlerce model/ajan sağlamaz; kullanılabilir özellikler kurduğun Claude Code ve eklentilere bağlıdır.

## Windows'ta derleme

Bu proje .NET 8 WinForms kullanır. Windows'ta aşağıdaki komutlar tek dosyalı, kendi çalışma zamanını içeren x64 uygulama üretir:

```powershell
dotnet publish .\ClaudePromptStudio.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true
```

Çıktı: `bin\Release\net8.0-windows\win-x64\publish\ClaudePromptStudio.exe`