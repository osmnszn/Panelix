using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace Panelix.App
{
	public sealed class SdFormatDialog : PanelDialog
	{
		private readonly KSelect _disks;

		private readonly ToggleCheck _confirm;

		private readonly KButton _go;

		private readonly KButton _refresh;

		private readonly Label _result;

		public SdFormatDialog()
			: base(Lang.T("SD kartı biçimlendir"), Lang.T("Ekranın kartı görebilmesi için kart tek bölüm, FAT32 olmalı."), 600)
		{
			int bodyWidth = base.BodyWidth;
			string[] array = new string[4]
			{
				T("SD kartı ekrandan çıkarın ve bilgisayarın kart okuyucusuna takın."),
				T("Aşağıdan kartı seçin. Yalnızca çıkarılabilir diskler listelenir, Windows diski asla listelenmez."),
				T("Biçimlendirince kartta tek bir FAT32 bölümü oluşur. 32 GB'tan büyük kartlarda 32 GB kullanılır."),
				T("Kartı ekrana geri takın ve ekranın USB kablosunu çıkarıp takın.")
			};
			int num = 0;
			for (int i = 0; i < array.Length; i++)
			{
				Ui.Put(Body, new StepNumber
				{
					Number = i + 1
				}, 0, num, 26, 26);
				int num2 = PanelDialog.TextHeight(array[i], UiStyle.F(14f), bodyWidth - 40);
				Label label = Ui.Put(Body, Ui.Lbl(array[i], UiStyle.F(14f), null, (!Lang.Rtl) ? ContentAlignment.TopLeft : ContentAlignment.TopRight), 40, num + 3, bodyWidth - 40, num2);
				label.AutoEllipsis = false;
				num += Math.Max(30, num2 + 10);
			}
			num += 8;
			_disks = Ui.Put(Body, new KSelect(), 0, num, bodyWidth - 130, 38);
			_refresh = Ui.Put(Body, new KButton(T("Yenile")), bodyWidth - 118, num, 118, 38);
			_refresh.Click += delegate
			{
				Fill();
			};
			num += 52;
			_confirm = Ui.Put(Body, new ToggleCheck
			{
				Text = T("Seçili karttaki her şeyin silineceğini anladım."),
				Font = UiStyle.F(14f)
			}, 0, num, bodyWidth, 30);
			num += 40;
			_result = Ui.Put(Body, Ui.Lbl(string.Empty, UiStyle.F(14f), "sub", (!Lang.Rtl) ? ContentAlignment.TopLeft : ContentAlignment.TopRight), 0, num, bodyWidth, 46);
			_result.AutoEllipsis = false;
			num += 46;
			_go = AddButton(T("Biçimlendir"), "destructive", Go);
			AddButton(T("Kapat"), "secondary", delegate
			{
				Close();
			});
			_go.Enabled = false;
			_confirm.CheckedChanged += delegate
			{
				_go.Enabled = _confirm.Checked && _disks.SelectedItem is SdFormatter.Disk;
			};
			_disks.SelectedIndexChanged += delegate
			{
				_go.Enabled = _confirm.Checked && _disks.SelectedItem is SdFormatter.Disk;
			};
			Finish(num);
			base.Shown += delegate
			{
				Fill();
			};
		}

		private static string T(string s)
		{
			return Lang.T(s);
		}

		private void Fill()
		{
			_disks.Items.Clear();
			try
			{
				foreach (SdFormatter.Disk item in SdFormatter.ListRemovable())
				{
					_disks.Items.Add(item);
				}
			}
			catch (Exception ex)
			{
				_result.Text = T("Diskler okunamadı:") + " " + ex.Message;
			}
			if (_disks.Items.Count == 0)
			{
				_disks.Items.Add(T("Takılı SD kart ya da USB disk bulunamadı"));
				_disks.SelectedIndex = 0;
				_disks.Enabled = false;
			}
			else
			{
				_disks.Enabled = true;
				_disks.SelectedIndex = 0;
			}
			_confirm.Checked = false;
		}

		private void Go()
		{
			SdFormatter.Disk disk = _disks.SelectedItem as SdFormatter.Disk;
			if (disk == null || Dialogs.Ask(this, T("Son onay"), string.Concat(disk, "\n\n", T("Bu disk tamamen silinip FAT32 olarak biçimlendirilecek. Devam edilsin mi?")), new string[2]
			{
				T("Biçimlendir"),
				T("Vazgeç")
			}, null, out var _, 1) != 0)
			{
				return;
			}
			KButton go = _go;
			bool flag = false;
			_disks.Enabled = flag;
			_confirm.Enabled = flag;
			_refresh.Enabled = flag;
			go.Enabled = flag;
			_result.ForeColor = UiStyle.Sub;
			_result.Text = T("Biçimlendiriliyor, lütfen bekleyin…");
			base.Closable = false;
			Thread thread = new Thread((ThreadStart)delegate
			{
				bool ok;
				string output;
				try
				{
					ok = SdFormatter.Format(disk, "EKRAN", out output);
				}
				catch (Exception ex)
				{
					ok = false;
					output = ex.Message;
				}
				try
				{
					BeginInvoke((Action)delegate
					{
						_result.ForeColor = ((!ok) ? UiStyle.Bad : UiStyle.Ok);
						base.Closable = true;
						_result.Text = ((!ok) ? (T("Biçimlendirilemedi. Ayrıntılar günlük dosyasında.") + "\n" + Last(output, 200)) : ("✓ " + T("Tamam. Kartı güvenle çıkarıp ekrana takın, sonra ekranın USB kablosunu çıkarıp takın.")));
						KButton refresh = _refresh;
						bool flag2 = true;
						_disks.Enabled = flag2;
						_confirm.Enabled = flag2;
						refresh.Enabled = flag2;
						_confirm.Checked = false;
					});
				}
				catch
				{
				}
			});
			thread.IsBackground = true;
			Thread thread2 = thread;
			thread2.Start();
		}

		private static string Last(string s, int n)
		{
			s = s ?? string.Empty;
			return (s.Length > n) ? ("…" + s.Substring(s.Length - n)) : s;
		}
	}
}
