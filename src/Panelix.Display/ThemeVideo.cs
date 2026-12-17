using System.Drawing;
using Panelix.Theming;

namespace Panelix.Display
{
	public static class ThemeVideo
	{
		public static int RotationFor(Theme t, string fullPath)
		{
			if (t == null)
			{
				return 0;
			}
			if (t.VideoRotate.HasValue)
			{
				return VideoSources.NormRotate(t.VideoRotate.Value);
			}
			return AutoRotation(t, fullPath);
		}

		public static int AutoRotation(Theme t, string fullPath)
		{
			if (t == null || t.Source != "ithal" || t.Height <= t.Width || string.IsNullOrEmpty(fullPath))
			{
				return 0;
			}
			Size size = VideoSources.ProbeSize(fullPath);
			return (size.Width > size.Height && size.Height > 0) ? 270 : 0;
		}
	}
}
