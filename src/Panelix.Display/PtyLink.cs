using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;

namespace Panelix.Display
{
	public sealed class PtyLink : ILink, IDisposable
	{
		private readonly FileStream _fs;

		private readonly BlockingCollection<byte[]> _incoming = new BlockingCollection<byte[]>();

		private byte[] _pending;

		private int _pendingOff;

		private readonly Thread _reader;

		private volatile bool _closed;

		public PtyLink(string path)
		{
			_fs = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite, 1, useAsync: false);
			_reader = new Thread((ThreadStart)delegate
			{
				byte[] array = new byte[65536];
				try
				{
					while (!_closed)
					{
						int num = _fs.Read(array, 0, array.Length);
						if (num <= 0)
						{
							break;
						}
						byte[] array2 = new byte[num];
						Buffer.BlockCopy(array, 0, array2, 0, num);
						_incoming.Add(array2);
					}
				}
				catch (Exception __e1)
				{
					Log.Debug("PtyLink:42", __e1);
				}
			})
			{
				IsBackground = true
			};
			_reader.Start();
		}

		public void Write(byte[] data, int offset, int count)
		{
			_fs.Write(data, offset, count);
			_fs.Flush();
		}

		public int Read(byte[] buf, int offset, int count, int timeoutMs)
		{
			if (_pending == null)
			{
				if (!_incoming.TryTake(out var item, timeoutMs))
				{
					throw new TimeoutException();
				}
				_pending = item;
				_pendingOff = 0;
			}
			int num = Math.Min(count, _pending.Length - _pendingOff);
			Buffer.BlockCopy(_pending, _pendingOff, buf, offset, num);
			_pendingOff += num;
			if (_pendingOff >= _pending.Length)
			{
				_pending = null;
			}
			return num;
		}

		public void DiscardIn()
		{
			_pending = null;
			byte[] item;
			while (_incoming.TryTake(out item))
			{
			}
		}

		public void Dispose()
		{
			_closed = true;
			try
			{
				_fs.Dispose();
			}
			catch (Exception __e2)
			{
				Log.Debug("PtyLink:95", __e2);
			}
		}
	}
}
