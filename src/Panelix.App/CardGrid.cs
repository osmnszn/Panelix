using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Panelix.App
{
	public class CardGrid : ScrollableControl, IThemed
	{
		public sealed class Item
		{
			public string Key;

			public string Title;

			public string Sub;

			public string Badge;

			public Image Image;

			public string Source;

			public bool? Star;

			public bool Dim;

			public double? Progress;

			public string Phase;

			public bool Failed;

			public bool Cancelable;

			public bool Deletable;

			public bool Header;

			public Func<Image> Live;

			internal float Fade = 1f;

			internal bool Removing;
		}

		private int _skeleton;

		private float _pulse;

		private readonly Timer _anim = new Timer
		{
			Interval = 33
		};

		private float _spin;

		public string CancelText = "Cancel";

		public bool ToggleSelect;

		public readonly List<Item> Items = new List<Item>();

		public readonly HashSet<string> Selected = new HashSet<string>();

		public int CardW = 196;

		public int ImageH = 118;

		public int Gap = 12;

		public bool Contain = true;

		private int _hover = -1;

		private readonly Timer _liveTimer = new Timer
		{
			Interval = 80
		};

		private Image _liveImg;

		private string _liveKey;

		private const int HeaderH = 40;

		private readonly List<RectangleF> _layout = new List<RectangleF>();

		private int _layoutH;

		private int _layoutW = -1;

		private bool _hoverImage;

		private bool _hoverTrash;

		public string EmptyText = string.Empty;

		public int Skeleton
		{
			get
			{
				return _skeleton;
			}
			set
			{
				if (_skeleton != value)
				{
					_skeleton = value;
					if (value > 0)
					{
						_anim.Start();
					}
					Invalidate();
				}
			}
		}

		private int Cols => Math.Max(1, (base.ClientSize.Width + Gap) / (CardW + Gap));

		private int CardH => ImageH + 58;

		private float ColW
		{
			get
			{
				int cols = Cols;
				return (float)(base.ClientSize.Width - (cols - 1) * Gap) / (float)cols;
			}
		}

		public string First
		{
			get
			{
				foreach (Item item in Items)
				{
					if (Selected.Contains(item.Key))
					{
						return item.Key;
					}
				}
				return null;
			}
		}

		public event Action<Item> CancelClicked;

		public event Action<Item> DeleteClicked;

		public event Action<Item> StarClicked;

		public event Action SelectionChanged;

		public event Action<Item> Activated;

		public CardGrid()
		{
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.UserPaint, value: true);
			AutoScroll = true;
			base.TabStop = true;
			_anim.Tick += delegate
			{
				AnimTick();
			};
			_liveTimer.Tick += delegate
			{
				LiveTick();
			};
		}

		private RectangleF FavRect(RectangleF r)
		{
			return new RectangleF((!Ui.Rtl) ? (r.X + 8f) : (r.Right - 40f), r.Y + (float)ImageH - 38f, 32f, 32f);
		}

		private bool CanDelete(int i)
		{
			Item item = Items[i];
			return item.Deletable && !item.Cancelable && !item.Progress.HasValue && !item.Failed && !item.Removing;
		}

		private static void DrawTrash(Graphics g, RectangleF r, bool hot)
		{
			using (SolidBrush brush = new SolidBrush((!hot) ? Color.FromArgb(170, 10, 14, 22) : UiStyle.Bad))
			{
				g.FillEllipse(brush, r);
			}
			float num = r.X + r.Width / 2f;
			float num2 = r.Y + r.Height / 2f;
			Pen pen = new Pen(Color.White, 1.8f);
			pen.StartCap = LineCap.Round;
			pen.EndCap = LineCap.Round;
			pen.LineJoin = LineJoin.Round;
			using (Pen pen2 = pen)
			{
				g.DrawLine(pen2, num - 7f, num2 - 4.5f, num + 7f, num2 - 4.5f);
				g.DrawLine(pen2, num - 2.5f, num2 - 7f, num + 2.5f, num2 - 7f);
				g.DrawLines(pen2, new PointF[4]
				{
					new PointF(num - 5.5f, num2 - 2.5f),
					new PointF(num - 4.5f, num2 + 7f),
					new PointF(num + 4.5f, num2 + 7f),
					new PointF(num + 5.5f, num2 - 2.5f)
				});
				g.DrawLine(pen2, num - 1.6f, num2 - 0.5f, num - 1.6f, num2 + 4.5f);
				g.DrawLine(pen2, num + 1.6f, num2 - 0.5f, num + 1.6f, num2 + 4.5f);
			}
		}

		public void FadeOut(string key)
		{
			Item item = Items.Find((Item x) => x.Key == key);
			if (item != null)
			{
				item.Removing = true;
				Selected.Remove(key);
				EnsureAnim();
			}
		}

		public Item Find(string key)
		{
			return Items.Find((Item x) => x.Key == key);
		}

		public void SetProgress(string key, double? progress, string phase, bool failed = false)
		{
			Item item = Find(key);
			if (item != null)
			{
				item.Progress = progress;
				item.Phase = phase;
				item.Failed = failed;
				EnsureAnim();
				Invalidate();
			}
		}

		private void EnsureAnim()
		{
			if (Items.Exists((Item x) => x.Progress.HasValue || x.Removing) && !_anim.Enabled)
			{
				_anim.Start();
			}
		}

		private void AnimTick()
		{
			_spin = (_spin + 9f) % 360f;
			_pulse = (_pulse + 0.06f) % ((float)Math.PI * 2f);
			if (_skeleton > 0 && Items.Count == 0)
			{
				Invalidate();
				return;
			}
			bool flag = false;
			bool flag2 = false;
			for (int num = Items.Count - 1; num >= 0; num--)
			{
				Item item = Items[num];
				if (item.Removing)
				{
					item.Fade -= 0.09f;
					if (item.Fade <= 0f)
					{
						Items.RemoveAt(num);
						flag2 = true;
						continue;
					}
					flag = true;
				}
				if (item.Progress.HasValue)
				{
					flag = true;
				}
			}
			if (flag2)
			{
				Reflow();
			}
			else
			{
				Invalidate();
			}
			if (!flag)
			{
				_anim.Stop();
			}
		}

		private bool ImageHit(int i, Point p)
		{
			RectangleF rectangleF = CardRect(i);
			return new RectangleF(rectangleF.X, rectangleF.Y, rectangleF.Width, ImageH + 2).Contains(p);
		}

		private static void Ring(Graphics g, RectangleF ir, double? p, bool failed, float spin, string cancel = null)
		{
			float num = Math.Min(26f, ir.Height / 3.2f);
			float num2 = ir.X + ir.Width / 2f;
			float num3 = ir.Y + ir.Height / 2f;
			RectangleF rectangleF = new RectangleF(num2 - num, num3 - num, num * 2f, num * 2f);
			if (cancel != null)
			{
				num3 -= 9f;
			}
			rectangleF = new RectangleF(num2 - num, num3 - num, num * 2f, num * 2f);
			using (SolidBrush brush = new SolidBrush(Color.FromArgb((cancel == null) ? 150 : 185, 0, 0, 0)))
			{
				g.FillRectangle(brush, ir);
			}
			using (Pen pen = new Pen(Color.FromArgb(70, 255, 255, 255), 4.5f))
			{
				g.DrawEllipse(pen, rectangleF);
			}
			Color color = ((!failed) ? UiStyle.Accent : UiStyle.Bad);
			Pen pen2 = new Pen(color, 4.5f);
			pen2.StartCap = LineCap.Round;
			pen2.EndCap = LineCap.Round;
			using (Pen pen3 = pen2)
			{
				if (failed)
				{
					g.DrawEllipse(pen3, rectangleF);
				}
				else if (p.Value < 0.0)
				{
					g.DrawArc(pen3, rectangleF, spin - 90f, 100f);
				}
				else if (p.Value > 0.002)
				{
					g.DrawArc(pen3, rectangleF, -90f, (float)(360.0 * Math.Min(1.0, p.Value)));
				}
			}
			if (cancel != null)
			{
				pen2 = new Pen(Color.White, 3.2f);
				pen2.StartCap = LineCap.Round;
				pen2.EndCap = LineCap.Round;
				using (Pen pen4 = pen2)
				{
					float num4 = num * 0.38f;
					g.DrawLine(pen4, num2 - num4, num3 - num4, num2 + num4, num3 + num4);
					g.DrawLine(pen4, num2 + num4, num3 - num4, num2 - num4, num3 + num4);
				}
				Ui.Text(g, cancel, UiStyle.F(13f, 3), Color.White, Rectangle.Round(new RectangleF(ir.X, rectangleF.Bottom + 6f, ir.Width, 20f)), center: true);
			}
			else
			{
				string text = (failed ? "!" : ((!(p.Value >= 0.0)) ? string.Empty : (Math.Round(p.Value * 100.0) + "%")));
				if (text.Length > 0)
				{
					Ui.Text(g, text, UiStyle.F((!failed) ? 13 : 18, 3), Color.White, Rectangle.Round(rectangleF), center: true);
				}
			}
		}

		private RectangleF StarRect(RectangleF r)
		{
			return new RectangleF((!Ui.Rtl) ? (r.Right - 40f) : (r.X + 8f), r.Y + 8f, 32f, 32f);
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				_anim.Dispose();
				_liveTimer.Dispose();
				if (_liveImg != null)
				{
					_liveImg.Dispose();
				}
			}
			base.Dispose(disposing);
		}

		private void LiveTick()
		{
			Item item = ((_hover < 0 || _hover >= Items.Count) ? null : Items[_hover]);
			if (item == null || item.Live == null || !base.Visible)
			{
				_liveTimer.Stop();
				if (_liveImg != null)
				{
					_liveImg.Dispose();
					_liveImg = null;
					_liveKey = null;
					Invalidate();
				}
				return;
			}
			Image image = null;
			try
			{
				image = item.Live();
			}
			catch
			{
			}
			if (image != null)
			{
				if (_liveImg != null)
				{
					_liveImg.Dispose();
				}
				_liveImg = image;
				_liveKey = item.Key;
				Invalidate(Rectangle.Ceiling(CardRect(_hover)));
			}
		}

		private void HoverChanged()
		{
			Item item = ((_hover < 0 || _hover >= Items.Count) ? null : Items[_hover]);
			if (item != null && item.Live != null)
			{
				if (!_liveTimer.Enabled)
				{
					_liveTimer.Start();
				}
			}
			else if (_liveTimer.Enabled || _liveImg != null)
			{
				LiveTick();
			}
		}

		public void Restyle()
		{
			UiStyle.ScrollTheme(this);
			Invalidate();
		}

		private void Layout_()
		{
			_layout.Clear();
			int cols = Cols;
			float colW = ColW;
			float num = 0f;
			int num2 = 0;
			foreach (Item item in Items)
			{
				if (item.Header)
				{
					if (num2 > 0)
					{
						num += (float)(CardH + Gap);
						num2 = 0;
					}
					_layout.Add(new RectangleF(0f, num, base.ClientSize.Width, 40f));
					num += 40f;
				}
				else
				{
					int num3 = ((!Ui.Rtl) ? num2 : (cols - 1 - num2));
					_layout.Add(new RectangleF((float)num3 * (colW + (float)Gap), num, colW, CardH));
					if (++num2 >= cols)
					{
						num2 = 0;
						num += (float)(CardH + Gap);
					}
				}
			}
			if (num2 > 0)
			{
				num += (float)(CardH + Gap);
			}
			_layoutH = (int)num;
			_layoutW = base.ClientSize.Width;
		}

		public void Reflow()
		{
			Layout_();
			base.AutoScrollMinSize = new Size(0, _layoutH);
			Invalidate();
		}

		protected override void OnResize(EventArgs e)
		{
			base.OnResize(e);
			Reflow();
		}

		private RectangleF CardRect(int i)
		{
			if (_layout.Count != Items.Count || _layoutW != base.ClientSize.Width)
			{
				Layout_();
			}
			if (i < 0 || i >= _layout.Count)
			{
				// Yerlesim cizim sirasinda (kaydirma cubugu cikip kaybolurken) yeniden kuruldu; bu kart bir sonraki cizimde
				return RectangleF.Empty;
			}
			RectangleF rectangleF = _layout[i];
			return new RectangleF(rectangleF.X, rectangleF.Y + (float)base.AutoScrollPosition.Y, rectangleF.Width, rectangleF.Height);
		}

		private int HitTest(Point p)
		{
			for (int i = 0; i < Items.Count; i++)
			{
				if (!Items[i].Header && CardRect(i).Contains(p))
				{
					return i;
				}
			}
			return -1;
		}

		public void SelectOnly(string key)
		{
			Selected.Clear();
			if (key != null)
			{
				Selected.Add(key);
			}
			Invalidate();
			ScrollTo(key);
		}

		private void ScrollTo(string key)
		{
			int num = Items.FindIndex((Item x) => x.Key == key);
			if (num >= 0)
			{
				RectangleF rectangleF = CardRect(num);
				if (rectangleF.Top < 0f || rectangleF.Bottom > (float)base.ClientSize.Height)
				{
					base.AutoScrollPosition = new Point(0, (int)(rectangleF.Top - (float)base.AutoScrollPosition.Y) - Gap);
				}
			}
		}

		protected override void OnMouseMove(MouseEventArgs e)
		{
			int num = HitTest(e.Location);
			bool flag = num >= 0 && Items[num].Cancelable && ImageHit(num, e.Location);
			bool flag2 = num >= 0 && CanDelete(num) && StarRect(CardRect(num)).Contains(e.Location);
			bool flag3 = num >= 0 && Items[num].Star.HasValue && !Items[num].Cancelable && FavRect(CardRect(num)).Contains(e.Location);
			if (num != _hover || flag != _hoverImage || flag2 != _hoverTrash)
			{
				bool flag4 = num != _hover;
				_hover = num;
				_hoverImage = flag;
				_hoverTrash = flag2;
				Invalidate();
				if (flag4)
				{
					HoverChanged();
				}
			}
			Cursor = ((!flag && !flag2 && !flag3) ? Cursors.Default : Cursors.Hand);
			base.OnMouseMove(e);
		}

		protected override void OnMouseLeave(EventArgs e)
		{
			_hover = -1;
			_hoverImage = false;
			_hoverTrash = false;
			Cursor = Cursors.Default;
			Invalidate();
			HoverChanged();
			base.OnMouseLeave(e);
		}

		protected override void OnMouseDown(MouseEventArgs e)
		{
			Focus();
			int num = HitTest(e.Location);
			if (num >= 0 && e.Button == MouseButtons.Left && Items[num].Cancelable && (StarRect(CardRect(num)).Contains(e.Location) || ImageHit(num, e.Location)))
			{
				this.CancelClicked?.Invoke(Items[num]);
				base.OnMouseDown(e);
				return;
			}
			if (num >= 0 && e.Button == MouseButtons.Left && CanDelete(num) && StarRect(CardRect(num)).Contains(e.Location))
			{
				this.DeleteClicked?.Invoke(Items[num]);
				base.OnMouseDown(e);
				return;
			}
			if (num >= 0 && e.Button == MouseButtons.Left && Items[num].Star.HasValue && !Items[num].Cancelable && FavRect(CardRect(num)).Contains(e.Location))
			{
				this.StarClicked?.Invoke(Items[num]);
				base.OnMouseDown(e);
				return;
			}
			if (num >= 0)
			{
				string key = Items[num].Key;
				if (ToggleSelect && e.Button == MouseButtons.Left)
				{
					if (!Selected.Remove(key))
					{
						Selected.Add(key);
					}
				}
				else if ((Control.ModifierKeys & Keys.Control) != 0)
				{
					if (!Selected.Remove(key))
					{
						Selected.Add(key);
					}
				}
				else if (e.Button != MouseButtons.Right || !Selected.Contains(key))
				{
					Selected.Clear();
					Selected.Add(key);
				}
				Invalidate();
				this.SelectionChanged?.Invoke();
			}
			base.OnMouseDown(e);
		}

		protected override void OnMouseDoubleClick(MouseEventArgs e)
		{
			int num = HitTest(e.Location);
			if (num >= 0)
			{
				this.Activated?.Invoke(Items[num]);
			}
			base.OnMouseDoubleClick(e);
		}

		protected override bool IsInputKey(Keys k)
		{
			return k == Keys.Left || k == Keys.Right || k == Keys.Up || k == Keys.Down || k == Keys.Enter || base.IsInputKey(k);
		}

		protected override void OnKeyDown(KeyEventArgs e)
		{
			int num = Items.FindIndex((Item x) => Selected.Contains(x.Key));
			int num2 = ((e.KeyCode == Keys.Left) ? (-1) : ((e.KeyCode == Keys.Right) ? 1 : ((e.KeyCode == Keys.Up) ? (-Cols) : ((e.KeyCode == Keys.Down) ? Cols : 0))));
			if (Ui.Rtl && (e.KeyCode == Keys.Left || e.KeyCode == Keys.Right))
			{
				num2 = -num2;
			}
			if (num2 != 0 && Items.Count > 0)
			{
				int i = Math.Max(0, Math.Min(Items.Count - 1, (num >= 0) ? (num + num2) : 0));
				for (int num3 = ((num2 > 0) ? 1 : (-1)); Items[i].Header && i + num3 >= 0 && i + num3 < Items.Count; i += num3)
				{
				}
				if (Items[i].Header)
				{
					i = ((num >= 0) ? num : 0);
				}
				SelectOnly(Items[i].Key);
				this.SelectionChanged?.Invoke();
				e.Handled = true;
			}
			else if (e.KeyCode == Keys.Enter && num >= 0)
			{
				this.Activated?.Invoke(Items[num]);
			}
			else if (e.KeyCode == Keys.A && e.Control)
			{
				foreach (Item item in Items)
				{
					if (!item.Header)
					{
						Selected.Add(item.Key);
					}
				}
				Invalidate();
				this.SelectionChanged?.Invoke();
			}
			base.OnKeyDown(e);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			graphics.Clear(UiStyle.InheritBack(this));
			Ui.Smooth(graphics);
			for (int i = 0; i < Items.Count; i++)
			{
				RectangleF r = CardRect(i);
				if (r.Bottom < 0f || r.Top > (float)base.ClientSize.Height)
				{
					continue;
				}
				Item item = Items[i];
				if (item.Header)
				{
					Graphics g = graphics;
					string title = item.Title;
					Font f = UiStyle.F(16f, 2);
					Color fore = UiStyle.Fore;
					Rectangle r2 = new Rectangle((int)r.X + 2, (int)r.Y + 6, (int)r.Width - 4, 26);
					bool rtl = Ui.Rtl;
					Ui.Text(g, title, f, fore, r2, center: false, vcenter: true, wrap: false, rtl);
					if (!string.IsNullOrEmpty(item.Sub) && !Ui.Rtl)
					{
						int width = Ui.Measure(item.Title, UiStyle.F(16f, 2)).Width;
						Ui.Text(graphics, item.Sub, UiStyle.F(13f), UiStyle.Sub, new Rectangle((int)(r.X + 12f + (float)width), (int)r.Y + 8, (int)(r.Width - (float)width - 16f), 24));
					}
					continue;
				}
				bool flag = Selected.Contains(item.Key);
				Ui.Fill(graphics, (i != _hover || flag) ? UiStyle.Surface : UiStyle.Hover, r, UiStyle.Radius + 2);
				RectangleF rectangleF = new RectangleF(r.X + 2f, r.Y + 2f, r.Width - 4f, ImageH);
				using (GraphicsPath clip = Ui.Round(new RectangleF(r.X, r.Y, r.Width, ImageH + 2), UiStyle.Radius + 2))
				{
					GraphicsState gstate = graphics.Save();
					graphics.SetClip(clip);
					using (SolidBrush brush = new SolidBrush(Color.FromArgb(14, 19, 27)))
					{
						graphics.FillRectangle(brush, r.X, r.Y, r.Width, ImageH + 2);
					}
					Image image = ((i != _hover || _liveImg == null || !(_liveKey == item.Key)) ? item.Image : _liveImg);
					if (image != null)
					{
						float num = ((!Contain) ? Math.Max(rectangleF.Width / (float)image.Width, rectangleF.Height / (float)image.Height) : Math.Min(rectangleF.Width / (float)image.Width, rectangleF.Height / (float)image.Height));
						float num2 = (float)image.Width * num;
						float num3 = (float)image.Height * num;
						graphics.DrawImage(image, rectangleF.X + (rectangleF.Width - num2) / 2f, rectangleF.Y + (rectangleF.Height - num3) / 2f, num2, num3);
					}
					graphics.Restore(gstate);
				}
				if (item.Dim)
				{
					using (SolidBrush brush2 = new SolidBrush(Color.FromArgb(120, 14, 19, 27)))
					{
						graphics.FillRectangle(brush2, r.X, r.Y, r.Width, ImageH + 2);
					}
				}
				if (item.Progress.HasValue || item.Failed)
				{
					GraphicsState gstate2 = graphics.Save();
					using (GraphicsPath clip2 = Ui.Round(new RectangleF(r.X, r.Y, r.Width, ImageH + 2), UiStyle.Radius + 2))
					{
						graphics.SetClip(clip2);
					}
					RectangleF ir = new RectangleF(r.X, r.Y, r.Width, ImageH + 2);
					double? progress = item.Progress;
					Ring(graphics, ir, (!progress.HasValue) ? 0.0 : progress.Value, item.Failed, _spin, (!item.Cancelable || item.Failed || i != _hover || !_hoverImage) ? null : CancelText);
					graphics.Restore(gstate2);
				}
				if (item.Cancelable && (i != _hover || !_hoverImage))
				{
					RectangleF rect = StarRect(r);
					using (SolidBrush brush3 = new SolidBrush(Color.FromArgb(170, 10, 14, 22)))
					{
						graphics.FillEllipse(brush3, rect);
					}
					Pen pen = new Pen(Color.FromArgb(235, 255, 255, 255), 2f);
					pen.StartCap = LineCap.Round;
					pen.EndCap = LineCap.Round;
					using (Pen pen2 = pen)
					{
						float num4 = rect.X + rect.Width / 2f;
						float num5 = rect.Y + rect.Height / 2f;
						graphics.DrawLine(pen2, num4 - 5f, num5 - 5f, num4 + 5f, num5 + 5f);
						graphics.DrawLine(pen2, num4 + 5f, num5 - 5f, num4 - 5f, num5 + 5f);
					}
				}
				if (!item.Cancelable && i == _hover && CanDelete(i))
				{
					DrawTrash(graphics, StarRect(r), _hoverTrash);
				}
				if (!item.Cancelable && item.Star.HasValue && (item.Star.Value || i == _hover))
				{
					RectangleF rect2 = FavRect(r);
					using (SolidBrush brush4 = new SolidBrush(Color.FromArgb(150, 10, 14, 22)))
					{
						graphics.FillEllipse(brush4, rect2);
					}
					PointF[] points = StarPoints(rect2.X + rect2.Width / 2f, rect2.Y + rect2.Height / 2f + 1f, 10.5f, 4.6f);
					if (item.Star.Value)
					{
						using (SolidBrush brush5 = new SolidBrush(UiStyle.Accent))
						{
							graphics.FillPolygon(brush5, points);
						}
					}
					else
					{
						Pen pen = new Pen(Color.FromArgb(230, 255, 255, 255), 1.8f);
						pen.LineJoin = LineJoin.Round;
						using (Pen pen3 = pen)
						{
							graphics.DrawPolygon(pen3, points);
						}
					}
				}
				if (ToggleSelect && flag)
				{
					RectangleF rect3 = new RectangleF((!Ui.Rtl) ? (r.X + 8f) : (r.Right - 40f), r.Y + 8f, 28f, 28f);
					using (SolidBrush brush6 = new SolidBrush(UiStyle.Accent))
					{
						graphics.FillEllipse(brush6, rect3);
					}
					Pen pen = new Pen(UiStyle.AccentFore, 3f);
					pen.StartCap = LineCap.Round;
					pen.EndCap = LineCap.Round;
					using (Pen pen4 = pen)
					{
						graphics.DrawLines(pen4, new PointF[3]
						{
							new PointF(rect3.X + 7f, rect3.Y + 14.5f),
							new PointF(rect3.X + 12f, rect3.Y + 19.5f),
							new PointF(rect3.X + 21f, rect3.Y + 9.5f)
						});
					}
				}
				if (!string.IsNullOrEmpty(item.Badge))
				{
					Font f2 = UiStyle.F(12f, 3);
					Size size = Ui.Measure(item.Badge, f2);
					RectangleF rectangleF2 = new RectangleF((!Ui.Rtl) ? (r.X + 10f) : (r.Right - 10f - (float)size.Width - 14f), r.Y + 10f, size.Width + 14, 22f);
					Ui.Fill(graphics, UiStyle.Ok, rectangleF2, 11f);
					Ui.Text(graphics, item.Badge, f2, Color.FromArgb(16, 32, 30), Rectangle.Round(rectangleF2), center: true);
				}
				Ui.Text(graphics, item.Title, UiStyle.F(15f, 2), UiStyle.Fore, new Rectangle((int)r.X + 12, (int)(r.Y + (float)ImageH + 8f), (int)r.Width - 24, 22));
				if (!string.IsNullOrEmpty(item.Phase))
				{
					Ui.Text(graphics, item.Phase, UiStyle.F(13f, 2), (!item.Failed) ? UiStyle.AccentLine : UiStyle.Bad, new Rectangle((int)r.X + 12, (int)(r.Y + (float)ImageH + 30f), (int)r.Width - 24, 20));
				}
				else
				{
					Ui.Text(graphics, item.Sub, UiStyle.F(13f), UiStyle.Sub, new Rectangle((int)r.X + 12, (int)(r.Y + (float)ImageH + 30f), (int)r.Width - 24, 20));
				}
				if (flag)
				{
					Ui.Stroke(graphics, UiStyle.Accent, r, UiStyle.Radius + 2, 2.5f);
				}
				if (item.Fade < 1f)
				{
					using (SolidBrush brush7 = new SolidBrush(Color.FromArgb((int)(255f * (1f - Math.Max(0f, item.Fade))), UiStyle.InheritBack(this))))
					{
						graphics.FillRectangle(brush7, r.X - 1f, r.Y - 1f, r.Width + 2f, r.Height + 2f);
					}
				}
			}
			if (Items.Count == 0 && _skeleton > 0)
			{
				int alpha = (int)(18.0 + 14.0 * (0.5 + 0.5 * Math.Sin(_pulse)));
				Color c = Color.FromArgb(alpha, UiStyle.Fore);
				for (int j = 0; j < _skeleton; j++)
				{
					RectangleF r3 = CardRect(j);
					Ui.Fill(graphics, UiStyle.Surface, r3, UiStyle.Radius + 2);
					Ui.Fill(graphics, c, new RectangleF(r3.X + 2f, r3.Y + 2f, r3.Width - 4f, ImageH - 2), UiStyle.Radius);
					Ui.Fill(graphics, c, new RectangleF(r3.X + 12f, r3.Y + (float)ImageH + 12f, r3.Width * 0.6f, 12f), 6f);
					Ui.Fill(graphics, c, new RectangleF(r3.X + 12f, r3.Y + (float)ImageH + 34f, r3.Width * 0.4f, 10f), 5f);
				}
			}
			else if (Items.Count == 0)
			{
				Ui.Text(graphics, EmptyText, UiStyle.F(15f), UiStyle.Sub, new Rectangle(0, 0, base.ClientSize.Width, 80), center: true);
			}
		}

		private static PointF[] StarPoints(float cx, float cy, float ro, float ri)
		{
			PointF[] array = new PointF[10];
			for (int i = 0; i < 10; i++)
			{
				double num = -Math.PI / 2.0 + (double)i * Math.PI / 5.0;
				float num2 = ((i % 2 != 0) ? ri : ro);
				array[i] = new PointF(cx + (float)(Math.Cos(num) * (double)num2), cy + (float)(Math.Sin(num) * (double)num2));
			}
			return array;
		}
	}
}
