using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Panelix.App
{
	public class KSelect : Control, IThemed
	{
		public sealed class ItemList : List<object>
		{
			private readonly KSelect _o;

			public ItemList(KSelect o)
			{
				_o = o;
			}

			public new int Add(object x)
			{
				base.Add(x);
				_o.Invalidate();
				return base.Count - 1;
			}

			public new void AddRange(IEnumerable<object> xs)
			{
				base.AddRange(xs);
				_o.Invalidate();
			}

			public new void Clear()
			{
				base.Clear();
				_o._sel = -1;
				_o.Invalidate();
			}
		}

		public readonly ItemList Items;

		private int _sel = -1;

		private bool _hover;

		private bool _open;

		public int MaxDropDownItems = 14;

		public Func<int, Color[]> Swatch;

		public int SelectedIndex
		{
			get
			{
				return _sel;
			}
			set
			{
				int num = ((value >= -1 && value < Items.Count) ? value : (-1));
				if (num != _sel)
				{
					_sel = num;
					Invalidate();
					this.SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
				}
			}
		}

		public object SelectedItem => (_sel < 0 || _sel >= Items.Count) ? null : Items[_sel];

		public override string Text
		{
			get
			{
				object selectedItem = SelectedItem;
				return (selectedItem != null) ? selectedItem.ToString() : string.Empty;
			}
			set
			{
			}
		}

		public event EventHandler SelectedIndexChanged;

		public event EventHandler SelectionChangeCommitted;

		public KSelect()
		{
			Items = new ItemList(this);
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.UserPaint, value: true);
			base.TabStop = true;
			Cursor = Cursors.Hand;
			Font = UiStyle.F(15f);
			base.Height = 36;
		}

		public static void DrawSwatch(Graphics g, RectangleF r, Color[] c)
		{
			if (c == null || c.Length < 6)
			{
				return;
			}
			using (GraphicsPath graphicsPath = Ui.Round(r, 4f))
			{
				GraphicsState gstate = g.Save();
				g.SetClip(graphicsPath);
				using (SolidBrush brush = new SolidBrush(c[0]))
				{
					g.FillRectangle(brush, r);
				}
				if (r.Width >= 70f)
				{
					DrawMiniApp(g, r, c);
					g.Restore(gstate);
					using (Pen pen = new Pen(Color.FromArgb(70, 128, 128, 128)))
					{
						g.DrawPath(pen, graphicsPath);
						return;
					}
				}
				using (SolidBrush brush2 = new SolidBrush(c[1]))
				{
					g.FillRectangle(brush2, r.X, r.Y, r.Width * 0.3f, r.Height);
				}
				using (SolidBrush brush3 = new SolidBrush(c[2]))
				{
					g.FillRectangle(brush3, r.X + r.Width * 0.38f, r.Y + r.Height * 0.2f, r.Width * 0.5f, r.Height * 0.38f);
				}
				using (SolidBrush brush4 = new SolidBrush(c[5]))
				{
					g.FillRectangle(brush4, r.X + r.Width * 0.38f, r.Y + r.Height * 0.68f, r.Width * 0.5f, r.Height * 0.16f);
				}
				g.Restore(gstate);
				using (Pen pen2 = new Pen(Color.FromArgb(70, 128, 128, 128)))
				{
					g.DrawPath(pen2, graphicsPath);
				}
			}
		}

		private static void DrawMiniApp(Graphics g, RectangleF r, Color[] c)
		{
			Color baseColor = ((c.Length <= 6) ? c[3] : c[6]);
			float width = r.Width;
			float height = r.Height;
			float x = r.X;
			float y = r.Y;
			float num = width * 0.24f;
			using (SolidBrush brush = new SolidBrush(c[1]))
			{
				g.FillRectangle(brush, x, y, num, height);
			}
			using (SolidBrush brush2 = new SolidBrush(c[5]))
			{
				g.FillEllipse(brush2, x + num * 0.18f, y + height * 0.08f, height * 0.1f, height * 0.1f);
			}
			for (int i = 0; i < 4; i++)
			{
				float num2 = y + height * (0.28f + (float)i * 0.15f);
				if (i == 0)
				{
					using (SolidBrush brush3 = new SolidBrush(Color.FromArgb(40, baseColor)))
					{
						g.FillRectangle(brush3, x + num * 0.08f, num2 - height * 0.04f, num * 0.84f, height * 0.12f);
					}
					using (SolidBrush brush4 = new SolidBrush(c[5]))
					{
						g.FillRectangle(brush4, x + num * 0.08f, num2 - height * 0.04f, 2f, height * 0.12f);
					}
				}
				using (SolidBrush brush5 = new SolidBrush(Color.FromArgb((i != 0) ? 140 : 230, baseColor)))
				{
					g.FillRectangle(brush5, x + num * 0.22f, num2, num * ((i % 2 != 0) ? 0.44f : 0.56f), Math.Max(1.5f, height * 0.04f));
				}
			}
			float num3 = x + num + width * 0.06f;
			float num4 = width - num - width * 0.12f;
			using (SolidBrush brush6 = new SolidBrush(c[3]))
			{
				g.FillRectangle(brush6, num3, y + height * 0.1f, num4 * 0.45f, Math.Max(2f, height * 0.06f));
			}
			float y2 = y + height * 0.26f;
			float num5 = height * 0.4f;
			float num6 = (num4 - width * 0.04f) / 2f;
			for (int j = 0; j < 2; j++)
			{
				RectangleF r2 = new RectangleF(num3 + (float)j * (num6 + width * 0.04f), y2, num6, num5);
				using (GraphicsPath path = Ui.Round(r2, 2.5f))
				{
					using (SolidBrush brush7 = new SolidBrush(c[2]))
					{
						g.FillPath(brush7, path);
					}
					using (Pen pen = new Pen(c[4]))
					{
						g.DrawPath(pen, path);
					}
				}
				using (SolidBrush brush8 = new SolidBrush(c[3]))
				{
					g.FillRectangle(brush8, r2.X + num6 * 0.12f, r2.Y + num5 * 0.22f, num6 * 0.6f, Math.Max(1.5f, height * 0.035f));
				}
				using (SolidBrush brush9 = new SolidBrush((j != 0) ? c[3] : c[5]))
				{
					g.FillRectangle(brush9, r2.X + num6 * 0.12f, r2.Y + num5 * 0.55f, num6 * ((j != 0) ? 0.3f : 0.42f), Math.Max(2.5f, height * 0.07f));
				}
			}
			RectangleF r3 = new RectangleF(num3, y + height * 0.76f, num4 * 0.42f, height * 0.13f);
			using (GraphicsPath path2 = Ui.Round(r3, r3.Height / 2f))
			{
				using (SolidBrush brush10 = new SolidBrush(c[5]))
				{
					g.FillPath(brush10, path2);
				}
			}
		}

		public void Restyle()
		{
			Invalidate();
		}

		private void Commit(int i)
		{
			SelectedIndex = i;
			this.SelectionChangeCommitted?.Invoke(this, EventArgs.Empty);
		}

		protected override void OnMouseEnter(EventArgs e)
		{
			_hover = true;
			Invalidate();
			base.OnMouseEnter(e);
		}

		protected override void OnMouseLeave(EventArgs e)
		{
			_hover = false;
			Invalidate();
			base.OnMouseLeave(e);
		}

		protected override void OnEnabledChanged(EventArgs e)
		{
			Invalidate();
			base.OnEnabledChanged(e);
		}

		protected override void OnGotFocus(EventArgs e)
		{
			Invalidate();
			base.OnGotFocus(e);
		}

		protected override void OnLostFocus(EventArgs e)
		{
			Invalidate();
			base.OnLostFocus(e);
		}

		protected override void OnMouseDown(MouseEventArgs e)
		{
			Focus();
			if (e.Button == MouseButtons.Left)
			{
				Open();
			}
			base.OnMouseDown(e);
		}

		protected override bool IsInputKey(Keys k)
		{
			return k == Keys.Up || k == Keys.Down || k == Keys.Enter || k == Keys.Space || base.IsInputKey(k);
		}

		protected override void OnKeyDown(KeyEventArgs e)
		{
			if ((e.KeyCode == Keys.Down && e.Alt) || e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space || e.KeyCode == Keys.F4)
			{
				Open();
				e.Handled = true;
			}
			else if (e.KeyCode == Keys.Down && _sel < Items.Count - 1)
			{
				Commit(_sel + 1);
				e.Handled = true;
			}
			else if (e.KeyCode == Keys.Up && _sel > 0)
			{
				Commit(_sel - 1);
				e.Handled = true;
			}
			base.OnKeyDown(e);
		}

		public void Open()
		{
			if (!base.Enabled || Items.Count == 0 || _open)
			{
				return;
			}
			int num = ((Swatch == null) ? 34 : 70);
			int num2 = Math.Min(Items.Count, (Swatch == null) ? Math.Max(4, MaxDropDownItems) : 7);
			KListBox list = new KListBox
			{
				RowHeight = num,
				Font = Font,
				Selected = _sel,
				Swatch = Swatch
			};
			foreach (object item in Items)
			{
				list.Items.Add((item != null) ? item.ToString() : string.Empty);
			}
			int width = Math.Max(base.Width, Math.Min(520, list.PreferredItemWidth() + 60 + ((Swatch != null) ? 110 : 0)));
			list.Size = new Size(width, num2 * num + 8);
			ToolStripControlHost toolStripControlHost = new ToolStripControlHost(list);
			toolStripControlHost.Margin = Padding.Empty;
			toolStripControlHost.Padding = Padding.Empty;
			toolStripControlHost.AutoSize = false;
			toolStripControlHost.Size = list.Size;
			ToolStripControlHost value = toolStripControlHost;
			ToolStripDropDown dd = new ToolStripDropDown
			{
				Padding = new Padding(1),
				AutoClose = true,
				DropShadowEnabled = true,
				BackColor = UiStyle.Raised
			};
			dd.Renderer = new KMenuRenderer();
			dd.Items.Add(value);
			list.Picked += delegate(int i)
			{
				dd.Close();
				Commit(i);
			};
			list.Cancelled += delegate
			{
				dd.Close();
			};
			_open = true;
			Invalidate();
			dd.Opened += delegate
			{
				PanelDialog.Round(dd.Handle, small: true);
				list.Focus();
				list.ScrollToSelected();
			};
			dd.Closed += delegate
			{
				_open = false;
				Invalidate();
				BeginInvoke((Action)delegate
				{
					dd.Dispose();
				});
			};
			Point position = ((!Lang.Rtl) ? new Point(0, base.Height + 4) : new Point(base.Width, base.Height + 4));
			dd.Show(this, position, (!Lang.Rtl) ? ToolStripDropDownDirection.BelowRight : ToolStripDropDownDirection.BelowLeft);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			graphics.Clear((base.Parent == null) ? UiStyle.Back : UiStyle.InheritBack(this));
			Ui.Smooth(graphics);
			RectangleF r = new RectangleF(0.5f, 0.5f, base.Width - 1, base.Height - 1);
			Color color = UiStyle.Raised;
			if (_hover || _open)
			{
				color = ((!UiStyle.Dark) ? ControlPaint.Dark(color, 0.03f) : ControlPaint.Light(color, 0.12f));
			}
			Ui.Fill(graphics, color, r, UiStyle.Radius);
			if (_open || (Focused && ShowFocusCues))
			{
				Ui.Stroke(graphics, UiStyle.AccentLine, r, UiStyle.Radius, 1.5f);
			}
			Color c = ((!base.Enabled) ? Color.FromArgb(130, UiStyle.Fore) : UiStyle.Fore);
			int num = 12;
			if (Swatch != null && _sel >= 0)
			{
				DrawSwatch(graphics, new RectangleF((!Lang.Rtl) ? 12 : (base.Width - 50), (float)(base.Height - 20) / 2f, 38f, 20f), Swatch(_sel));
				num = 60;
			}
			Ui.Text(graphics, Text, Font, c, (!Lang.Rtl) ? new Rectangle(num, 0, base.Width - num - 32, base.Height) : new Rectangle(36, 0, base.Width - num - 36, base.Height));
			float num2 = ((!Lang.Rtl) ? (base.Width - 18) : 18);
			float num3 = (float)base.Height / 2f + 1f;
			Pen pen = new Pen(UiStyle.Sub, 1.8f);
			pen.StartCap = LineCap.Round;
			pen.EndCap = LineCap.Round;
			pen.LineJoin = LineJoin.Round;
			using (Pen pen2 = pen)
			{
				graphics.DrawLines(pen2, new PointF[3]
				{
					new PointF(num2 - 5f, num3 - 3f),
					new PointF(num2, num3 + 2f),
					new PointF(num2 + 5f, num3 - 3f)
				});
			}
		}
	}
}
