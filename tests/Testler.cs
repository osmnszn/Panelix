// Panelix kucuk test seti (R39). Calistirma: tests/calistir.sh <Panelix.exe>
// Exe'deki siniflara yansima (reflection) ile erisir; gomulu DLL'ler exe'nin kendi cozumleyicisiyle yuklenir.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization.Formatters.Binary;

[Serializable] class OrnekOge { public string Name = "a"; public int X = 5; public byte[] Img = new byte[3000]; public List<OrnekOge> Kids = new List<OrnekOge>(); public string[] S = { null, null, "x" }; }

static class Testler
{
	static Assembly A;
	static int Hata, Gecti;

	static void Esit(bool kosul, string ad)
	{
		if (kosul) { Gecti++; } else { Hata++; Console.WriteLine("HATA: " + ad); }
	}

	static Type Tip(string ad) { return A.GetType(ad, true); }

	static int Main(string[] args)
	{
		A = Assembly.LoadFrom(args[0]);
		var resolve = Tip("Panelix.App.EmbeddedAssemblies").GetMethod("Resolve", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (resolve != null)
			AppDomain.CurrentDomain.AssemblyResolve += (s, e) => (Assembly)resolve.Invoke(null, resolve.GetParameters().Length == 2 ? new object[] { s, e } : new object[] { e });
		Maske(); MaskeBosluk(); BosFark(); Nrbf(); TemaSemasi(); AyarGocu(); Uzunluk();
		Console.WriteLine("gecti " + Gecti + ", hata " + Hata);
		return Hata == 0 ? 0 : 1;
	}

	// Maske: her gorunur dizi [indeks24][adet16]; sonda her zaman 5 baytlik sifir dolgu (firmware kurali)
	static void Maske()
	{
		var enc = Tip("Panelix.Display.OverlayCodec").GetMethod("EncodeMask");
		var r = new Random(5);
		for (int tur = 0; tur < 30; tur++)
		{
			int n = 384000; var cur = new int[n];
			int mod = tur % 3;
			for (int i = 0; i < n; i++)
				cur[i] = mod == 0 ? (r.Next(3) == 0 ? unchecked((int)0xFF000000) : 0) : mod == 1 ? (i < 200000 ? unchecked((int)0xFF000000) : 0) : (i > n - 10 ? unchecked((int)0xFF000000) : 0);
			var a = new object[] { cur, 0 };
			var buf = (byte[])enc.Invoke(null, a); int len = (int)a[1];
			var gorunur = new bool[n]; int p = 0;
			while (p + 5 <= len - 5)
			{
				int idx = (buf[p] << 16) | (buf[p + 1] << 8) | buf[p + 2]; int cnt = (buf[p + 3] << 8) | buf[p + 4];
				for (int k = 0; k < cnt; k++) gorunur[idx + k] = true; p += 5;
			}
			// Her gorunur piksel maskede; maskeye bosluk birlestirmesiyle giren fazladan piksellerin alfasi 15 ya da altinda
			bool ayni = true;
			for (int i = 0; i < n; i++)
			{
				bool vis = ((cur[i] >> 24) & 0xFF) > 15;
				if (vis && !gorunur[i]) { ayni = false; break; }
				if (!vis && gorunur[i] && ((cur[i] >> 24) & 0xFF) > 15) { ayni = false; break; }
			}
			Esit(ayni, "maske tum gorunur pikselleri kapsiyor (tur " + tur + ")");
			Esit(buf.Skip(len - 5).Take(5).All(b => b == 0), "maske sonu 5 bayt sifir (tur " + tur + ")");
		}
	}

	// Bosluk birlestirme: 8 px'lik bosluk tek dizi, 9 px'lik iki dizi; 0'da eski davranis (birebir)
	static void MaskeBosluk()
	{
		var t = Tip("Panelix.Display.OverlayCodec"); var enc = t.GetMethod("EncodeMask"); var gap = t.GetField("MaskGap");
		Func<int[], int> diziSayisi = px => { var a = new object[] { px, 0 }; enc.Invoke(null, a); return ((int)a[1] - 5) / 5; };
		var p1 = new int[100]; p1[10] = p1[19] = unchecked((int)0xFF000000);
		var p2 = new int[100]; p2[10] = p2[20] = unchecked((int)0xFF000000);
		int ilk = (int)gap.GetValue(null); gap.SetValue(null, 8);
		Esit(diziSayisi(p1) == 1, "8 px bosluk birlesir");
		Esit(diziSayisi(p2) == 2, "9 px bosluk ayri kalir");
		gap.SetValue(null, 0);
		Esit(diziSayisi(p1) == 2, "bosluk 0: eski davranis");
		gap.SetValue(null, ilk);
		var uzun = new int[200000]; for (int i = 0; i < uzun.Length; i++) uzun[i] = unchecked((int)0xFF000000);
		Esit(diziSayisi(uzun) == 4, "65000 px'te bolunur");
	}

	// Degisiklik yoksa fark paketi "80 00 00 00 00 00"
	static void BosFark()
	{
		var m = Tip("Panelix.Display.OverlayCodec").GetMethods().First(x => x.Name == "Messages" && x.GetParameters().Length == 4);
		var f = new int[384000];
		var list = (System.Collections.IList)m.Invoke(null, new object[] { f, f.Clone(), (uint)1, false });
		var body = (byte[])list[1];
		Esit(body[0] == 0x80 && body[1] == 0 && body[5] == 0 && body[6] == 0xEF && body[7] == 0x69, "bos fark paketi");
	}

	// .turtheme okuyucusu: bozuk dosyada cokmez, yalnizca hata verir
	static void Nrbf()
	{
		var rd = Tip("Panelix.Theming.Nrbf").GetMethod("Read");
		var ms = new MemoryStream(); var o = new OrnekOge(); o.Kids.Add(new OrnekOge());
		new BinaryFormatter().Serialize(ms, o); var b = ms.ToArray();
		Esit(rd.Invoke(null, new object[] { new MemoryStream(b) }) != null, "gecerli dosya okunur");
		var r = new Random(1); int beklenmeyen = 0;
		for (int i = 0; i < 1500; i++)
		{
			var c = (byte[])b.Clone(); for (int k = 0; k < 1 + r.Next(6); k++) c[r.Next(c.Length)] = (byte)r.Next(256);
			try { rd.Invoke(null, new object[] { new MemoryStream(c) }); }
			catch (TargetInvocationException e)
			{
				var x = e.InnerException;
				if (!(x is InvalidDataException || x is EndOfStreamException || x is KeyNotFoundException || x is InvalidCastException || x is ArgumentException)) beklenmeyen++;
			}
		}
		Esit(beklenmeyen == 0, "bozuk dosyalarda beklenmeyen hata yok");
	}

	// Tema semasi: eski tema okununca goc uygulanir, surum guncellenir
	static void TemaSemasi()
	{
		var t = Tip("Panelix.Theming.Theme");
		var th = t.GetMethods().First(x => x.Name == "FromJson" && x.GetParameters().Length == 1).Invoke(null, new object[] { "{\"Name\":\"Müzik (deneme)\",\"Source\":\"abcde\",\"Widgets\":[]}" });
		Esit((string)t.GetField("Name").GetValue(th) == "Müzik", "1->2 goc: ad");
		Esit((string)t.GetField("Source").GetValue(th) == "ithal", "0->1 goc: kaynak");
		Esit((int)t.GetField("SchemaVersion").GetValue(th) == (int)t.GetField("CurrentSchema").GetValue(null), "sema surumu guncel");
	}

	// Ayar dosyasinda yeni alanlar yoksa varsayilanlar (R12: paylasim kapali)
	static void AyarGocu()
	{
		var c = Activator.CreateInstance(Tip("Panelix.AppConfig"));
		Esit((bool)c.GetType().GetField("ShareSensors").GetValue(c) == false, "paylasim varsayilan kapali");
		Esit((bool)c.GetType().GetField("NetworkEnabled").GetValue(c) == true, "ag varsayilan acik");
		Esit((int)c.GetType().GetField("Brightness").GetValue(c) == 60, "parlaklik varsayilani 60");
	}

	// Bos yer esigi (R17)
	static void Uzunluk()
	{
		var m = Tip("Panelix.Display.DisplayService").GetMethod("MinFreeFor");
		Esit((long)m.Invoke(null, new object[] { 9888L }) == 988L, "ic bellek %10");
		Esit((long)m.Invoke(null, new object[] { 1000L }) == 300L, "en az 300 KB");
		Esit((long)m.Invoke(null, new object[] { 62000000L }) == 1048576L, "en fazla 1 GB");
	}
}
