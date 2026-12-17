using System;
using System.Threading;
using System.Windows.Forms;

namespace Panelix.App
{
	public sealed class PawnIoDialog : PanelDialog
	{
		private readonly AppController _app;

		private readonly Label _progress;

		private readonly KButton _install;

		private readonly KButton _later;

		private readonly KButton _never;

		private readonly KProgress _bar;

		public bool Installed { get; private set; }

		public bool RestartRequested { get; private set; }

		public PawnIoDialog(AppController app)
			: base(Lang.T("İşlemci sıcaklığı ve fanlar için PawnIO gerekli"), Lang.T("PawnIO, LibreHardwareMonitor'un işlemci sıcaklığını, anakart fanlarını ve pompayı okumak için kullandığı imzalı, açık kaynaklı bir sürücüdür. Kurulu olmadığı için bu değerler ekranda boş görünüyor."))
		{
			_app = app;
			base.StartPosition = FormStartPosition.CenterScreen;
			base.ShowInTaskbar = true;
			int bodyWidth = base.BodyWidth;
			string text = T("Panelix kurulumu sizin yerinize yapabilir (yaklaşık 1 dakika).");
			Ui.Put(Body, Ui.Lbl(text, UiStyle.F(15f)), 0, 0, bodyWidth, 26);
			_bar = Ui.Put(Body, new KProgress
			{
				Value = -1.0,
				Visible = false
			}, 0, 40, bodyWidth, 6);
			_progress = Ui.Put(Body, Ui.Lbl(string.Empty, UiStyle.F(14f), "sub"), 0, 50, bodyWidth, 22);
			_progress.AutoEllipsis = false;
			_install = AddButton(T("Şimdi kur"), "primary", delegate
			{
				if (Installed)
				{
					RestartRequested = true;
					Close();
				}
				else
				{
					StartInstall();
				}
			});
			_later = AddButton(T("Daha sonra"), "secondary", delegate
			{
				Close();
			});
			_never = AddButton(T("Bir daha sorma"), "secondary", delegate
			{
				AppConfig appConfig = _app.Config.Clone();
				appConfig.AskPawnIo = false;
				_app.ApplyConfig(appConfig);
				Close();
			});
			Finish(72);
		}

		private static string T(string s)
		{
			return Lang.T(s);
		}

		private void StartInstall()
		{
			KButton install = _install;
			bool flag = false;
			_never.Enabled = flag;
			_later.Enabled = flag;
			install.Enabled = flag;
			_bar.Visible = true;
			_bar.Value = -1.0;
			base.Closable = false;
			Thread thread = new Thread((ThreadStart)delegate
			{
				string err;
				bool ok = PawnIoInstaller.Install(delegate(string msg)
				{
					BeginInvokeSafe(delegate
					{
						_progress.Text = msg;
					});
				}, out err);
				BeginInvokeSafe(delegate
				{
					Finished(ok, err);
				});
			});
			thread.IsBackground = true;
			thread.Name = "PawnIO kurulum";
			Thread thread2 = thread;
			thread2.Start();
		}

		private void Finished(bool ok, string err)
		{
			_bar.Visible = false;
			base.Closable = true;
			if (ok)
			{
				Installed = true;
				_app.Sensors.ReloadHardware();
				_progress.ForeColor = UiStyle.Ok;
				_progress.Text = T("PawnIO kuruldu. Değerlerin görünmesi için program yeniden başlatılmalı.");
				_install.Text = T("Yeniden başlat");
				_install.Enabled = true;
				_later.Text = T("Sonra");
				_later.Enabled = true;
			}
			else
			{
				_progress.ForeColor = UiStyle.Bad;
				_progress.Text = T("Kurulamadı:") + " " + err;
				_install.Text = T("Tekrar dene");
				_install.Enabled = true;
				KButton later = _later;
				bool enabled = true;
				_never.Enabled = enabled;
				later.Enabled = enabled;
			}
		}

		private void BeginInvokeSafe(Action a)
		{
			try
			{
				if (base.IsHandleCreated && !base.IsDisposed)
				{
					BeginInvoke(a);
				}
			}
			catch
			{
			}
		}
	}
}
