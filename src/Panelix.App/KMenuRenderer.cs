using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Panelix.App
{
	public sealed class KMenuRenderer : ToolStripRenderer
	{
		protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
		{
			using (SolidBrush brush = new SolidBrush(UiStyle.Raised))
			{
				e.Graphics.FillRectangle(brush, e.AffectedBounds);
			}
		}

		protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
		{
			using (Pen pen = new Pen(UiStyle.Border))
			{
				e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
			}
		}

		protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
		{
		}

		protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
		{
			if (e.Item.Selected && e.Item.Enabled)
			{
				Graphics graphics = e.Graphics;
				Ui.Smooth(graphics);
				RectangleF r = new RectangleF(4f, 1f, e.Item.Width - 8, e.Item.Height - 2);
				bool flag = e.Item.Tag as string== "danger";
				Ui.Fill(graphics, (!flag) ? UiStyle.Hover : Color.FromArgb(40, UiStyle.Bad), r, 6f);
			}
		}

		protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
		{
			bool flag = e.Item.Tag as string== "danger";
			e.TextColor = ((!e.Item.Enabled) ? Color.FromArgb(120, UiStyle.Fore) : ((!flag) ? UiStyle.Fore : UiStyle.Bad));
			e.TextFont = UiStyle.F(14f);
			base.OnRenderItemText(e);
		}

		protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
		{
			Graphics graphics = e.Graphics;
			Ui.Smooth(graphics);
			Rectangle imageRectangle = e.ImageRectangle;
			float num = (float)imageRectangle.X + (float)imageRectangle.Width / 2f;
			float num2 = (float)imageRectangle.Y + (float)imageRectangle.Height / 2f;
			Pen pen = new Pen(UiStyle.AccentLine, 2f);
			pen.StartCap = LineCap.Round;
			pen.EndCap = LineCap.Round;
			pen.LineJoin = LineJoin.Round;
			using (Pen pen2 = pen)
			{
				graphics.DrawLines(pen2, new PointF[3]
				{
					new PointF(num - 5f, num2),
					new PointF(num - 1.5f, num2 + 3.5f),
					new PointF(num + 5f, num2 - 4f)
				});
			}
		}

		protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
		{
			int num = e.Item.Height / 2;
			using (Pen pen = new Pen(UiStyle.Border))
			{
				e.Graphics.DrawLine(pen, 10, num, e.Item.Width - 10, num);
			}
		}

		protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
		{
			e.ArrowColor = UiStyle.Sub;
			base.OnRenderArrow(e);
		}
	}
}
