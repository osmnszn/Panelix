using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Panelix.Display;

namespace Panelix.App
{
	public sealed class SpaceDialog : PanelDialog
	{
		private readonly SpaceRequest _req;

		private readonly CardGrid _grid;

		private readonly Label _summary;

		private readonly KButton _ok;

		public List<string> Result { get; private set; }

		public SpaceDialog(SpaceRequest req, Func<string, Image> thumb)
			: base(Lang.T("Ekranda yer az"), SubText(req), 760)
		{
			_req = req;
			base.ShowInTaskbar = true;
			base.TopMost = true;
			base.StartPosition = FormStartPosition.CenterScreen;
			int bodyWidth = base.BodyWidth;
			long num = Math.Max((req.NewBytes + 1023) / 1024, req.NewEstKb);
			_grid = Ui.Put(Body, new CardGrid
			{
				CardW = 160,
				ImageH = 90,
				Contain = false,
				ToggleSelect = true,
				EmptyText = T("Ekranda silinebilecek video yok.")
			}, 0, 0, bodyWidth, 360);
			foreach (DeviceVideoFile file in req.Files)
			{
				bool flag = file.Source != null && File.Exists(file.Source);
				string text = ((file.Uploaded <= 0) ? null : new DateTime(file.Uploaded, DateTimeKind.Utc).ToLocalTime().ToString("d MMM HH:mm"));
				_grid.Items.Add(new CardGrid.Item
				{
					Key = file.Remote,
					Title = file.Title,
					Sub = SizeText(Freed(file)) + ((!file.Favorite) ? string.Empty : (", " + T("favori"))) + ((text == null) ? string.Empty : (", " + text)),
					Star = ((file.Source == null) ? null : new bool?(file.Favorite)),
					Image = ((!flag) ? null : thumb(file.Source)),
					Dim = !flag
				});
			}
			long num2 = num + req.MinFreeKb - req.FreeKb;
			long num3 = 0L;
			foreach (DeviceVideoFile item in from x in req.Files
				orderby x.Favorite, x.Uploaded
				select x)
			{
				if (num3 >= num2)
				{
					break;
				}
				_grid.Selected.Add(item.Remote);
				num3 += Freed(item);
			}
			_grid.SelectionChanged += UpdateSummary;
			_grid.Reflow();
			_summary = Ui.Put(Body, Ui.Lbl(string.Empty, UiStyle.F(15f, 2)), 0, 372, bodyWidth, 28);
			Ui.Put(Body, Ui.Lbl(T("Önerilen seçim: favori olmayan en eski videolar. Tıklayarak değiştirebilirsiniz."), UiStyle.F(13f), "sub"), 0, 400, bodyWidth, 22);
			_ok = AddButton(T("Sil ve yükle"), "danger", delegate
			{
				Result = _grid.Selected.ToList();
				base.DialogResult = DialogResult.OK;
				Close();
			});
			AddButton(T("Vazgeç"), "secondary", delegate
			{
				Result = null;
				base.DialogResult = DialogResult.Cancel;
				Close();
			});
			CancelAction = delegate
			{
				Result = null;
				base.DialogResult = DialogResult.Cancel;
				Close();
			};
			UpdateSummary();
			Finish(422);
		}

		private static string T(string s)
		{
			return Lang.T(s);
		}

		private static string F(string s, params object[] a)
		{
			return Lang.F(s, a);
		}

		private static string SubText(SpaceRequest req)
		{
			long kb = Math.Max((req.NewBytes + 1023) / 1024, req.NewEstKb);
			return F("\"{0}\" (~{1} MB) yüklenince {2} içinde {3} MB'tan az boş yer kalacak. Yer açmak için silinecek videoları seçin; seçtikleriniz dışında hiçbir şey silinmez.", req.NewName, Mb(kb), (!req.OnSd) ? T("iç bellek") : T("SD kart"), Mb(req.MinFreeKb));
		}

		private static long Freed(DeviceVideoFile f)
		{
			return Math.Max(f.EstKb, f.Bytes / 1024);
		}

		private static double Mb(long kb)
		{
			return Math.Round((double)kb / 1024.0, 1);
		}

		private static string SizeText(long kb)
		{
			return (kb < 1024) ? (kb + " KB") : (((double)kb / 1024.0).ToString("0.0") + " MB");
		}

		private void UpdateSummary()
		{
			long num = _req.Files.Where((DeviceVideoFile f) => _grid.Selected.Contains(f.Remote)).Sum((Func<DeviceVideoFile, long>)Freed);
			long num2 = Math.Max((_req.NewBytes + 1023) / 1024, _req.NewEstKb);
			long num3 = _req.FreeKb + num - num2;
			bool flag = num3 >= _req.MinFreeKb;
			bool flag2 = num3 >= 16;
			_summary.Text = ((_grid.Selected.Count != 0) ? F("{0} video silinince yüklemeden sonra {1} MB boş yer kalacak.", _grid.Selected.Count, Mb(Math.Max(0L, num3))) : F("Hiçbir şey silinmezse yüklemeden sonra {0} MB boş yer kalır.", Mb(Math.Max(0L, num3))));
			_summary.ForeColor = (flag ? UiStyle.Ok : ((!flag2) ? UiStyle.Bad : UiStyle.WarnFore));
			_ok.Text = ((_grid.Selected.Count != 0) ? T("Sil ve yükle") : T("Silmeden yükle"));
			_ok.Style = ((_grid.Selected.Count != 0) ? "destructive" : "primary");
			_ok.Enabled = flag2;
			_ok.Invalidate();
		}
	}
}
