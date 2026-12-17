using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Panelix.Sensors
{
	public static class CoverArt
	{
		private static string _key;

		private static volatile string _path;

		private static bool _hq;

		private static readonly object Lock = new object();

		public const int GoodSize = 300;

		private static string _prevPath;

		private static DateTime _keyAt;

		private static volatile bool _searching;

		private static string _wanted;

		private static string _shown;

		private static DateTime _wantedAt;

		public static volatile bool Enabled = true;

		private static readonly Regex BracketJunk = new Regex("\\s*[\\(\\[\\{][^\\)\\]\\}]*\\b(official|video|audio|lyrics?|visuali[sz]er|m/?v|hd|4k|hq|remaster(ed)?|clip|klip|teaser|live|canl[ıi])\\b[^\\)\\]\\}]*[\\)\\]\\}]", RegexOptions.IgnoreCase);

		private static readonly Regex TailJunk = new Regex("\\s*[-|–—:]?\\s*\\b(official\\b.*|lyric video.*|lyrics?\\b.*|visuali[sz]er\\b.*|music video.*|resmi video.*|klip\\b.*)$", RegexOptions.IgnoreCase);

		private static readonly Regex Feat = new Regex("\\s*[\\(\\[]?\\s*\\b(feat\\.?|ft\\.?|featuring)\\s.*$", RegexOptions.IgnoreCase);

		private static readonly Regex Quoted = new Regex("^(.*?)\\s*['\"“‘](.+?)['\"”’]");

		public static string CurrentPath
		{
			get
			{
				lock (Lock)
				{
					string text = ((!_searching || _hq || !((DateTime.UtcNow - _keyAt).TotalSeconds < 3.0) || _prevPath == null) ? _path : _prevPath);
					if (text != _wanted)
					{
						_wanted = text;
						_wantedAt = DateTime.UtcNow;
					}
					if (_shown == null || (DateTime.UtcNow - _wantedAt).TotalSeconds >= 2.0)
					{
						_shown = text;
					}
					return _shown;
				}
			}
		}

		private static void NewKey(string key)
		{
			if (_path != null)
			{
				_prevPath = _path;
			}
			_key = key;
			_path = null;
			_hq = false;
			_searching = false;
			_keyAt = DateTime.UtcNow;
		}

		private static string KeyOf(string artist, string title)
		{
			return ((artist ?? string.Empty).Trim() + " | " + (title ?? string.Empty).Trim()).Trim();
		}

		public static void Request(string artist, string title)
		{
			string text = KeyOf(artist, title);
			if (!Enabled)
			{
				lock (Lock)
				{
					if (text != _key || _path == null || !Path.GetFileName(_path).StartsWith("w-"))
					{
						_key = null;
						_path = null;
						_hq = false;
						_searching = false;
					}
					return;
				}
			}
			lock (Lock)
			{
				if (text == _key)
				{
					return;
				}
				NewKey(text);
			}
			if (!string.IsNullOrEmpty(title) && !(title == "-"))
			{
				StartLookup(text, artist, title);
			}
		}

		public static void SetLocal(string artist, string title, byte[] image)
		{
			if (image == null || image.Length < 64 || string.IsNullOrEmpty(title))
			{
				return;
			}
			string text = KeyOf(artist, title);
			try
			{
				int val = 0;
				int val2 = 0;
				try
				{
					using (MemoryStream stream = new MemoryStream(image))
					{
						using (Image image2 = Image.FromStream(stream))
						{
							val = image2.Width;
							val2 = image2.Height;
						}
					}
				}
				catch
				{
					return;
				}
				bool flag = Math.Min(val, val2) >= 300;
				string text2 = Path.Combine(AppPaths.Cache, "covers");
				Directory.CreateDirectory(text2);
				string text3 = Hash(text);
				string text4 = Path.Combine(text2, "w-" + text3 + "-" + HashBytes(image) + ".img");
				if (!File.Exists(text4))
				{
					File.WriteAllBytes(text4, image);
				}
				bool flag2 = false;
				lock (Lock)
				{
					if (text != _key)
					{
						NewKey(text);
						flag2 = true;
					}
					if (flag)
					{
						_path = text4;
						_hq = true;
					}
					else if (!_hq)
					{
						_path = text4;
					}
				}
				string[] files = Directory.GetFiles(text2, "w-" + text3 + "*.img");
				foreach (string text5 in files)
				{
					if (!string.Equals(text5, text4, StringComparison.OrdinalIgnoreCase))
					{
						try
						{
							File.Delete(text5);
						}
						catch (Exception __e1)
						{
							Log.Debug("CoverArt:179", __e1);
						}
					}
				}
				if (flag2 && !flag && Enabled)
				{
					StartLookup(text, artist, title);
				}
			}
			catch (Exception ex)
			{
				Log.Write("Medya kapagi kaydedilemedi: " + ex.Message);
			}
		}

		internal static bool LooksLikeMusic(string artist, string title)
		{
			string text = CleanTitle((title ?? string.Empty).Split('|')[0]);
			if (text.Length < 2 || text.Length > 70)
			{
				return false;
			}
			int num = text.Split(new char[1] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length;
			if (num > 10)
			{
				return false;
			}
			int num2 = 0;
			string text2 = text;
			foreach (char c in text2)
			{
				if (c == '.' || c == '?' || c == '!' || c == ',')
				{
					num2++;
				}
			}
			return num2 <= 2;
		}

		private static void StartLookup(string key, string artist, string title)
		{
			if (!LooksLikeMusic(artist, title))
			{
				return;
			}
			string dir = Path.Combine(AppPaths.Cache, "covers");
			string file = Path.Combine(dir, Hash(key) + "-600.jpg");
			string none = Path.Combine(dir, Hash(key) + ".yok2");
			if (File.Exists(file))
			{
				lock (Lock)
				{
					if (_key == key)
					{
						_path = file;
						_hq = true;
					}
					return;
				}
			}
			if (File.Exists(none) && (DateTime.UtcNow - File.GetLastWriteTimeUtc(none)).TotalDays < 7.0)
			{
				return;
			}
			lock (Lock)
			{
				if (_key == key)
				{
					_searching = true;
				}
			}
			ThreadPool.QueueUserWorkItem(delegate
			{
				try
				{
					Directory.CreateDirectory(dir);
					if (!Net.Allowed)
					{
						return;
					}
					foreach (Tuple<string, string> item in Queries(artist, title))
					{
						string text = Search(item.Item1, item.Item2);
						if (text != null)
						{
							byte[] bytes;
							using (WebClient webClient = Net.Client())
							{
								bytes = webClient.DownloadData(text);
							}
							File.WriteAllBytes(file, bytes);
							lock (Lock)
							{
								if (_key == key)
								{
									_path = file;
									_hq = true;
								}
								return;
							}
						}
					}
					File.WriteAllText(none, key);
					Log.Write("Albüm kapagi bulunamadi: " + key);
				}
				catch (Exception ex)
				{
					Log.Write("Albüm kapagi indirilemedi: " + ex.Message);
				}
				finally
				{
					lock (Lock)
					{
						if (_key == key)
						{
							_searching = false;
						}
					}
				}
			});
		}

		private static string Search(string artist, string title)
		{
			string text = Uri.EscapeDataString(((artist ?? string.Empty) + " " + title).Trim());
			WebClient webClient = Net.Client();
			webClient.Encoding = Encoding.UTF8;
			string input;
			using (WebClient webClient2 = webClient)
			{
				input = webClient2.DownloadString("https://itunes.apple.com/search?media=music&entity=song&limit=8&term=" + text);
			}
			string text2 = Norm(title);
			foreach (Match item in Regex.Matches(input, "\\{[^{}]*\"trackName\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"[^{}]*\\}"))
			{
				string value = item.Value;
				string text3 = Norm(Regex.Unescape(item.Groups[1].Value));
				if (text2.Length >= 2 && text3.Length >= 2 && (text3.Contains(text2) || text2.Contains(text3)))
				{
					Match match2 = Regex.Match(value, "\"artworkUrl100\"\\s*:\\s*\"([^\"]+)\"");
					if (match2.Success)
					{
						return match2.Groups[1].Value.Replace("\\/", "/").Replace("100x100bb", "600x600bb");
					}
				}
			}
			return null;
		}

		private static string Norm(string s)
		{
			StringBuilder stringBuilder = new StringBuilder();
			string text = (s ?? string.Empty).ToLowerInvariant();
			foreach (char c in text)
			{
				if (char.IsLetterOrDigit(c))
				{
					stringBuilder.Append(c);
				}
			}
			return stringBuilder.ToString();
		}

		internal static List<Tuple<string, string>> Queries(string artist, string title)
		{
			List<Tuple<string, string>> list = new List<Tuple<string, string>>();
			Action<string, string> action = delegate(string a, string t)
			{
				a = CleanArtist(a);
				t = CleanTitle(t);
				if (t.Length >= 2)
				{
					foreach (Tuple<string, string> item in list)
					{
						if (item.Item1 == a && item.Item2 == t)
						{
							return;
						}
					}
					if (list.Count < 3)
					{
						list.Add(Tuple.Create(a, t));
					}
				}
			};
			string text = (title ?? string.Empty).Split('|')[0].Trim();
			Match match = Quoted.Match(text);
			if (match.Success && match.Groups[2].Value.Trim().Length >= 2)
			{
				string text2 = match.Groups[1].Value.Trim();
				action((text2.Length <= 0) ? artist : text2, match.Groups[2].Value);
			}
			int num = IndexOfDash(text);
			if (num > 0)
			{
				action(text.Substring(0, num), text.Substring(num + 3));
			}
			action(artist, text);
			if (!string.IsNullOrEmpty(artist))
			{
				action(string.Empty, text);
			}
			return list;
		}

		private static int IndexOfDash(string s)
		{
			string[] array = new string[3] { " - ", " – ", " — " };
			foreach (string value in array)
			{
				int num = s.IndexOf(value, StringComparison.Ordinal);
				if (num > 0)
				{
					return num;
				}
			}
			return -1;
		}

		private static string CleanTitle(string t)
		{
			t = t ?? string.Empty;
			for (int i = 0; i < 3; i++)
			{
				t = BracketJunk.Replace(t, string.Empty);
			}
			t = Feat.Replace(t, string.Empty);
			t = TailJunk.Replace(t, string.Empty);
			t = t.Replace("\"", string.Empty).Replace("“", string.Empty).Replace("”", string.Empty)
				.Replace("‘", string.Empty)
				.Replace("’", string.Empty);
			return Regex.Replace(t, "\\s+", " ").Trim(' ', '-', '–', '—', '|', ':', '\'');
		}

		private static string CleanArtist(string a)
		{
			a = a ?? string.Empty;
			a = Regex.Replace(a, "\\s*-\\s*Topic$|VEVO$|\\bOfficial\\b", string.Empty, RegexOptions.IgnoreCase);
			a = Feat.Replace(a, string.Empty);
			return Regex.Replace(a, "\\s+", " ").Trim(' ', '-', '|', '\'', '"');
		}

		private static string HashBytes(byte[] b)
		{
			using (MD5 mD = MD5.Create())
			{
				byte[] array = mD.ComputeHash(b);
				return BitConverter.ToString(array, 0, 4).Replace("-", string.Empty).ToLowerInvariant();
			}
		}

		private static string Hash(string s)
		{
			using (MD5 mD = MD5.Create())
			{
				byte[] array = mD.ComputeHash(Encoding.UTF8.GetBytes(s.ToLowerInvariant()));
				StringBuilder stringBuilder = new StringBuilder();
				byte[] array2 = array;
				foreach (byte b in array2)
				{
					stringBuilder.Append(b.ToString("x2"));
				}
				return stringBuilder.ToString();
			}
		}
	}
}
