# LIVEBACK

Karakter (ASCII) tabanlı, ultra düşük RAM'li hareketli Windows duvar kağıdı uygulaması.

Görüntü yerine sahneler **karakterlerle** çizilir: video duvar kağıtları yüzlerce MB RAM yerken
LIVEBACK hücre ızgarası (char + renk indeksi) üzerinde çalışır — tipik kullanımda sistemde
**~30-50 MB** RAM tutar. Kare içinde tahsis yoktur; glyph'ler tek tek önbelleklenir ve yalnızca
**değişen hücreler** ekrana basılır.

## Özellikler

- **Karakter motoru**: sabit hücre ızgarası (örn. 240×67), kare başına sıfır bellek tahsisi,
  `(karakter, renk)` glyph önbelleği, dirty-rectangle çizim
- **WorkerW katmanı**: pencere masaüstü simgelerinin *arkasına* yerleşir (Progman 0x052C hilesi)
- **11 yerel paket**: Let It Happen (Tame Impala + kayan şarkı sözü), **F-35 Görev Döngüsü**
  (seyir → parçalanmış teknik görünüm → füze atışı + kaçış manevraları), Matrix Yağmuru,
  Okyanus Gecesi, Kamp Ateşi, Yıldız Sıçraması, Kutup Işıkları, Neon Sürüş, Yağmurlu Şehir,
  Kış Gecesi, Lofi Gece
- **Paket Ekle bölümü**: `.livepack` dosyasını sürükle-bırak ya da seç; program paketi okuyup
  arka planı kurar
- **Canlı önizleme**: ana sayfada seçilen paket panel içinde animasyonlu oynar
- **Ayarlar**: kare hızı (fps), duraklat, Windows başlangıcında gizli çalıştır
- Tepsi simgesi: paneli göster / duraklat / çıkış

## Kurulum

### A) Hazır paket (varsa)

[Releases](https://github.com/fatihhacioglu2012-jpg/LIVEBACK/releases) sayfasında
`Liveback-*-win-x64.zip` varsa: indir → klasöre çıkar → `Liveback.exe`'yi çalıştır.
Kurulum gerekmez; .NET çalışma zamanı paketin içindedir.

> Windows SmartScreen ilk çalıştırmada uyarı verebilir (imzasız exe):
> "Daha fazla bilgi → Yine de çalıştır" ile geçilir.

### B) Kendin derle

1. [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)'yı kur (tek seferlik).
2. Depoyu indir: yeşil **Code** düğmesi → **Download ZIP** → çıkar
   (veya `git clone https://github.com/fatihhacioglu2012-jpg/LIVEBACK.git`).
3. Klasördeki `build.bat` dosyasına çift tıkla — derleme bitince çıktı
   `dist\Liveback\Liveback.exe` olur.
4. `Liveback.exe`'yi çalıştır: **Arka Planlar** sayfasından bir sahne seçip
   **Duvar Kağıdı Yap**'a bas.
5. Paneli kapattığında uygulama tepside çalışmayı sürdürür; tamamen çıkmak için
   tepsi simgesi → **Çıkış**. Windows başlangıcında gizli başlaması için
   **Ayarlar** → "Windows başlangıcında arka planda çalıştır".

## Derleme komutu (manuel)

.NET 8 SDK gerekir:

```bat
dotnet build src\Liveback -c Release

:: tek klasör çıktı (kendi .NET runtime'ıyla birlikte):
dotnet publish src\Liveback -c Release -r win-x64 --self-contained true ^
  -p:PublishSingleFile=false -o dist\Liveback
```

`dist\Liveback\Liveback.exe` çalıştırılır. İlk açılışta 10 yerel paket
`%APPDATA%\Liveback\packs` altına kurulur.

> İnce kurulum: `--self-contained false` ile sadece ~2 MB'lık çıktı alırsınız; bu durumda
> [.NET Desktop Runtime 8](https://dotnet.microsoft.com/download/dotnet/8.0) yüklü olmalıdır.

## Paket biçimi (.livepack)

`.livepack` dosyası **zip** biçiminde bir pakettir; içinde arka planın çalışması için
gerekli her şey vardır:

```
paketim.livepack
├── manifest.json          ← sahne tanımı
└── frames/
    ├── sahne_00.txt       ← karakter kareleri ({i} numarasıyla eşleşir)
    ├── sahne_01.txt
    └── ...
```

### manifest.json

```json
{
  "format": 1,
  "name": "Paketim",
  "author": "Ben",
  "description": "Ne anlattığını buraya yaz",
  "fps": 12,
  "background": "#07060d",
  "font": "Consolas",
  "cell": { "width": 8, "height": 16 },
  "layers": [
    {
      "source": "frames/sahne_{i}.txt",
      "frames": 24,
      "frameRate": 10,
      "gravity": "center",
      "offsetY": -4,
      "color": "#c8d0e8",
      "map": { ".": "#2a2f4a", "#": "#ffb46b" },
      "effects": [
        { "type": "shimmer", "speed": 0.35, "strength": 0.35 },
        { "type": "wave", "amp": 2, "speed": 1, "wavelength": 30, "axis": "y" },
        { "type": "scroll", "speed": 9, "axis": "x" },
        { "type": "colorCycle", "colors": ["#7dffb0", "#6be3ff"], "speed": 0.05 },
        { "type": "pulse", "speed": 0.18, "strength": 0.3 },
        { "type": "glitch", "speed": 1, "strength": 0.2, "chance": 0.02 },
        { "type": "flicker", "speed": 3, "strength": 0.5, "chance": 0.004 }
      ]
    }
  ],
  "particles": [
    { "type": "rain",  "count": 110, "chars": ["|", "."], "colors": ["#39ff6e"],
      "speedMin": 16, "speedMax": 30, "wind": 0.6 },
    { "type": "snow",  "count": 160, "chars": ["·", "*"], "colors": ["#e8f2ff"],
      "speedMin": 2.5, "speedMax": 7, "sway": 4 },
    { "type": "stars", "count": 90,  "chars": ["·", "+"], "colors": ["#9a90ff"],
      "twinkle": true },
    { "type": "float", "count": 26,  "chars": ["·", "*"], "colors": ["#ffb35c"],
      "speedMin": 4, "speedMax": 9, "sway": 3 }
  ]
}
```

Alanlar:

| Alan | Anlamı |
|---|---|
| `fps` | genel kare hızı üst sınırı |
| `cell` | hücre piksel boyutu (küçült = daha çok karakter/detay) |
| `source` | `{i}` yerine `00`, `01`… gelir; tek kare için `frames: 1` |
| `frameRate` | kare animasyon hızı (fps); verilmezse 8 |
| `gravity` | `center` · `top` · `bottom` · `left` · `right` (birleşik: `bottom-left`) |
| `offsetX/offsetY` | hücre cinsinden kaydırma |
| `color` / `map` | varsayılan renk ve karakter→renk eşlemesi |
| `effects` | yukarıdaki listeden birleştirilebilir |
| `particles` | `rain` · `snow` · `stars` · `float` sistemleri |

Kareler txt dosyalarıdır: boşluk = saydam, diğer her karakter çizilir. Kareler aynı
boyutta olmalıdır (kaydırma efektli katmanlar için şart).

### Sözleri düzenlemek

Örnek: `let-it-happen.livepack` dosyasını zip olarak aç,
`frames/lyrics_00.txt` içindeki satırı istediğin sözlerle değiştir, tekrar paketle.
Uzun metin otomatik olarak soldan sağa kayar.

### Paket üretici

Bu depodaki 10 paket `tools/genpacks.py` ile üretilir:

```bash
python3 tools/genpacks.py
```

Kendi üreticini yazmak yerine mevcut fonksiyonları kopyalayıp yeni sahne ekleyebilirsin.

## Mimari

```
src/Liveback/
├── Program.cs                     giriş: duvar kağıdı + panel thread'leri
├── Engine/
│   ├── CellBuffer.cs              char + renk-ink ızgarası, dirty hesabı
│   ├── Scene.cs                   manifest → katman/efekt değerlendirme
│   ├── ParticleSystem.cs          rain/snow/stars/float
│   ├── GlyphRenderer.cs           glyph bitmap önbelleği, dirty-rect çizim
│   ├── WallpaperForm.cs           WorkerW yerleşimi + Paint
│   └── WallpaperController.cs     timer döngüsü, komut kuyruğu (thread-safe)
├── Packs/
│   ├── PackManifest.cs            JSON modeli
│   └── PackManager.cs             kur / listele / sil / ayarlar
└── UI/
    ├── ShellForm.cs / NavButton.cs / Theme.cs    koyu modern kabuk
    ├── HomePage.cs / PackCard.cs / PreviewSnapshot.cs
    ├── AddPage.cs                 .livepack yükleme (sürükle-bırak)
    └── SettingsPage.cs            fps / duraklat / başlangıçta çalıştır
```

## Notlar

- Paneli kapatınca uygulama tepside çalışmayı sürdürür; tamamen çıkmak için
  tepsi simgesi → Çıkış.
- Duvar kağıdı "simge göster" (Win+D) durumunda da çalışır; kaynak tüketimini
  Ayarlar'dan fps'yi düşürerek azaltabilirsin.
