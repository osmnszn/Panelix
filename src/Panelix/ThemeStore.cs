using System;
using System.Collections.Generic;
using System.IO;

namespace Panelix
{
	public static class ThemeStore
	{
		private static IEnumerable<string> Folders()
		{
			yield return AppPaths.BuiltinThemes;
			yield return AppPaths.MyThemes;
			foreach (string item in ImportedSubfolders())
			{
				yield return item;
			}
			yield return AppPaths.ImportedThemes;
			yield return AppPaths.Themes;
		}

		public static List<string> ImportedSubfolders()
		{
			List<string> list = new List<string>();
			try
			{
				if (Directory.Exists(AppPaths.ImportedThemes))
				{
					string[] directories = Directory.GetDirectories(AppPaths.ImportedThemes);
					foreach (string text in directories)
					{
						string fileName = Path.GetFileName(text);
						if (!fileName.EndsWith(".files", StringComparison.OrdinalIgnoreCase) && !string.Equals(fileName, "fonts", StringComparison.OrdinalIgnoreCase))
						{
							list.Add(text);
						}
					}
					return list;
				}
				return list;
			}
			catch
			{
				return list;
			}
		}

		public static List<string> ImportedFolders()
		{
			List<string> list = new List<string>();
			list.Add(AppPaths.ImportedThemes);
			List<string> list2 = list;
			list2.AddRange(ImportedSubfolders());
			return list2;
		}

		public static string JsonPath(string key, string kind = null)
		{
			foreach (string item in Folders())
			{
				string text = Path.Combine(item, key + ".json");
				if (File.Exists(text))
				{
					return text;
				}
			}
			return Path.Combine(FolderFor(kind), key + ".json");
		}

		public static bool Exists(string key)
		{
			foreach (string item in Folders())
			{
				if (File.Exists(Path.Combine(item, key + ".json")))
				{
					return true;
				}
			}
			return false;
		}

		public static string FolderFor(string kind)
		{
			return (kind == "builtin") ? AppPaths.BuiltinThemes : ((!(kind == "ithal")) ? AppPaths.MyThemes : AppPaths.ImportedThemes);
		}

		public static string DirOf(string key, string kind = null)
		{
			return Path.GetDirectoryName(JsonPath(key, kind));
		}

		public static string AssetDir(string key, string kind = null)
		{
			return Path.Combine(DirOf(key, kind), key + ".files");
		}

		public static string Resolve(string rel)
		{
			if (string.IsNullOrEmpty(rel))
			{
				return rel;
			}
			if (Path.IsPathRooted(rel))
			{
				return rel;
			}
			string text = null;
			foreach (string item in Folders())
			{
				string text2 = Path.Combine(item, rel);
				if (text == null)
				{
					text = text2;
				}
				if (File.Exists(text2) || Directory.Exists(text2))
				{
					return text2;
				}
			}
			int num = rel.Replace('\\', '/').IndexOf(".files/", StringComparison.OrdinalIgnoreCase);
			if (num > 0)
			{
				return Path.Combine(DirOf(rel.Substring(0, num)), rel);
			}
			return text;
		}

		public static string MakeRelative(string full)
		{
			full = Path.GetFullPath(full);
			foreach (string item in Folders())
			{
				string text = Path.GetFullPath(item) + Path.DirectorySeparatorChar;
				if (full.StartsWith(text, StringComparison.OrdinalIgnoreCase))
				{
					return full.Substring(text.Length).Replace('\\', '/');
				}
			}
			return null;
		}

		public static List<string> ListKeys()
		{
			List<string> list = new List<string>();
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (string item in Folders())
			{
				if (!Directory.Exists(item))
				{
					continue;
				}
				string[] files = Directory.GetFiles(item, "*.json");
				foreach (string path in files)
				{
					string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path);
					if (hashSet.Add(fileNameWithoutExtension))
					{
						list.Add(fileNameWithoutExtension);
					}
				}
			}
			list.Sort(StringComparer.CurrentCultureIgnoreCase);
			return list;
		}
	}
}
