using System;
using System.Drawing;
using System.Windows.Forms;

namespace Panelix.App
{
	public sealed class KField : Control, IThemed
	{
		private readonly TextBox _tb = new TextBox
		{
			BorderStyle = BorderStyle.None
		};

		public string Prefix;

		public string Placeholder;

		private bool _focus;

		public override string Text
		{
			get
			{
				return _tb.Text;
			}
			set
			{
				_tb.Text = value ?? string.Empty;
			}
		}

		public new bool Focused => _tb.Focused;

		public event Action Committed;

		public new event EventHandler TextChanged;

		public KField()
		{
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, value: true);
			base.Controls.Add(_tb);
			_tb.Font = UiStyle.F(14f);
			_tb.TextChanged += delegate(object s, EventArgs e)
			{
				Invalidate();
				this.TextChanged?.Invoke(this, e);
			};
			_tb.GotFocus += delegate
			{
				_focus = true;
				Invalidate();
			};
			_tb.LostFocus += delegate
			{
				_focus = false;
				Invalidate();
				this.Committed?.Invoke();
			};
			_tb.KeyDown += delegate(object s, KeyEventArgs e)
			{
				if (e.KeyCode == Keys.Enter)
				{
					e.SuppressKeyPress = true;
					this.Committed?.Invoke();
				}
			};
			Cursor = Cursors.IBeam;
			base.Height = 34;
		}

		protected override void OnMouseDown(MouseEventArgs e)
		{
			_tb.Focus();
			base.OnMouseDown(e);
		}

		protected override void OnLayout(LayoutEventArgs e)
		{
			int num = ((!string.IsNullOrEmpty(Prefix)) ? (10 + Ui.Measure(Prefix, UiStyle.F(12f, 2)).Width + 4) : 10);
			_tb.SetBounds(num, (base.Height - _tb.PreferredHeight) / 2 + 1, Math.Max(10, base.Width - num - 10), _tb.PreferredHeight);
			base.OnLayout(e);
		}

		public void Restyle()
		{
			_tb.BackColor = UiStyle.Raised;
			_tb.ForeColor = UiStyle.Fore;
			Invalidate();
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			graphics.Clear((base.Parent == null) ? UiStyle.Back : UiStyle.InheritBack(this));
			Ui.Smooth(graphics);
			_tb.BackColor = UiStyle.Raised;
			_tb.ForeColor = UiStyle.Fore;
			RectangleF r = new RectangleF(0.5f, 0.5f, base.Width - 1, base.Height - 1);
			Ui.Fill(graphics, UiStyle.Raised, r, UiStyle.Radius);
			if (_focus)
			{
				Ui.Stroke(graphics, UiStyle.AccentLine, r, UiStyle.Radius, 1.5f);
			}
			if (!string.IsNullOrEmpty(Prefix))
			{
				Ui.Text(graphics, Prefix, UiStyle.F(12f, 2), UiStyle.Sub, new Rectangle(10, 0, 30, base.Height));
			}
			if (_tb.Text.Length == 0 && !_focus && !string.IsNullOrEmpty(Placeholder))
			{
				Ui.Text(graphics, Placeholder, UiStyle.F(13f), UiStyle.Sub, new Rectangle(_tb.Left, 0, base.Width - _tb.Left - 8, base.Height));
			}
		}
	}
}
