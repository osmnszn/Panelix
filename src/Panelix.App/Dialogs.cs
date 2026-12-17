using System;
using System.Drawing;
using System.Windows.Forms;

namespace Panelix.App
{
	public static class Dialogs
	{
		private static readonly string[] DangerWords = new string[6] { "Sil", "Ekrandan sil", "Biçimlendir", "Sil ve yükle", "Kaldır", "Sıfırla" };

		private static string StyleFor(string text, int i, int accentIndex)
		{
			string[] dangerWords = DangerWords;
			foreach (string text2 in dangerWords)
			{
				if (text == Lang.T(text2) || text == text2)
				{
					return "danger";
				}
			}
			return (i != accentIndex) ? "secondary" : "primary";
		}

		public static int Ask(IWin32Window owner, string title, string text, string[] buttons, string checkText, out bool isChecked, int accentIndex = 0)
		{
			PanelDialog f = new PanelDialog(title, null, 520);
			try
			{
				if (owner == null)
				{
					f.StartPosition = FormStartPosition.CenterScreen;
					f.ShowInTaskbar = true;
				}
				int bodyWidth = f.BodyWidth;
				int num = PanelDialog.TextHeight(text, UiStyle.F(15f), bodyWidth);
				Label label = Ui.Put(f.Body, Ui.Lbl(text, UiStyle.F(15f), null, (!Lang.Rtl) ? ContentAlignment.TopLeft : ContentAlignment.TopRight), 0, 0, bodyWidth, num);
				label.AutoEllipsis = false;
				int num2 = num;
				ToggleCheck toggleCheck = null;
				if (checkText != null)
				{
					num2 += 12;
					toggleCheck = Ui.Put(f.Body, new ToggleCheck
					{
						Text = checkText,
						Font = UiStyle.F(14f)
					}, 0, num2, bodyWidth, 30);
					num2 += 30;
				}
				int result = -1;
				for (int i = 0; i < buttons.Length; i++)
				{
					int idx = i;
					f.AddButton(buttons[i], StyleFor(buttons[i], i, accentIndex), delegate
					{
						result = idx;
						f.Close();
					});
				}
				f.Finish(num2);
				f.ShowDialog(owner);
				isChecked = toggleCheck?.Checked ?? false;
				return result;
			}
			finally
			{
				if (f != null)
				{
					((IDisposable)f).Dispose();
				}
			}
		}

		public static string Input(IWin32Window owner, string title, string prompt, string value)
		{
			PanelDialog f = new PanelDialog(title, prompt, 460);
			try
			{
				int bodyWidth = f.BodyWidth;
				TextBox tb = Ui.Put(f.Body, new TextBox
				{
					Text = (value ?? string.Empty),
					Font = UiStyle.F(15f),
					BorderStyle = BorderStyle.FixedSingle
				}, 0, 0, bodyWidth, 32);
				string res = null;
				f.AddButton(Lang.T("Tamam"), "primary", delegate
				{
					if (tb.Text.Trim().Length > 0)
					{
						res = tb.Text.Trim();
						f.Close();
					}
				});
				f.AddButton(Lang.T("Vazgeç"), "secondary", delegate
				{
					f.Close();
				});
				f.Finish(34);
				f.Shown += delegate
				{
					tb.SelectAll();
					tb.Focus();
				};
				f.ShowDialog(owner);
				return res;
			}
			finally
			{
				if (f != null)
				{
					((IDisposable)f).Dispose();
				}
			}
		}

		public static void Info(IWin32Window owner, string title, string text)
		{
			Ask(owner, title, text, new string[1] { Lang.T("Tamam") }, null, out var _);
		}
	}
}
