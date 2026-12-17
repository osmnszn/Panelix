using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace Panelix.App
{
	public static class Lang
	{
		public static readonly string[][] Languages;

		private static Dictionary<string, string[]> _table;

		private static string[] _cols;

		private static readonly Regex DriveRx;

		private static readonly Regex NumRx;

		private static readonly Regex ParRx;

		private static readonly Regex FcRx;

		public static string Code { get; private set; }

		public static bool Rtl => Code == "ar";

		public static CultureInfo Culture
		{
			get
			{
				string name = ((Code == "zh") ? "zh-CN" : ((Code == "pt") ? "pt-BR" : ((Code == "hi") ? "hi-IN" : ((Code == "bn") ? "bn-BD" : ((!(Code == "ar")) ? Code : "ar-EG")))));
				try
				{
					return CultureInfo.GetCultureInfo(name);
				}
				catch
				{
					return CultureInfo.InvariantCulture;
				}
			}
		}

		public static event Action Changed;

		static Lang()
		{
			Languages = new string[10][]
			{
				new string[3] { "tr", "Türkçe", "Turkish" },
				new string[3] { "en", "English", "English" },
				new string[3] { "zh", "中文（简体）", "Chinese" },
				new string[3] { "hi", "ह\u093fन\u094dद\u0940", "Hindi" },
				new string[3] { "es", "Español", "Spanish" },
				new string[3] { "ar", "العربية", "Arabic" },
				new string[3] { "fr", "Français", "French" },
				new string[3] { "bn", "ব\u09be\u0982ল\u09be", "Bengali" },
				new string[3] { "pt", "Português", "Portuguese" },
				new string[3] { "de", "Deutsch", "German" }
			};
			DriveRx = new Regex("^([A-Z]:\\\\) (.+)$");
			NumRx = new Regex("^(.+?) (\\d+)$");
			ParRx = new Regex("^(.+?) \\((.*)\\)$");
			FcRx = new Regex("^(.+?) (\\d+): (.+)$");
			Code = "tr";
		}

		public static string Detect()
		{
			try
			{
				string twoLetterISOLanguageName = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
				string[][] languages = Languages;
				foreach (string[] array in languages)
				{
					if (array[0] == twoLetterISOLanguageName)
					{
						return twoLetterISOLanguageName;
					}
				}
			}
			catch
			{
			}
			return "en";
		}

		public static void Set(string code)
		{
			if (string.IsNullOrEmpty(code))
			{
				code = Detect();
			}
			bool flag = false;
			string[][] languages = Languages;
			foreach (string[] array in languages)
			{
				if (array[0] == code)
				{
					flag = true;
				}
			}
			if (!flag)
			{
				code = "en";
			}
			if (!(code == Code) || _table == null)
			{
				Code = code;
				Load();
				Lang.Changed?.Invoke();
			}
		}

		private static void Load()
		{
			if (_table != null)
			{
				return;
			}
			_table = new Dictionary<string, string[]>(StringComparer.Ordinal);
			try
			{
				Assembly assembly = typeof(Lang).Assembly;
				using (Stream stream = assembly.GetManifestResourceStream("Panelix.Lang.diller.tsv"))
				{
					if (stream == null)
					{
						return;
					}
					using (StreamReader streamReader = new StreamReader(stream, Encoding.UTF8))
					{
						string text;
						while ((text = streamReader.ReadLine()) != null)
						{
							if (text.Length == 0 || text.StartsWith("#"))
							{
								continue;
							}
							string[] array = text.Split('\t');
							if (_cols == null)
							{
								_cols = array;
								continue;
							}
							for (int i = 0; i < array.Length; i++)
							{
								array[i] = array[i].Replace("\\n", "\n");
							}
							_table[array[0]] = array;
						}
					}
				}
			}
			catch
			{
			}
		}

		private static int Col(string code)
		{
			if (_cols == null)
			{
				return -1;
			}
			for (int i = 0; i < _cols.Length; i++)
			{
				if (_cols[i] == code)
				{
					return i;
				}
			}
			return -1;
		}

		public static string T(string tr)
		{
			if (tr == null)
			{
				return null;
			}
			if (Code == "tr")
			{
				return tr;
			}
			Load();
			if (_table == null || !_table.TryGetValue(tr, out var value))
			{
				return tr;
			}
			int num = Col(Code);
			if (num > 0 && num < value.Length && value[num].Length > 0)
			{
				return value[num];
			}
			int num2 = Col("en");
			if (num2 > 0 && num2 < value.Length && value[num2].Length > 0)
			{
				return value[num2];
			}
			return tr;
		}

		public static string SensorText(string s)
		{
			if (string.IsNullOrEmpty(s) || Code == "tr")
			{
				return s;
			}
			string text = T(s);
			if (!object.ReferenceEquals(text, s) && text != s)
			{
				return text;
			}
			Match match = DriveRx.Match(s);
			if (match.Success)
			{
				return match.Groups[1].Value + " " + T(match.Groups[2].Value);
			}
			match = NumRx.Match(s);
			if (match.Success)
			{
				return T(match.Groups[1].Value) + " " + match.Groups[2].Value;
			}
			match = FcRx.Match(s);
			if (match.Success)
			{
				return T(match.Groups[1].Value) + " " + match.Groups[2].Value + ": " + T(match.Groups[3].Value);
			}
			match = ParRx.Match(s);
			if (match.Success)
			{
				return T(match.Groups[1].Value) + " (" + match.Groups[2].Value + ")";
			}
			if (s.StartsWith("Tüm sensörler / "))
			{
				return T("Tüm sensörler") + " / " + s.Substring(16);
			}
			return s;
		}

		public static string F(string tr, params object[] args)
		{
			try
			{
				return string.Format(T(tr), args);
			}
			catch
			{
				return string.Format(tr, args);
			}
		}
	}
}
