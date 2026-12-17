using System;
using System.Collections.Generic;

namespace Panelix.Display
{
	public sealed class StorageSnapshot
	{
		public DeviceStorage.StorageInfo Info;

		public List<DeviceFileEntry> Files = new List<DeviceFileEntry>();

		public DateTime At;

		public string Error;

		public long FilesBytes(bool sd)
		{
			long num = 0L;
			foreach (DeviceFileEntry file in Files)
			{
				if (file.OnSd == sd && file.Size > 0)
				{
					num += file.Size;
				}
			}
			return num;
		}
	}
}
