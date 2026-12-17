using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Panelix.App
{
	public class PanelDialog : Form
	{
		public const int Pad = 28;

		private readonly int _w;

		private readonly Label _title;

		private readonly Label _sub;

		private readonly KButton _close;

		public readonly Panel Body;

		private readonly List<KButton> _buttons = new List<KButton>();

		private int _bodyTop;

		public Action CancelAction;

		private bool _closable = true;

		private KButton AcceptButtonTarget;

		public int BodyWidth => _w - 56;

		public bool Closable
		{
			get
			{
				return _closable;
			}
			set
			{
				_closable = value;
				_close.Visible = value;
			}
		}

		protected override CreateParams CreateParams
		{
			get
			{
				CreateParams createParams = base.CreateParams;
				createParams.ClassStyle |= 131072;
				return createParams;
			}
		}

		public PanelDialog(string title, string subtitle, int width = 560)
		{
			_w = width;
			Text = title;
			base.FormBorderStyle = FormBorderStyle.None;
			base.ShowInTaskbar = false;
			base.KeyPreview = true;
			base.StartPosition = FormStartPosition.CenterParent;
			base.Icon = MainForm.AppIcon;
			Font = UiStyle.F(15f);
			DoubleBuffered = true;
			RightToLeft = (Lang.Rtl ? RightToLeft.Yes : RightToLeft.No);
			BackColor = UiStyle.Surface;
			ForeColor = UiStyle.Fore;
			base.ClientSize = new Size(width, 200);
			_title = Ui.Put(this, Ui.Lbl(title, UiStyle.D(24f, 2)), 28, 22, width - 56 - 44, 38);
			_close = Ui.Put(this, new KButton("✕", "icon"), width - 28 - 32 + 12, 18, 34, 34);
			_close.Font = UiStyle.F(14f);
			_close.TabStop = false;
			_close.Click += delegate
			{
				Cancel();
			};
			int num = 62;
			if (!string.IsNullOrEmpty(subtitle))
			{
				int num2 = TextHeight(subtitle, UiStyle.F(14f), width - 56);
				_sub = Ui.Put(this, Ui.Lbl(subtitle, UiStyle.F(14f), "sub", (!Lang.Rtl) ? ContentAlignment.TopLeft : ContentAlignment.TopRight), 28, num, width - 56, num2);
				_sub.AutoEllipsis = false;
				num += num2;
			}
			_bodyTop = num + 18;
			Body = Ui.Put(this, new Panel
			{
				BackColor = UiStyle.Surface
			}, 28, _bodyTop, width - 56, 10);
			Control[] array = new Control[2] { this, _title };
			foreach (Control control in array)
			{
				control.MouseDown += DragStart;
			}
			if (_sub != null)
			{
				_sub.MouseDown += DragStart;
			}
		}

		public static int TextHeight(string text, Font f, int width)
		{
			return TextRenderer.MeasureText(text ?? string.Empty, f, new Size(width, int.MaxValue), TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak).Height + 4;
		}

		public KButton AddButton(string text, string style, Action onClick)
		{
			KButton kButton = new KButton(text, style);
			kButton.Click += delegate
			{
				if (onClick != null)
				{
					onClick();
				}
			};
			_buttons.Add(kButton);
			base.Controls.Add(kButton);
			if (_buttons.Count == 1 && style != "danger")
			{
				AcceptButtonTarget = kButton;
			}
			return kButton;
		}

		public void Finish(int bodyHeight)
		{
			Body.Height = bodyHeight;
			int num = _bodyTop + bodyHeight + ((bodyHeight <= 0) ? 4 : 24);
			int num2 = _w - 28;
			foreach (KButton button in _buttons)
			{
				int num3 = Math.Max(110, button.PreferredWidth);
				num2 -= num3;
				Ui.Put(this, button, num2, num, num3, 40);
				num2 -= 10;
			}
			base.ClientSize = new Size(_w, num + ((_buttons.Count > 0) ? 40 : 0) + 28 - 4);
			Restyle();
		}

		public void Restyle()
		{
			UiStyle.Apply(this);
			BackColor = UiStyle.Surface;
			Flatten(this);
			Invalidate(invalidateChildren: true);
		}

		private static void Flatten(Control parent)
		{
			foreach (Control control in parent.Controls)
			{
				if (control is CheckBox)
				{
					control.BackColor = UiStyle.Surface;
				}
				if (control is IThemed)
				{
					((IThemed)control).Restyle();
					continue;
				}
				if ((control is Panel && !(control is Card)) || (control is Label && control.Tag as string!= "warn") || control is CheckBox)
				{
					control.BackColor = UiStyle.Surface;
				}
				if (control.HasChildren)
				{
					Flatten(control);
				}
			}
		}

		private void Cancel()
		{
			if (_closable)
			{
				if (CancelAction != null)
				{
					CancelAction();
					return;
				}
				base.DialogResult = DialogResult.Cancel;
				Close();
			}
		}

		protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
		{
			switch (keyData)
			{
			case Keys.Escape:
				Cancel();
				return true;
			case Keys.Enter:
				if (AcceptButtonTarget != null && AcceptButtonTarget.Enabled && (!(base.ActiveControl is TextBoxBase) || !((TextBoxBase)base.ActiveControl).Multiline))
				{
					AcceptButtonTarget.PerformClick();
					return true;
				}
				break;
			}
			return base.ProcessCmdKey(ref msg, keyData);
		}

		protected override void OnHandleCreated(EventArgs e)
		{
			base.OnHandleCreated(e);
			Round(base.Handle);
		}

		protected override void OnShown(EventArgs e)
		{
			base.OnShown(e);
			Form owner = base.Owner;
			if (owner != null && owner.Visible && owner.WindowState != FormWindowState.Minimized)
			{
				Rectangle bounds = owner.Bounds;
				base.Location = new Point(bounds.Left + (bounds.Width - base.Width) / 2, bounds.Top + Math.Max(0, (bounds.Height - base.Height) / 2));
			}
			Activate();
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			base.OnPaint(e);
			using (Pen pen = new Pen(UiStyle.Border))
			{
				e.Graphics.DrawRectangle(pen, 0, 0, base.ClientSize.Width - 1, base.ClientSize.Height - 1);
			}
		}

		private void DragStart(object sender, MouseEventArgs e)
		{
			if (e.Button == MouseButtons.Left)
			{
				ReleaseCapture();
				SendMessage(base.Handle, 161, (IntPtr)2, IntPtr.Zero);
			}
		}

		public static void Round(IntPtr hwnd, bool small = false)
		{
			try
			{
				int value = ((!small) ? 2 : 3);
				DwmSetWindowAttribute(hwnd, 33, ref value, 4);
				int value2 = ColorTranslator.ToWin32(UiStyle.Border);
				DwmSetWindowAttribute(hwnd, 34, ref value2, 4);
			}
			catch
			{
			}
		}

		[DllImport("dwmapi.dll")]
		private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

		[DllImport("user32.dll")]
		private static extern bool ReleaseCapture();

		[DllImport("user32.dll")]
		private static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
	}
}
