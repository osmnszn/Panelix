using System;

namespace Panelix.Display
{
	public static class DeviceSpaceModel
	{
		public static long EstimateKb(long fileBytes)
		{
			return (long)Math.Ceiling((double)fileBytes / 1024.0 * 1.04) + 8;
		}
	}
}
