using System.Collections.Generic;

namespace Panelix.Display
{
	public sealed class SpaceRequest
	{
		public string NewName;

		public string NewSource;

		public long NewBytes;

		public long NewEstKb;

		public long FreeKb;

		public bool OnSd;

		public long MinFreeKb;

		public List<DeviceVideoFile> Files = new List<DeviceVideoFile>();
	}
}
