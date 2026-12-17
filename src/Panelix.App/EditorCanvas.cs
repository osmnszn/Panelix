using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;
using Panelix.Theming;

namespace Panelix.App
{
	public sealed class EditorCanvas : Control
	{
		private readonly ThemeEditorForm _f;

		private readonly Renderer _r = new Renderer();

		private readonly Bitmap _measureBmp = new Bitmap(1, 1);

		private readonly Graphics _mg;

		public float Zoom = 1f;

		public Widget Selected;

		private Widget _hover;

		private int _dragHandle = -2;

		private Point _dragStart;

		private Rectangle _orig;

		private bool _dragMoved;

		private bool _guideX;

		private bool _guideY;

		private static readonly Cursor[] HandleCursors = new Cursor[8]
		{
			Cursors.SizeNWSE,
			Cursors.SizeNS,
			Cursors.SizeNESW,
			Cursors.SizeWE,
			Cursors.SizeNWSE,
			Cursors.SizeNS,
			Cursors.SizeNESW,
			Cursors.SizeWE
		};

		private Theme T => _f.Theme;

		public EditorCanvas(ThemeEditorForm f)
		{
			_f = f;
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.UserPaint, value: true);
			_mg = Graphics.FromImage(_measureBmp);
			_mg.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
			Cursor = Cursors.Default;
		}

		public void DisposeRenderer()
		{
			_r.Dispose();
			_mg.Dispose();
			_measureBmp.Dispose();
		}

		public RectangleF WidgetBounds(Widget w)
		{
			string text = w.Type ?? string.Empty;
			try
			{
				switch (text)
				{
				case "text":
				case "value":
				{
					string txt = ((!(text == "text")) ? _r.ValueText(w, _f.Snapshot) : (w.Text ?? string.Empty));
					return _r.MeasureText(_mg, T, w, txt);
				}
				case "ring":
					if (w.Flat)
					{
						float num = (float)w.Thickness / 2f;
						return new RectangleF((float)w.X - num, (float)w.Y - num, w.W + w.Thickness, w.H + w.Thickness);
					}
					break;
				}
				if (text == "line")
				{
					float num2 = Math.Min(w.X, w.X + w.W);
					float num3 = Math.Min(w.Y, w.Y + w.H);
					float num4 = Math.Max(3f, (float)w.Thickness / 2f);
					return new RectangleF(num2 - num4, num3 - num4, (float)Math.Abs(w.W) + num4 * 2f, (float)Math.Abs(w.H) + num4 * 2f);
				}
			}
			catch
			{
			}
			return new RectangleF(w.X, w.Y, Math.Max(4, w.W), Math.Max(4, w.H));
		}

		private bool Resizable(Widget w)
		{
			string text = w.Type ?? string.Empty;
			if (text == "text" || text == "value")
			{
				return w.Anchor != "top" && w.W > 0;
			}
			return true;
		}

		private RectangleF ToScreen(RectangleF r)
		{
			return new RectangleF(r.X * Zoom, r.Y * Zoom, r.Width * Zoom, r.Height * Zoom);
		}

		private RectangleF[] Handles(RectangleF s)
		{
			float left = s.Left;
			float x = s.Left + s.Width / 2f;
			float right = s.Right;
			float top = s.Top;
			float y = s.Top + s.Height / 2f;
			float bottom = s.Bottom;
			PointF[] source = new PointF[8]
			{
				new PointF(left, top),
				new PointF(x, top),
				new PointF(right, top),
				new PointF(right, y),
				new PointF(right, bottom),
				new PointF(x, bottom),
				new PointF(left, bottom),
				new PointF(left, y)
			};
			return source.Select((PointF p) => new RectangleF(p.X - 4f, p.Y - 4f, 8f, 8f)).ToArray();
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			if (T == null)
			{
				graphics.Clear(Color.Black);
				return;
			}
			Bitmap bitmap = _f.VideoFrame();
			try
			{
				using (Bitmap image = _r.Render(T, _f.Snapshot, bitmap))
				{
					graphics.InterpolationMode = ((!(Zoom >= 1f)) ? InterpolationMode.HighQualityBilinear : InterpolationMode.NearestNeighbor);
					graphics.PixelOffsetMode = PixelOffsetMode.Half;
					graphics.DrawImage(image, 0f, 0f, (float)T.Width * Zoom, (float)T.Height * Zoom);
				}
			}
			catch (Exception ex)
			{
				graphics.Clear(Color.Black);
				TextRenderer.DrawText(graphics, Lang.T("Çizilemedi:") + " " + ex.Message, Font, new Point(10, 10), Color.OrangeRed);
			}
			finally
			{
				bitmap?.Dispose();
			}
			graphics.PixelOffsetMode = PixelOffsetMode.Default;
			graphics.InterpolationMode = InterpolationMode.Default;
			if (_f.GridVisible)
			{
				int gridSize = _f.GridSize;
				float num = (float)gridSize * Zoom;
				if (num >= 4f)
				{
					using (Pen pen = new Pen(Color.FromArgb(28, 255, 255, 255)))
					{
						using (Pen pen4 = new Pen(Color.FromArgb(28, 0, 0, 0)))
						{
							using (Pen pen2 = new Pen(Color.FromArgb(60, 120, 190, 255)))
							{
								for (int i = gridSize; i < T.Width; i += gridSize)
								{
									float num2 = (float)i * Zoom;
									Pen pen3 = ((i % (gridSize * 5) != 0) ? pen : pen2);
									graphics.DrawLine(pen4, num2 + 1f, 0f, num2 + 1f, base.Height);
									graphics.DrawLine(pen3, num2, 0f, num2, base.Height);
								}
								for (int j = gridSize; j < T.Height; j += gridSize)
								{
									float num3 = (float)j * Zoom;
									Pen pen5 = ((j % (gridSize * 5) != 0) ? pen : pen2);
									graphics.DrawLine(pen4, 0f, num3 + 1f, base.Width, num3 + 1f);
									graphics.DrawLine(pen5, 0f, num3, base.Width, num3);
								}
							}
						}
					}
				}
				Pen pen6 = new Pen(Color.FromArgb(90, 255, 120, 200));
				pen6.DashStyle = DashStyle.Dash;
				using (Pen pen7 = pen6)
				{
					graphics.DrawLine(pen7, (float)T.Width * Zoom / 2f, 0f, (float)T.Width * Zoom / 2f, base.Height);
					graphics.DrawLine(pen7, 0f, (float)T.Height * Zoom / 2f, base.Width, (float)T.Height * Zoom / 2f);
				}
			}
			if (_hover != null && _hover != Selected)
			{
				RectangleF rectangleF = ToScreen(WidgetBounds(_hover));
				Pen pen6 = new Pen(Color.FromArgb(160, 255, 255, 255));
				pen6.DashStyle = DashStyle.Dot;
				using (Pen pen8 = pen6)
				{
					graphics.DrawRectangle(pen8, rectangleF.X, rectangleF.Y, rectangleF.Width, rectangleF.Height);
				}
			}
			if (Selected == null || !T.Widgets.Contains(Selected))
			{
				return;
			}
			RectangleF s = ToScreen(WidgetBounds(Selected));
			Color accent = UiStyle.Accent;
			graphics.SmoothingMode = SmoothingMode.AntiAlias;
			using (Pen pen9 = new Pen(accent, 1.6f))
			{
				graphics.DrawRectangle(pen9, s.X, s.Y, s.Width, s.Height);
			}
			if (Resizable(Selected))
			{
				RectangleF[] array = Handles(s);
				for (int k = 0; k < array.Length; k++)
				{
					RectangleF rect = array[k];
					graphics.FillEllipse(Brushes.White, rect);
					using (Pen pen10 = new Pen(accent, 1.6f))
					{
						graphics.DrawEllipse(pen10, rect.X, rect.Y, rect.Width, rect.Height);
					}
				}
			}
			else
			{
				float num4 = (float)Selected.X * Zoom;
				float num5 = (float)Selected.Y * Zoom;
				graphics.FillEllipse(Brushes.White, num4 - 4f, num5 - 4f, 8f, 8f);
				using (Pen pen11 = new Pen(accent, 1.6f))
				{
					graphics.DrawEllipse(pen11, num4 - 4f, num5 - 4f, 8f, 8f);
				}
			}
			if (base.Capture && (_guideX || _guideY))
			{
				Pen pen6 = new Pen(Color.FromArgb(255, 55, 95), 1.4f);
				pen6.DashStyle = DashStyle.Dash;
				using (Pen pen12 = pen6)
				{
					if (_guideX)
					{
						graphics.DrawLine(pen12, (float)T.Width * Zoom / 2f, 0f, (float)T.Width * Zoom / 2f, base.Height);
					}
					if (_guideY)
					{
						graphics.DrawLine(pen12, 0f, (float)T.Height * Zoom / 2f, base.Width, (float)T.Height * Zoom / 2f);
					}
				}
			}
			string text = "X " + Selected.X + ", Y " + Selected.Y + ((!Resizable(Selected)) ? string.Empty : ("   " + Selected.W + " × " + Selected.H));
			Font font = UiStyle.F(12f, 2);
			Size size = TextRenderer.MeasureText(text, font);
			float num6 = s.Y - (float)size.Height - 10f;
			if (num6 < 0f)
			{
				num6 = s.Bottom + 6f;
			}
			RectangleF r = new RectangleF(s.X, num6, size.Width + 14, size.Height + 6);
			Ui.Fill(graphics, Color.FromArgb(225, 0, 0, 0), r, r.Height / 2f);
			TextRenderer.DrawText(graphics, text, font, new Point((int)r.X + 7, (int)r.Y + 3), Color.White);
			graphics.SmoothingMode = SmoothingMode.Default;
		}

		private Widget HitTest(PointF themePt)
		{
			if (T == null)
			{
				return null;
			}
			for (int num = T.Widgets.Count - 1; num >= 0; num--)
			{
				Widget widget = T.Widgets[num];
				if (!widget.Hidden)
				{
					RectangleF rectangleF = WidgetBounds(widget);
					rectangleF.Inflate(2f, 2f);
					if (rectangleF.Contains(themePt))
					{
						return widget;
					}
				}
			}
			return null;
		}

		private int HandleAt(Point screen)
		{
			if (Selected == null || !Resizable(Selected))
			{
				return -2;
			}
			RectangleF[] array = Handles(ToScreen(WidgetBounds(Selected)));
			for (int i = 0; i < array.Length; i++)
			{
				RectangleF rectangleF = array[i];
				rectangleF.Inflate(3f, 3f);
				if (rectangleF.Contains(screen))
				{
					return i;
				}
			}
			return -2;
		}

		protected override void OnMouseDown(MouseEventArgs e)
		{
			Focus();
			if (e.Button != MouseButtons.Left)
			{
				return;
			}
			PointF themePt = new PointF((float)e.X / Zoom, (float)e.Y / Zoom);
			int num = HandleAt(e.Location);
			if (num >= 0)
			{
				_dragHandle = num;
			}
			else
			{
				Widget widget = HitTest(themePt);
				if (widget != Selected)
				{
					Selected = widget;
					_f.OnSelectionChanged();
				}
				_dragHandle = ((widget == null) ? (-2) : (-1));
			}
			if (Selected != null && _dragHandle != -2)
			{
				_dragStart = e.Location;
				_orig = new Rectangle(Selected.X, Selected.Y, Selected.W, Selected.H);
				_dragMoved = false;
				base.Capture = true;
			}
			Invalidate();
		}

		protected override void OnMouseMove(MouseEventArgs e)
		{
			if (_dragHandle != -2 && Selected != null && base.Capture)
			{
				int num = (int)Math.Round((float)(e.X - _dragStart.X) / Zoom);
				int num2 = (int)Math.Round((float)(e.Y - _dragStart.Y) / Zoom);
				if (!_dragMoved && Math.Abs(e.X - _dragStart.X) < 3 && Math.Abs(e.Y - _dragStart.Y) < 3)
				{
					return;
				}
				if (!_dragMoved)
				{
					_f.BeginChange(null);
					_dragMoved = true;
				}
				bool snap = _f.SnapOn && (Control.ModifierKeys & Keys.Alt) == 0;
				Func<int, int> func = (int v) => (!snap) ? v : ((int)Math.Round((double)v / (double)_f.GridSize) * _f.GridSize);
				Widget selected = Selected;
				if (_dragHandle == -1)
				{
					selected.X = func(_orig.X + num);
					selected.Y = func(_orig.Y + num2);
					_guideX = (_guideY = false);
					if ((Control.ModifierKeys & Keys.Alt) == 0)
					{
						RectangleF rectangleF = WidgetBounds(selected);
						float num3 = 6f / Zoom;
						float num4 = (float)T.Width / 2f - (rectangleF.X + rectangleF.Width / 2f);
						float num5 = (float)T.Height / 2f - (rectangleF.Y + rectangleF.Height / 2f);
						if (Math.Abs(num4) < num3)
						{
							selected.X += (int)Math.Round(num4);
							_guideX = true;
						}
						if (Math.Abs(num5) < num3)
						{
							selected.Y += (int)Math.Round(num5);
							_guideY = true;
						}
					}
				}
				else
				{
					ResizeWidget(selected, _dragHandle, num, num2, func);
				}
				_f.Changed();
				_f.RefreshPositionFields();
				Invalidate();
				return;
			}
			int num6 = HandleAt(e.Location);
			if (num6 >= 0)
			{
				Cursor = HandleCursors[num6];
				return;
			}
			Widget widget = HitTest(new PointF((float)e.X / Zoom, (float)e.Y / Zoom));
			Cursor = ((widget == null) ? Cursors.Default : Cursors.SizeAll);
			if (widget != _hover)
			{
				_hover = widget;
				Invalidate();
			}
		}

		private void ResizeWidget(Widget w, int h, int dx, int dy, Func<int, int> S)
		{
			int num = _orig.X;
			int num2 = _orig.Y;
			int num3 = _orig.X + _orig.Width;
			int num4 = _orig.Y + _orig.Height;
			if (w.Type == "line")
			{
				if (h == 0 || h == 6 || h == 7)
				{
					w.X = S(_orig.X + dx);
					w.Y = S(_orig.Y + dy);
					w.W = _orig.X + _orig.Width - w.X;
					w.H = _orig.Y + _orig.Height - w.Y;
				}
				else
				{
					int num5 = S(_orig.X + _orig.Width + dx);
					int num6 = S(_orig.Y + _orig.Height + dy);
					w.W = num5 - w.X;
					w.H = num6 - w.Y;
				}
				return;
			}
			if (h == 0 || h == 6 || h == 7)
			{
				num = Math.Min(S(_orig.X + dx), num3 - 2);
			}
			if (h == 2 || h == 3 || h == 4)
			{
				num3 = Math.Max(S(_orig.X + _orig.Width + dx), num + 2);
			}
			if (h == 0 || h == 1 || h == 2)
			{
				num2 = Math.Min(S(_orig.Y + dy), num4 - 1);
			}
			if (h == 4 || h == 5 || h == 6)
			{
				num4 = Math.Max(S(_orig.Y + _orig.Height + dy), num2 + 1);
			}
			w.X = num;
			w.Y = num2;
			w.W = num3 - num;
			w.H = num4 - num2;
			if (w.Type == "ring")
			{
				int num7;
				switch (h)
				{
				case 1:
				case 5:
					num7 = w.H;
					break;
				case 3:
				case 7:
					num7 = w.W;
					break;
				default:
					num7 = Math.Max(w.W, w.H);
					break;
				}
				int num8 = num7;
				w.W = (w.H = num8);
				if (h == 0 || h == 6 || h == 7)
				{
					w.X = num3 - num8;
				}
				if (h == 0 || h == 1 || h == 2)
				{
					w.Y = num4 - num8;
				}
			}
		}

		protected override void OnMouseUp(MouseEventArgs e)
		{
			_guideX = (_guideY = false);
			if (base.Capture)
			{
				base.Capture = false;
			}
			if (_dragMoved)
			{
				_f.OnSelectionChanged();
			}
			_dragHandle = -2;
			_dragMoved = false;
		}

		protected override void OnMouseLeave(EventArgs e)
		{
			if (_hover != null)
			{
				_hover = null;
				Invalidate();
			}
		}

		protected override void OnMouseDoubleClick(MouseEventArgs e)
		{
			if (Selected != null && Selected.Type == "text")
			{
				_f.OnSelectionChanged();
			}
		}

		protected override bool IsInputKey(Keys keyData)
		{
			Keys keys = keyData & Keys.KeyCode;
			return keys == Keys.Left || keys == Keys.Right || keys == Keys.Up || keys == Keys.Down || base.IsInputKey(keyData);
		}
	}
}
