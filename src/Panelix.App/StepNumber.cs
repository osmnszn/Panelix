using System.Drawing;
using System.Windows.Forms;

namespace Panelix.App
{
	public class StepNumber : Control, IThemed
	{
		public int Number;

		public StepNumber()
		{
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, value: true);
		}

		public void Restyle()
		{
			Invalidate();
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			graphics.Clear((base.Parent == null) ? UiStyle.Back : UiStyle.InheritBack(this));
			Ui.Smooth(graphics);
			Ui.Fill(graphics, UiStyle.Raised, new RectangleF(0f, 0f, base.Width - 1, base.Height - 1), (float)base.Height / 2f);
			Ui.Text(graphics, Number.ToString(), UiStyle.F(13f, 2), UiStyle.AccentLine, new Rectangle(0, 0, base.Width, base.Height), center: true);
		}
	}
}
