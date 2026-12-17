# Panelix geliştirici notları

Tek exe (C# WinForms, .NET Framework 4.7.2). Sürüm 1.0.0.

## Derleme
- `./build.sh lib <çıktı klasörü>`: Mono `mcs` ile derler; dil dosyası, lisanslar, simge, iki küçük video ve `lib/` içindeki DLL'ler exe'ye gömülür.
- Uyarı denetimi: `WARN="-warn:4" ./build.sh lib /tmp/x` (0 uyarı hedefi).
- Derleme numarası `10 + git commit sayısı`, tarih derleme günü (`src/Panelix/BuildInfo.cs`, otomatik üretilir).

## Klasörler
- `src/Panelix`: ayarlar, yollar, günlük, ağ anahtarı (`Net`).
- `src/Panelix.App`: arayüz. `MainForm` sayfalara bölünmüş: `MainForm.Ekran/Temalar/Video/Sensorler/Ayarlar.cs`.
- `src/Panelix.Display`: ekran protokolü. `DisplayService` bölümleri: `Baglanti`, `Kare`, `Katman`, `Video`, `Depolama`.
- `src/Panelix.Sensors`: LibreHardwareMonitor, sistem kaynakları, müzik, RivaTuner paylaşımı. `SensorDemand` o an gereken sensörleri belirler.
- `src/Panelix.Theming`: tema modeli, çizici, .turtheme içe aktarma (`Nrbf`, BinaryFormatter kullanılmaz).
- `assets/`: `diller.tsv` (10 dil, her satır 10 alan), `lisanslar.txt`, simgeler, gömülü videolar.
- `tests/`: `tests/calistir.sh <Panelix.exe>`; katman maskesi, boş fark paketi, .turtheme okuyucu (bozuk dosya testi), tema şeması, ayar varsayılanları, boş yer eşiği.

## Depoda olup dağıtıma girmeyenler
`tests/`, `GELISTIRICI.md`, `build.sh` ve (varsa) `tools/`, `fonts/` yalnızca geliştirme içindir; kullanıcıya yalnızca `Panelix.exe` verilir.
03.12.2026'da kaynak, 29.11 tarihli exe'den geri kazanıldı; eski depodaki `tools/` (ROM alma, temizlik) ve Linux test yazı tipleri (`fonts/`) bu kurtarmada yoktu.

## Uyumluluk için eski adda kalanlar
- Tek kopya kilitleri: `Global\EkranPaneli_TekKopya`, `..._v11` (eski sürümler bu adlara bakıyor).
- `.turtheme` dosya ilişkisi ProgId'si: `EkranPaneli.Tema`.
- Açık kopyaya dosya iletme: `%TEMP%\EkranPaneli_ac_*.txt`.
- Veri klasörü ortam değişkeni: `PANELIX_VERI` (eski `EKRANPANELI_VERI` de okunur).
- Windows ile başlat görevi artık `Panelix`; eski `EkranPaneli` görevi ilk yönetici açılışında taşınır.

## Ayrıntılı günlük
Veri klasörüne `ayrinti.txt` koyunca (ya da `PANELIX_AYRINTI` tanımlıyken) yutulan beklenen hatalar da yeriyle günlüğe yazılır.
Günlük `%LOCALAPPDATA%\Panelix\Panelix.log` (2 MB × 3 dosya).
