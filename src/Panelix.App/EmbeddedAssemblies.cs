using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace Panelix.App
{
	internal static class EmbeddedAssemblies
	{
		private const string Prefix = "Panelix.Lib.";

		private static readonly object Lock = new object();

		private static readonly Dictionary<string, Assembly> Loaded = new Dictionary<string, Assembly>(StringComparer.OrdinalIgnoreCase);

		private static string _cacheDir;

		public static Assembly Resolve(object sender, ResolveEventArgs e)
		{
			string name;
			try
			{
				name = new AssemblyName(e.Name).Name;
			}
			catch
			{
				return null;
			}
			if (name.EndsWith(".resources", StringComparison.OrdinalIgnoreCase))
			{
				return null;
			}
			lock (Lock)
			{
				if (Loaded.TryGetValue(name, out var value))
				{
					return value;
				}
				Assembly assembly = typeof(EmbeddedAssemblies).Assembly;
				string name2 = "Panelix.Lib." + name + ".dll";
				using (Stream stream = assembly.GetManifestResourceStream(name2))
				{
					if (stream == null)
					{
						return null;
					}
					byte[] array = new byte[stream.Length];
					int num;
					for (int i = 0; i < array.Length; i += num)
					{
						num = stream.Read(array, i, array.Length - i);
						if (num <= 0)
						{
							break;
						}
					}
					try
					{
						string text = CacheDir(assembly);
						string text2 = Path.Combine(text, name + ".dll");
						if (!File.Exists(text2) || new FileInfo(text2).Length != array.Length)
						{
							Directory.CreateDirectory(text);
							string text3 = text2 + "." + Guid.NewGuid().ToString("N") + ".tmp";
							File.WriteAllBytes(text3, array);
							try
							{
								if (File.Exists(text2))
								{
									File.Delete(text2);
								}
								File.Move(text3, text2);
							}
							catch
							{
								try
								{
									File.Delete(text3);
								}
								catch
								{
								}
							}
						}
						value = Assembly.LoadFrom(text2);
					}
					catch
					{
						value = Assembly.Load(array);
					}
				}
				Loaded[name] = value;
				return value;
			}
		}

		private static string CacheDir(Assembly self)
		{
			if (_cacheDir != null)
			{
				return _cacheDir;
			}
			string path;
			try
			{
				path = File.GetLastWriteTimeUtc(self.Location).Ticks.ToString("x") + "_" + new FileInfo(self.Location).Length.ToString("x");
			}
			catch
			{
				path = "v";
			}
			string text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Panelix", "lib");
			try
			{
				// Eski surumlerin cikardigi kopyalar (%LOCALAPPDATA%\EkranPaneli\lib): yalnizca programin kendi dosyalari
				string old = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EkranPaneli", "lib");
				if (Directory.Exists(old))
				{
					Directory.Delete(old, recursive: true);
					string parent = Path.GetDirectoryName(old);
					if (Directory.GetFileSystemEntries(parent).Length == 0)
					{
						Directory.Delete(parent);
					}
				}
			}
			catch
			{
			}
			_cacheDir = Path.Combine(text, path);
			try
			{
				string[] directories = Directory.GetDirectories(text);
				foreach (string text2 in directories)
				{
					if (!string.Equals(text2, _cacheDir, StringComparison.OrdinalIgnoreCase))
					{
						try
						{
							Directory.Delete(text2, recursive: true);
						}
						catch
						{
						}
					}
				}
			}
			catch
			{
			}
			return _cacheDir;
		}
	}
}
