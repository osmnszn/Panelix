using System.IO;

namespace Panelix.Display
{
	public sealed class DeviceVideoFile
	{
		public string Remote;

		public string Name;

		public long Bytes;

		public bool OnSd;

		public string Source;

		public long Uploaded;

		public bool Favorite;

		public long EstKb;

		public string Title => (Source == null) ? Name : Path.GetFileName(Source);
	}
}
