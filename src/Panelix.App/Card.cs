using System.Drawing;
using System.Windows.Forms;

namespace Panelix.App
{
	public class Card : Panel, IThemed
	{
		public string Kind = "surface";

		public bool Outline;

		public Color FillColor => (Kind == "raised") ? UiStyle.Raised : ((Kind == "warn") ? UiStyle.WarnBack : ((Kind == "nav") ? UiStyle.Nav : ((Kind == "navcard") ? UiStyle.NavCard : ((!(Kind == "back")) ? UiStyle.Surface : UiStyle.Back))));

		public Card()
		{
			DoubleBuffered = true;
			SetStyle(ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, value: true);
		}

		public void Restyle()
		{
			BackColor = ((base.Parent == null) ? UiStyle.Back : UiStyle.InheritBack(this));
			Invalidate();
		}

		protected override void OnPaintBackground(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			graphics.Clear((base.Parent == null) ? UiStyle.Back : UiStyle.InheritBack(this));
			if (!(Kind == "back"))
			{
				Ui.Smooth(graphics);
				Ui.Fill(graphics, FillColor, new RectangleF(0f, 0f, base.Width, base.Height), UiStyle.CardRadius);
				if (Outline)
				{
					Ui.Stroke(graphics, UiStyle.Border, new RectangleF(0f, 0f, base.Width, base.Height), UiStyle.CardRadius, 1f);
				}
			}
		}
	}
}
