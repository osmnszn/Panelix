using System.IO;

namespace Panelix.Display
{
	public sealed class DeviceFileEntry
	{
		public string Dir;

		public string Name;

		public string Source;

		public long Size = -1L;

		public long Uploaded;

		public bool OnSd;

		public bool IsVideo;

		public bool Favorite;

		public string Path => Dir + Name;

		public bool Ours => Name.StartsWith("ep_");

		public string Title => (Source == null) ? Name : System.IO.Path.GetFileName(Source);
	}
}
