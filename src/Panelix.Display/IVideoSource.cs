using System;
using System.Drawing;

namespace Panelix.Display
{
	public interface IVideoSource : IDisposable
	{
		Bitmap NextFrame(out int durationMs);
	}
}
