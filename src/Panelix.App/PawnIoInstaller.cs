using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using LibreHardwareMonitor.PawnIo;
using Microsoft.Win32;

namespace Panelix.App
{
	public static class PawnIoInstaller
	{
		[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		private struct WINTRUST_FILE_INFO
		{
			public int cbStruct;

			public string pcwszFilePath;

			public IntPtr hFile;

			public IntPtr pgKnownSubject;
		}

		private struct WINTRUST_DATA
		{
			public int cbStruct;

			public IntPtr pPolicyCallbackData;

			public IntPtr pSIPClientData;

			public int dwUIChoice;

			public int fdwRevocationChecks;

			public int dwUnionChoice;

			public IntPtr pFile;

			public int dwStateAction;

			public IntPtr hWVTStateData;

			public IntPtr pwszURLReference;

			public int dwProvFlags;

			public int dwUIContext;

			public IntPtr pSignatureSettings;
		}

		private const string WingetId = "namazso.PawnIO";

		private const string DownloadUrl = "https://github.com/namazso/PawnIO.Setup/releases/latest/download/PawnIO_setup.exe";

		private static readonly Guid WINTRUST_ACTION_GENERIC_VERIFY_V2 = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");

		public static bool IsInstalled()
		{
			try
			{
				if (PawnIo.IsInstalled)
				{
					return true;
				}
			}
			catch
			{
			}
			try
			{
				using (RegistryKey registryKey = Registry.LocalMachine.OpenSubKey("SYSTEM\\CurrentControlSet\\Services\\PawnIO"))
				{
					if (registryKey != null)
					{
						return true;
					}
				}
			}
			catch
			{
			}
			return false;
		}

		public static bool Install(Action<string> progress, out string error)
		{
			error = null;
			if (progress == null)
			{
				progress = delegate
				{
				};
			}
			try
			{
				progress("winget ile kuruluyor...");
				string output;
				int num = RunWinget(out output);
				Log.Write("PawnIO winget sonucu: " + num + " " + Short(output));
				if (IsInstalled())
				{
					progress("Kuruldu.");
					return true;
				}
				progress("Kurulum dosyası indiriliyor...");
				string text = Path.Combine(Path.GetTempPath(), "PawnIO_setup_" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".exe");
				try
				{
					ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
					using (WebClient webClient = Net.Client(120000))
					{
						webClient.Headers.Add("User-Agent", "Panelix");
						webClient.DownloadFile("https://github.com/namazso/PawnIO.Setup/releases/latest/download/PawnIO_setup.exe", text);
					}
					progress("Dijital imza doğrulanıyor...");
					if (!SignatureValid(text))
					{
						error = "İndirilen kurulum dosyasının dijital imzası doğrulanamadı; güvenlik için çalıştırılmadı.";
						return false;
					}
					progress("PawnIO kuruluyor...");
					ProcessStartInfo processStartInfo = new ProcessStartInfo(text, "-install -silent");
					processStartInfo.UseShellExecute = false;
					processStartInfo.CreateNoWindow = true;
					ProcessStartInfo startInfo = processStartInfo;
					using (Process process = Process.Start(startInfo))
					{
						if (!process.WaitForExit(180000))
						{
							try
							{
								process.Kill();
							}
							catch
							{
							}
							error = "Kurulum zaman aşımına uğradı.";
							return false;
						}
						Log.Write("PawnIO kurulum dosyası çıkış kodu: " + process.ExitCode);
					}
				}
				finally
				{
					try
					{
						if (File.Exists(text))
						{
							File.Delete(text);
						}
					}
					catch
					{
					}
				}
				if (IsInstalled())
				{
					progress("Kuruldu.");
					return true;
				}
				error = "Kurulum tamamlandı ama sürücü bulunamadı. Bilgisayarı yeniden başlatmanız gerekebilir.";
				return false;
			}
			catch (Exception ex)
			{
				error = ex.Message;
				Log.Write("PawnIO kurulamadı: " + ex);
				return false;
			}
		}

		private static int RunWinget(out string output)
		{
			output = string.Empty;
			string text = FindWinget();
			if (text == null)
			{
				output = "winget bulunamadı";
				return -1;
			}
			try
			{
				ProcessStartInfo processStartInfo = new ProcessStartInfo(text, "install --id namazso.PawnIO -e --silent --accept-package-agreements --accept-source-agreements --disable-interactivity");
				processStartInfo.UseShellExecute = false;
				processStartInfo.CreateNoWindow = true;
				processStartInfo.RedirectStandardOutput = true;
				processStartInfo.RedirectStandardError = true;
				ProcessStartInfo startInfo = processStartInfo;
				using (Process process = Process.Start(startInfo))
				{
					Task<string> task = process.StandardOutput.ReadToEndAsync();
					Task<string> task2 = process.StandardError.ReadToEndAsync();
					if (!process.WaitForExit(300000))
					{
						try
						{
							process.Kill();
						}
						catch
						{
						}
						output = "zaman aşımı";
						return -2;
					}
					output = task.Result + task2.Result;
					return process.ExitCode;
				}
			}
			catch (Exception ex)
			{
				output = ex.Message;
				return -3;
			}
		}

		private static string FindWinget()
		{
			string[] array = new string[2]
			{
				Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft\\WindowsApps\\winget.exe"),
				"winget.exe"
			};
			string[] array2 = array;
			foreach (string text in array2)
			{
				try
				{
					if (Path.IsPathRooted(text))
					{
						if (File.Exists(text))
						{
							return text;
						}
						continue;
					}
					string[] array3 = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(';');
					foreach (string text2 in array3)
					{
						if (text2.Length != 0)
						{
							string text3 = Path.Combine(text2.Trim(), text);
							if (File.Exists(text3))
							{
								return text3;
							}
						}
					}
				}
				catch
				{
				}
			}
			return null;
		}

		private static string Short(string s)
		{
			if (string.IsNullOrEmpty(s))
			{
				return string.Empty;
			}
			s = s.Replace("\r", " ").Replace("\n", " ").Trim();
			return (s.Length <= 300) ? s : s.Substring(s.Length - 300);
		}

		[DllImport("wintrust.dll", CharSet = CharSet.Unicode)]
		private static extern int WinVerifyTrust(IntPtr hwnd, [MarshalAs(UnmanagedType.LPStruct)] Guid action, ref WINTRUST_DATA data);

		public static bool SignatureValid(string path)
		{
			WINTRUST_FILE_INFO wINTRUST_FILE_INFO = default(WINTRUST_FILE_INFO);
			wINTRUST_FILE_INFO.cbStruct = Marshal.SizeOf(typeof(WINTRUST_FILE_INFO));
			wINTRUST_FILE_INFO.pcwszFilePath = path;
			WINTRUST_FILE_INFO structure = wINTRUST_FILE_INFO;
			IntPtr intPtr = Marshal.AllocHGlobal(structure.cbStruct);
			try
			{
				Marshal.StructureToPtr(structure, intPtr, fDeleteOld: false);
				WINTRUST_DATA wINTRUST_DATA = default(WINTRUST_DATA);
				wINTRUST_DATA.cbStruct = Marshal.SizeOf(typeof(WINTRUST_DATA));
				wINTRUST_DATA.dwUIChoice = 2;
				wINTRUST_DATA.fdwRevocationChecks = 0;
				wINTRUST_DATA.dwUnionChoice = 1;
				wINTRUST_DATA.pFile = intPtr;
				wINTRUST_DATA.dwStateAction = 0;
				wINTRUST_DATA.dwProvFlags = 0;
				WINTRUST_DATA data = wINTRUST_DATA;
				int num = WinVerifyTrust(IntPtr.Zero, WINTRUST_ACTION_GENERIC_VERIFY_V2, ref data);
				if (num != 0)
				{
					Log.Write("PawnIO kurulum dosyası imza sonucu: 0x" + num.ToString("X8"));
					return false;
				}
				// R08: imza gecerli olmasi yetmez, imzalayan PawnIO'nun yazari olmali (03.12.2026'da indirilen dosyada:
				// "C=HU, L=Debrecen, O=namazso, CN=namazso.eu"). Baska biri imzalamissa calistirilmaz.
				string subject = System.Security.Cryptography.X509Certificates.X509Certificate.CreateFromSignedFile(path).Subject ?? string.Empty;
				bool ok = subject.IndexOf("O=namazso", StringComparison.OrdinalIgnoreCase) >= 0;
				Log.Write("PawnIO kurulum dosyası imzalayan: " + subject + (ok ? string.Empty : " (beklenen yayinci degil, calistirilmadi)"));
				return ok;
			}
			catch (Exception ex)
			{
				Log.Write("İmza doğrulanamadı: " + ex.Message);
				return false;
			}
			finally
			{
				Marshal.FreeHGlobal(intPtr);
			}
		}
	}
}
