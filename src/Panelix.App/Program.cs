using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;

namespace Panelix.App
{
	internal static class Program
	{
		// Tek kopya kilitleri eski adlarini koruyor (R19/R41): eski surumler ayni adlara bakiyor, degisirse ikisi birden acilabilir.
		// "_v11" kilidi, bundan da eski surumu ("Cikis deyin" uyarisi) ayirt etmek icin.
		private const string MutexName = "Global\\EkranPaneli_TekKopya";

		private const string MutexName11 = "Global\\EkranPaneli_TekKopya_v11";

		static Program()
		{
			AppDomain.CurrentDomain.AssemblyResolve += EmbeddedAssemblies.Resolve;
		}

		[DllImport("user32.dll")]
		private static extern bool SetProcessDPIAware();

		private static PageHotkeys _pageHotkeys;

		[STAThread]
		private static int Main(string[] args)
		{
			return Run(args);
		}

		[MethodImpl(MethodImplOptions.NoInlining)]
		private static int Run(string[] args)
		{
			try
			{
				AppPaths.MigrateLayout();
			}
			catch (Exception ex)
			{
				Log.Write("Klasor duzeni yenilenemedi: " + ex.Message);
			}
			bool flag = args.Contains("--tepsi");
			bool flag2 = args.Contains("--demo");
			string[] files = args.Where((string a) => !a.StartsWith("--") && File.Exists(a)).Select(Path.GetFullPath).ToArray();
			if (args.Contains("--yeniden"))
			{
				for (int i = 0; i < 80; i++)
				{
					if (!InstanceRunning("Global\\EkranPaneli_TekKopya"))
					{
						break;
					}
					Thread.Sleep(250);
				}
			}
			if (InstanceRunning("Global\\EkranPaneli_TekKopya"))
			{
				if (!InstanceRunning("Global\\EkranPaneli_TekKopya_v11"))
				{
					Dialogs.Info(null, "Panelix 1.0.0", Lang.T("Panelix'in çok eski bir sürümü şu anda açık.\n\nSistem tepsisindeki simgesine sağ tıklayıp \"Çıkış\" deyin, sonra bu sürümü tekrar açın."));
					return 0;
				}
				PendingFiles.Send((files.Length > 0) ? files : new string[1] { "::goster::" });
				return 0;
			}
			Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
			{
				Log.Write("Arayuz hatasi: " + e.Exception);
			};
			AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
			{
				Log.Write("Beklenmeyen hata: " + e.ExceptionObject);
				Log.Flush();
			};
			if (!IsAdmin() && !args.Contains("--yetkisiz") && !flag2)
			{
				try
				{
					ProcessStartInfo processStartInfo = new ProcessStartInfo(Application.ExecutablePath, string.Join(" ", args.Select((string a) => "\"" + a + "\"")));
					processStartInfo.UseShellExecute = true;
					processStartInfo.Verb = "runas";
					ProcessStartInfo startInfo = processStartInfo;
					Process.Start(startInfo);
					return 0;
				}
				catch (Exception ex2)
				{
					Log.Write("Yonetici yetkisi alinamadi, sinirli modda devam: " + ex2.Message);
				}
			}
			bool createdNew;
			using (new Mutex(initiallyOwned: true, "Global\\EkranPaneli_TekKopya_v11", out createdNew))
			{
				bool createdNew2;
				using (new Mutex(initiallyOwned: true, "Global\\EkranPaneli_TekKopya", out createdNew2))
				{
					// Onbellek ve gunluk yerel klasore (R01); tek kopya calisirken yapilir ki dosyalar acik olmasin
					AppPaths.MigrateLocal();
					if (!createdNew2)
					{
						PendingFiles.Send((files.Length > 0) ? files : new string[1] { "::goster::" });
						return 0;
					}
					try
					{
						SetProcessDPIAware();
					}
					catch
					{
					}
					Application.EnableVisualStyles();
					Application.SetCompatibleTextRenderingDefault(defaultValue: false);
					// Kaynak kullanimi (R46, R50): arayuz ve sensorler oyunlarin onune gecmesin; ekran is parcacigi ayrica yukseltilir
					try
					{
						Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal;
					}
					catch
					{
					}
					try
					{
						System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.Batch;
					}
					catch
					{
					}
					Log.Write("---- Panelix 1.0.0 (derleme " + BuildInfo.Number + ", " + BuildInfo.Date + ") basladi (yonetici: " + IsAdmin() + ", demo: " + flag2 + ((!flag) ? string.Empty : ", Windows ile baslatildi") + ") ----");
					PendingFiles.Clear();
					if (!flag2)
					{
						// Yonetici degilse yalnizca denetler (gorev duzeltmek yetki ister) ve arayuzde uyari cikar (R36)
						bool admin = IsAdmin();
						Thread thread = new Thread((ThreadStart)delegate
						{
							AppController.RepairAutoStart(admin);
						});
						thread.IsBackground = true;
						thread.Start();
					}
					using (AppController appController = new AppController(flag2))
					{
						appController.Start();
						MainForm form = new MainForm(appController, IsAdmin());
						_pageHotkeys = new PageHotkeys();
						GC.KeepAlive(_pageHotkeys);
						try
						{
							if (flag || (appController.Config.StartMinimized && files.Length == 0))
							{
								form.StartHidden();
							}
							System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
							timer.Interval = 400;
							System.Windows.Forms.Timer timer2 = timer;
							List<string> queued = new List<string>();
							DateTime lastArrival = DateTime.MinValue;
							timer2.Tick += delegate
							{
								string[] array = PendingFiles.Take();
								if (array.Length > 0)
								{
									if (array.Contains("::goster::"))
									{
										form.ShowWindow();
									}
									queued.AddRange(array.Where((string p) => p != "::goster::"));
									lastArrival = DateTime.Now;
								}
								else if (queued.Count > 0 && (DateTime.Now - lastArrival).TotalMilliseconds > 1200.0)
								{
									string[] files2 = queued.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
									queued.Clear();
									form.ShowWindow();
									form.OpenFiles(files2);
								}
							};
							timer2.Start();
							if (files.Length > 0)
							{
								form.Shown += delegate
								{
									form.BeginInvoke((Action)delegate
									{
										form.OpenFiles(files);
									});
								};
							}
							if (files.Length > 0 && flag)
							{
								form.HandleCreated += delegate
								{
									form.BeginInvoke((Action)delegate
									{
										form.OpenFiles(files);
									});
								};
							}
							Application.Run(form);
							timer2.Dispose();
						}
						finally
						{
							if (form != null)
							{
								((IDisposable)form).Dispose();
							}
						}
					}
					Log.Write("---- Panelix kapandi ----");
					Log.Flush();
				}
			}
			return 0;
		}

		private static bool InstanceRunning(string name)
		{
			try
			{
				if (Mutex.TryOpenExisting(name, out var result))
				{
					result.Dispose();
					return true;
				}
				return false;
			}
			catch (UnauthorizedAccessException)
			{
				return true;
			}
			catch
			{
				return false;
			}
		}

		private static bool IsAdmin()
		{
			try
			{
				return new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
			}
			catch
			{
				return false;
			}
		}
	}
}
