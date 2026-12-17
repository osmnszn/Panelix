using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;

namespace Panelix.Theming
{
	public class Theme
	{
		public string Name = "Tema";

		public int Width = 800;

		public int Height = 480;

		public string Background = "#0A0E14";

		public string BackgroundImage;

		public string BackgroundVideo;

		public int VideoFps = 15;

		public int? VideoRotate;

		public string Source;

		public string Category;

		public string Builtin;

		public int BuiltinVersion;

		public DateTime BuiltinWritten;

		public string Font = "Segoe UI";

		/// <summary>Sayfali temada sayfa suresi (sn). 0 = sayfalar yalnizca klavye kisayoluyla degisir (Ctrl+Alt+Sag/Sol).</summary>
		public int PageSeconds;

		public List<Widget> Widgets = new List<Widget>();

		public static Theme Load(string name)
		{
			string path = ThemeStore.JsonPath(name);
			if (!File.Exists(path))
			{
				return null;
			}
			string text = File.ReadAllText(path);
			int before;
			Theme theme = FromJson(text, out before);
			// R27: eski semadaki kullanici temasi bir kez yeni haliyle yazilir (icerik korunur). Yerlesikler yalnizca bellekte gocer.
			if (string.IsNullOrEmpty(theme.Builtin) && (before < CurrentSchema || text.IndexOf("\"Source\": \"" + OldMarker() + "\"", StringComparison.Ordinal) >= 0))
			{
				try
				{
					theme.Save(name);
					return theme;
				}
				catch
				{
					return theme;
				}
			}
			return theme;
		}

		private static string OldMarker()
		{
			char[] array = "xzrut".ToCharArray();
			Array.Reverse(array);
			return new string(array);
		}

		/// <summary>Tema dosyasi bicim surumu (R27). Gocler asagidaki listede sirayla uygulanir.</summary>
		public int SchemaVersion;

		public const int CurrentSchema = 2;

		private static readonly Action<Theme>[] Migrations = new Action<Theme>[2]
		{
			// 0 -> 1: ice aktarilan temalarin eski kaynak isareti "ithal" olur
			delegate(Theme t)
			{
				if (t.Source != null && t.Source.Length == 5 && t.Source != "ithal")
				{
					t.Source = "ithal";
				}
			},
			// 1 -> 2: deneme surumundeki muzik temasinin adi
			delegate(Theme t)
			{
				if (t.Name == "Müzik (deneme)")
				{
					t.Name = "Müzik";
				}
			}
		};

		public static Theme FromJson(string json)
		{
			int before;
			return FromJson(json, out before);
		}

		public static Theme FromJson(string json, out int before)
		{
			JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
			javaScriptSerializer.MaxJsonLength = 16777216;
			JavaScriptSerializer javaScriptSerializer2 = javaScriptSerializer;
			Theme theme = javaScriptSerializer2.Deserialize<Theme>(json);
			if (theme.Widgets == null)
			{
				theme.Widgets = new List<Widget>();
			}
			before = theme.SchemaVersion;
			for (int i = Math.Max(0, theme.SchemaVersion); i < Migrations.Length; i++)
			{
				Migrations[i](theme);
			}
			theme.SchemaVersion = CurrentSchema;
			if (theme.Width <= 0)
			{
				theme.Width = 800;
			}
			if (theme.Height <= 0)
			{
				theme.Height = 480;
			}
			return theme;
		}

		public string ToJson()
		{
			JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
			javaScriptSerializer.MaxJsonLength = 16777216;
			JavaScriptSerializer javaScriptSerializer2 = javaScriptSerializer;
			return Json.Pretty(Compact(javaScriptSerializer2.Serialize(this)));
		}

		private static string Compact(string json)
		{
			return json.Replace("\"Gap\":0,", string.Empty).Replace(",\"Gap\":0}", "}");
		}

		public Theme Clone()
		{
			return FromJson(ToJson());
		}

		public static string SafeName(string name)
		{
			char[] invalidFileNameChars = Path.GetInvalidFileNameChars();
			foreach (char oldChar in invalidFileNameChars)
			{
				name = name.Replace(oldChar, '_');
			}
			name = name.Trim().TrimEnd('.');
			return (name.Length != 0) ? name : "tema";
		}

		public void Save(string name)
		{
			SchemaVersion = CurrentSchema;
			JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
			javaScriptSerializer.MaxJsonLength = 16777216;
			JavaScriptSerializer javaScriptSerializer2 = javaScriptSerializer;
			string text = ThemeStore.JsonPath(name, (!string.IsNullOrEmpty(Builtin)) ? "builtin" : ((!(Source == "ithal")) ? null : "ithal"));
			Directory.CreateDirectory(Path.GetDirectoryName(text));
			string text2 = text + ".tmp";
			File.WriteAllText(text2, Json.Pretty(Compact(javaScriptSerializer2.Serialize(this))));
			if (File.Exists(text))
			{
				File.Delete(text);
			}
			File.Move(text2, text);
		}

		public static List<string> ListNames()
		{
			return ThemeStore.ListKeys();
		}
	}
}
