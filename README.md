# Panelix

**English** · [Türkçe](#türkçe)

Panelix drives a small USB sensor screen from a single Windows exe. It shows live hardware values, a clock, the weather, music and game FPS on the screen through themes you can pick, edit or make yourself. Nothing to install: the libraries are packed into the exe.

![Panelix main window](docs/img/ekran.png)

## Features

- **10 built-in themes**, landscape and portrait: full panel, big numbers, clock and weather, game FPS, music with spectrum, a vinyl record and a paged retro hardware theme. A theme editor lets you change them or start from scratch.
- **Video on the screen:** convert a video and upload it to the screen's own memory, with live values drawn on top of it.
- **Sensors:** CPU, GPU, memory, disks, fans, power and network through LibreHardwareMonitor. Every value has a short explanation in the list.
- **Game FPS** from RivaTuner Statistics Server. On the FPS page, the number updates about 10 times a second.
- **RivaTuner OSD sharing:** send the sensors you choose to RivaTuner's on-screen display.
- **Music:** the current song, album art and a sound spectrum.
- **Weather** from open-meteo, searchable by city.
- **10 languages**, chosen automatically from Windows.
- Imports the screen's original `.turtheme` theme files safely (no BinaryFormatter).
- Low load: only the sensors that the current theme needs are read while the window is closed.

![Themes](docs/img/temalar.png)

![Retro hardware theme](docs/img/retro.png)

## Supported screens

Panelix has been tested with a **5" 800×480 USB-C sensor screen that uses the "Rev C" serial protocol** (ROM 1.87). Other Rev C sizes may work but are untested. Rev A/B/D, WeAct and Lian Li screens are not supported yet.

Panelix is an independent project. It is not affiliated with or endorsed by any screen manufacturer.

## Requirements

- Windows 10 or 11, 64-bit, with .NET Framework 4.7.2 or later (already part of Windows 10 1803+ and Windows 11).
- Administrator rights, so that the hardware sensors can be read. Panelix asks for them when it starts.
- Optional:
  - [RivaTuner Statistics Server](https://www.guru3d.com/download/rtss-rivatuner-statistics-server-download/) for game FPS and on-screen display sharing.
  - The PawnIO driver for some motherboard sensors. Panelix offers to download it when it is needed.

## Getting started

1. Download `Panelix-1.0.0.zip` from [Releases](../../releases) and unzip it anywhere.
2. Close the screen's original app if it is running, so the screen's port is free.
3. Run `Panelix.exe`. The exe is not signed, so Windows SmartScreen may warn you: choose **More info → Run anyway**.
4. Pick a theme under **Themes** and press **Use on screen**.

To look around without a screen, start it with `Panelix.exe --demo`. Demo mode shows realistic sample values.

Your themes and settings are kept in `Documents\Panelix`. The log is at `%LOCALAPPDATA%\Panelix\Panelix.log`.

## Building from source

Panelix is C# WinForms on .NET Framework. It is built with Mono's `mcs` compiler:

```bash
sudo apt install mono-devel        # Debian/Ubuntu
./build.sh lib out                 # writes out/Panelix.exe
WARN="-warn:4" ./build.sh lib out  # same, with all warnings (target: 0)
tests/calistir.sh out/Panelix.exe  # 76 tests
```

The DLLs in `lib/` are embedded into the exe at build time. Developer notes (in Turkish) are in [GELISTIRICI.md](GELISTIRICI.md).

## License

Panelix is free software under the [GNU General Public License v3.0 or later](LICENSE). The screen protocol was written with [turing-smart-screen-python](https://github.com/mathoudebine/turing-smart-screen-python) (GPL-3.0) as a reference. The bundled libraries keep their own licenses: see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

---

## Türkçe

Panelix, küçük USB sensör ekranını tek bir Windows exe'siyle çalıştırır. Ekranda canlı donanım değerlerini, saati, hava durumunu, çalan şarkıyı ve oyun FPS'ini gösterir. Bunları seçebileceğin, düzenleyebileceğin ya da sıfırdan yapabileceğin temalarla gösterir. Kurulum gerekmez; kütüphaneler exe'nin içindedir.

### Özellikler

- **10 yerleşik tema**, yatay ve dikey: Tam panel, Büyük rakamlar, Saat ve hava, Oyun FPS'i, spektrumlu Müzik, dönen Plak ve sayfalı Retro Donanım. Tema düzenleyiciyle bunları değiştirebilir ya da yeni tema yapabilirsin.
- **Ekranda video:** videoyu dönüştürüp ekranın kendi belleğine yükler; canlı değerler videonun üstüne çizilir.
- **Sensörler:** işlemci, ekran kartı, bellek, diskler, fanlar, güç ve ağ (LibreHardwareMonitor). Listede her değerin kısa bir açıklaması var.
- **Oyun FPS'i** RivaTuner Statistics Server'dan gelir. FPS sayfasındaki sayı saniyede yaklaşık 10 kez güncellenir.
- **RivaTuner OSD paylaşımı:** seçtiğin sensörleri RivaTuner'ın oyun içi göstergesine gönderir.
- **Müzik:** çalan şarkı, albüm kapağı ve ses spektrumu.
- **Hava durumu** open-meteo'dan gelir; şehir adıyla aranır.
- **10 dil**, Windows'un dilinden otomatik seçilir.
- Ekranın kendi uygulamasının `.turtheme` tema dosyalarını güvenle içe aktarır (BinaryFormatter kullanılmaz).
- Düşük yük: pencere kapalıyken yalnızca ekrandaki temanın ihtiyaç duyduğu sensörler okunur.

### Desteklenen ekranlar

Panelix, **"Rev C" seri protokolünü kullanan 5" 800×480 USB-C sensör ekranıyla** (ROM 1.87) denendi. Diğer Rev C boyutları çalışabilir ama denenmedi. Rev A/B/D, WeAct ve Lian Li ekranları henüz desteklenmiyor.

Panelix bağımsız bir projedir. Hiçbir ekran üreticisiyle bağlantısı yoktur ve onların onayını almamıştır.

### Gereksinimler

- Windows 10 ya da 11, 64 bit. Ayrıca .NET Framework 4.7.2 ya da üstü gerekir; Windows 10 1803 ve sonrası ile Windows 11'de zaten var.
- Yönetici yetkisi: donanım sensörlerini okumak için gerekir. Panelix açılışta bu yetkiyi ister.
- İsteğe bağlı:
  - Oyun FPS'i ve OSD paylaşımı için RivaTuner Statistics Server.
  - Bazı anakart sensörleri için PawnIO sürücüsü. Gerektiğinde Panelix indirmeyi önerir.

### Başlarken

1. [Releases](../../releases) sayfasından `Panelix-1.0.0.zip` dosyasını indir ve istediğin yere aç.
2. Ekranın kendi uygulaması açıksa kapat; ekranın bağlantı noktası boş olmalı.
3. `Panelix.exe` dosyasını çalıştır. Exe imzasız olduğu için Windows SmartScreen uyarı verebilir. **Ek bilgi → Yine de çalıştır** ile aç.
4. **Temalar** sayfasından bir tema seç ve **Ekranda kullan** düğmesine bas.

Ekran olmadan denemek için `Panelix.exe --demo` ile aç. Demo modu gerçekçi örnek değerler gösterir.

Temaların ve ayarların `Belgeler\Panelix` klasöründe durur. Günlük dosyası `%LOCALAPPDATA%\Panelix\Panelix.log` konumundadır.

### Kaynaktan derleme

Yukarıdaki **Building from source** bölümüne bak: Mono `mcs` ile `./build.sh lib out` komutu `out/Panelix.exe` dosyasını üretir. Geliştirici notları [GELISTIRICI.md](GELISTIRICI.md) dosyasında.

### Lisans

Panelix, [GNU GPL v3.0 ya da sonrası](LICENSE) lisanslı özgür yazılımdır. Ekran protokolü [turing-smart-screen-python](https://github.com/mathoudebine/turing-smart-screen-python) (GPL-3.0) referans alınarak yazıldı. Exe'ye gömülü kütüphaneler kendi lisanslarını korur; ayrıntılar [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) dosyasında.
