using System;

namespace Panelix.Display
{
	public sealed class UploadCancelledException : Exception
	{
		public readonly string Remote;

		public UploadCancelledException(string remote)
			: base("Yükleme iptal edildi.")
		{
			Remote = remote;
		}
	}
}
