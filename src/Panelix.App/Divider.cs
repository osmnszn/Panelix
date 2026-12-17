using System.Windows.Forms;

namespace Panelix.App
{
	public sealed class Divider : Control, IThemed
	{
		public Divider()
		{
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, value: true);
		}

		public void Restyle()
		{
			Invalidate();
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			e.Graphics.Clear(UiStyle.Border);
		}
	}
}
