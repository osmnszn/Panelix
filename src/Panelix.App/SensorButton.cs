using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Panelix.Sensors;

namespace Panelix.App
{
	public sealed class SensorButton : Control, IThemed
	{
		private readonly ThemeEditorForm _f;

		public string Key;

		private bool _hover;

		public SensorButton(ThemeEditorForm f)
		{
			_f = f;
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, value: true);
			Cursor = Cursors.Hand;
		}

		public void Restyle()
		{
			Invalidate();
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

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			graphics.Clear((base.Parent == null) ? UiStyle.Back : UiStyle.InheritBack(this));
			Ui.Smooth(graphics);
			Color c = ((!_hover) ? UiStyle.Raised : ((!UiStyle.Dark) ? ControlPaint.Dark(UiStyle.Raised, 0.03f) : ControlPaint.Light(UiStyle.Raised, 0.12f)));
			Ui.Fill(graphics, c, new RectangleF(0f, 0f, base.Width, base.Height), UiStyle.Radius);
			Reading reading = ((!string.IsNullOrEmpty(Key)) ? _f.Snapshot.Get(Key) : null);
			string s = ((reading != null) ? Lang.SensorText(reading.Group) : ((!string.IsNullOrEmpty(Key)) ? Key : Lang.T("Sensör seçin")));
			string s2 = ((reading == null) ? string.Empty : Lang.SensorText(reading.Label));
			string s3 = ((reading == null) ? string.Empty : reading.Display());
			Ui.Text(graphics, s, UiStyle.F(13f, 2), UiStyle.Fore, new Rectangle(12, 5, base.Width - 90, 20));
			Ui.Text(graphics, s2, UiStyle.F(12f), UiStyle.Sub, new Rectangle(12, 24, base.Width - 90, 18));
			Ui.Text(graphics, s3, UiStyle.F(13f, 2), UiStyle.AccentLine, new Rectangle(base.Width - 92, 0, 70, base.Height), center: false, vcenter: true, wrap: false, alignEnd: true);
			float num = ((!Lang.Rtl) ? (base.Width - 12) : 12);
			float num2 = (float)base.Height / 2f;
			Pen pen = new Pen(UiStyle.Sub, 1.8f);
			pen.StartCap = LineCap.Round;
			pen.EndCap = LineCap.Round;
			using (Pen pen2 = pen)
			{
				graphics.DrawLines(pen2, Lang.Rtl ? new PointF[3]
				{
					new PointF(num + 3f, num2 - 5f),
					new PointF(num - 2f, num2),
					new PointF(num + 3f, num2 + 5f)
				} : new PointF[3]
				{
					new PointF(num - 3f, num2 - 5f),
					new PointF(num + 2f, num2),
					new PointF(num - 3f, num2 + 5f)
				});
			}
		}
	}
}
