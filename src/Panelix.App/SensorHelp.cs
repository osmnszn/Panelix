using System;
using System.Collections.Generic;
using Panelix.Sensors;

namespace Panelix.App
{
	/// <summary>
	/// Sensorler sayfasinda satirin ustune gelince gosterilen kisa aciklama (HWiNFO'daki gibi).
	/// Metinler Turkce anahtar; diller.tsv ile 10 dile cevrilir. Once turetilmis anahtar, sonra LHM sensor adi, sonra sensor turu.
	/// </summary>
	public static class SensorHelp
	{
		private static readonly Dictionary<string, string> Keys = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
		{
			{ "cpu.temp", "İşlemcinin genel sıcaklığı." },
			{ "cpu.load", "Tüm çekirdeklerin ortalama yükü." },
			{ "cpu.load.max", "En yüklü çekirdeğin yükü." },
			{ "cpu.clock", "Çekirdeklerin ortalama çalışma frekansı." },
			{ "cpu.clock.max", "En hızlı çekirdeğin o anki frekansı." },
			{ "cpu.power", "İşlemcinin tamamının çektiği güç (paket)." },
			{ "cpu.voltage", "İşlemci çekirdek gerilimi." },
			{ "cpu.threads", "İşlemcinin aynı anda çalıştırabildiği iş parçacığı sayısı." },
			{ "cpu.fan", "İşlemci soğutucusunun fan hızı." },
			{ "gpu.temp", "Ekran kartı çekirdeğinin sıcaklığı." },
			{ "gpu.hotspot", "Ekran kartı yongasının en sıcak noktası." },
			{ "gpu.memtemp", "Ekran kartı belleğinin (VRAM) sıcaklığı." },
			{ "gpu.load", "Ekran kartı çekirdeğinin ne kadar meşgul olduğu." },
			{ "gpu.clock", "Ekran kartı çekirdek frekansı." },
			{ "gpu.memclock", "Ekran kartı belleğinin frekansı." },
			{ "gpu.power", "Ekran kartının o an çektiği güç." },
			{ "gpu.power.limit", "Ekran kartının izin verilen en yüksek güç tüketimi (güç sınırı)." },
			{ "gpu.fan", "Ekran kartı fanlarının dönüş hızı." },
			{ "gpu.vram.used", "Ekran kartı belleğinin kullanılan kısmı." },
			{ "gpu.vram.load", "Ekran kartı belleğinin doluluk yüzdesi." },
			{ "ram.used", "Kullanılan sistem belleği (RAM)." },
			{ "ram.load", "Sistem belleğinin doluluk yüzdesi." },
			{ "ram.free", "Boşta kalan sistem belleği." },
			{ "ram.speed", "Bellek modüllerinin çalışma hızı." },
			{ "ram.commit", "Ayrılmış toplam bellek (RAM + sayfa dosyası)." },
			{ "disk.activity", "Diskin meşgul olduğu zamanın yüzdesi." },
			{ "disk.read", "Diskten okuma hızı." },
			{ "disk.write", "Diske yazma hızı." },
			{ "disk.temp", "Diskin sıcaklığı." },
			{ "net.down", "Ağdan indirme hızı." },
			{ "net.up", "Ağa yükleme hızı." },
			{ "net.ping", "Bir adrese gidiş-dönüş süresi (ping)." },
			{ "fps.avg", "Son 60 saniyedeki ortalama FPS." },
			{ "fps.min", "Son 60 saniyedeki en düşük FPS." },
			{ "fps.frametime", "Bir karenin ortalama çizilme süresi." },
			{ "mb.temp", "Anakart (yonga seti/sistem) sıcaklığı." },
			{ "liquid.temp", "Sıvı soğutucudaki suyun sıcaklığı." },
			{ "uptime.hours", "Bilgisayarın son açılıştan beri çalıştığı süre." },
			{ "fps", "Anlık saniyedeki kare sayısı (FPS)." },
			{ "fps.max", "Oyun açıldığından beri en yüksek FPS." },
			{ "fps.app", "FPS'i ölçülen uygulama." },
			{ "gpu.fan.pct", "Ekran kartı fanlarının çalışma yüzdesi." },
			{ "gpu.voltage", "Ekran kartı çekirdek gerilimi." },
			{ "gpu.vram.free", "Ekran kartı belleğinin boş kısmı." },
			{ "gpu.vram.total", "Ekran kartı belleğinin toplam boyutu." },
			{ "ram.total", "Toplam sistem belleği (RAM)." },
			{ "net.down.total", "Panelix açıldığından beri indirilen toplam veri." },
			{ "net.up.total", "Panelix açıldığından beri yüklenen toplam veri." },
			{ "net.ip", "Bilgisayarın yerel ağdaki IP adresi." },
			{ "net.adapter", "Ölçülen ağ bağdaştırıcısı." },
			{ "net.online", "İnternet bağlantısının olup olmadığı." },
			{ "disk.used.pct", "Diskte dolu olan alanın yüzdesi." },
		};

		// "ad parcasi|tur" (tur bossa her tur)
		private static readonly string[][] Names = new string[][]
		{
			new string[] { "Tctl/Tdie", "", "İşlemcinin fan kontrolü için bildirdiği sıcaklık." },
			new string[] { "CCDs Max", "Temperature", "Çekirdek kümelerinin (CCD) en sıcağının sıcaklığı." },
			new string[] { "CCDs Average", "Temperature", "Çekirdek kümelerinin (CCD) ortalama sıcaklığı." },
			new string[] { "CCD", "Temperature", "Bir çekirdek kümesinin (CCD) sıcaklığı." },
			new string[] { "Core #", "Temperature", "Tek bir çekirdeğin sıcaklığı." },
			new string[] { "Core #", "Clock", "Tek bir çekirdeğin o anki frekansı." },
			new string[] { "Core #", "Load", "Tek bir çekirdeğin (ya da iş parçacığının) yükü." },
			new string[] { "Package", "Power", "İşlemcinin tamamının çektiği güç." },
			new string[] { "Bus Speed", "", "Temel saat frekansı (BCLK)." },
			new string[] { "Core (SVI", "Voltage", "İşlemcinin kendi bildirdiği çekirdek gerilimi." },
			new string[] { "Hot Spot", "", "Yonganın en sıcak noktası." },
			new string[] { "Memory Junction", "", "Ekran kartı belleğinin (VRAM) en sıcak noktası." },
			new string[] { "Total Activity", "", "Diskin meşgul olduğu zamanın yüzdesi." },
			new string[] { "Used Space", "", "Diskte dolu olan alanın yüzdesi." },
			new string[] { "Pump", "", "Sıvı soğutma pompasının dönüş hızı." },
		};

		private static readonly Dictionary<string, string> Types = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
		{
			{ "Temperature", "Sıcaklık ölçümü." },
			{ "Load", "Kullanım yüzdesi." },
			{ "Clock", "Çalışma frekansı." },
			{ "Power", "Anlık güç tüketimi." },
			{ "Voltage", "Gerilim (volt)." },
			{ "Current", "Akım (amper)." },
			{ "Fan", "Fan dönüş hızı (devir/dakika)." },
			{ "Control", "Fan ya da pompaya verilen güç yüzdesi." },
			{ "Data", "Veri miktarı." },
			{ "SmallData", "Veri miktarı." },
			{ "Throughput", "Saniyedeki aktarım hızı." },
			{ "Level", "Seviye." },
			{ "Factor", "Oran ya da çarpan." },
			{ "Frequency", "Frekans (hertz)." },
			{ "Energy", "Toplam harcanan enerji." },
			{ "Flow", "Sıvı akış hızı." },
			{ "TimeSpan", "Süre." },
		};

		private static readonly string[][] Prefixes = new string[][]
		{
			new string[] { "weather.", "Hava durumu bilgisi." },
			new string[] { "music.", "Çalan müziğin bilgisi." },
			new string[] { "time.", "Bilgisayarın saati." },
			new string[] { ".model.short", "Donanımın kısa adı." },
			new string[] { ".brand", "Donanımın üreticisi." },
			new string[] { ".model", "Donanımın adı." },
		};

		/// <summary>Satirin aciklamasi (cevrilmis) ya da null.</summary>
		public static string For(string key, string badge, Reading r)
		{
			List<string> list = new List<string>();
			if (!string.IsNullOrEmpty(key))
			{
				list.Add(key);
			}
			if (!string.IsNullOrEmpty(badge))
			{
				foreach (string text in badge.Split(','))
				{
					if (text.Trim().Length > 0)
					{
						list.Add(text.Trim());
					}
				}
			}
			string value;
			// Once sensorun kendisi (ör. Tctl/Tdie, Hot Spot), sonra Panelix'in turetilmis anahtari, sonra tur
			string name = (r == null) ? string.Empty : (r.Name ?? r.Label ?? string.Empty);
			string stype = (r == null) ? string.Empty : (r.SType ?? string.Empty);
			foreach (string[] array2 in Names)
			{
				if (name.Length > 0 && name.IndexOf(array2[0], StringComparison.OrdinalIgnoreCase) >= 0 && (array2[1].Length == 0 || string.Equals(array2[1], stype, StringComparison.OrdinalIgnoreCase)))
				{
					return Lang.T(array2[2]);
				}
			}
			foreach (string item in list)
			{
				if (Keys.TryGetValue(item, out value))
				{
					return Lang.T(value);
				}
			}
			foreach (string item2 in list)
			{
				foreach (string[] array in Prefixes)
				{
					if ((array[0].StartsWith(".") && item2.EndsWith(array[0], StringComparison.OrdinalIgnoreCase)) || item2.StartsWith(array[0], StringComparison.OrdinalIgnoreCase))
					{
						return Lang.T(array[1]);
					}
				}
			}
			if (r == null)
			{
				return null;
			}
			return Types.TryGetValue(stype, out value) ? Lang.T(value) : null;
		}
	}
}
