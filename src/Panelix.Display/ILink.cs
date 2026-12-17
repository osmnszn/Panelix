using System;

namespace Panelix.Display
{
	public interface ILink : IDisposable
	{
		void Write(byte[] data, int offset, int count);

		int Read(byte[] buf, int offset, int count, int timeoutMs);

		void DiscardIn();
	}
}
