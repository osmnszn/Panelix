using System;
using System.IO.Ports;

namespace Panelix.Display
{
	public sealed class SerialLink : ILink, IDisposable
	{
		private SerialPort _port;

		public SerialLink(string portName)
		{
			_port = new SerialPort(portName, 115200, Parity.None, 8, StopBits.One);
			_port.Handshake = Handshake.RequestToSend;
			_port.DtrEnable = true;
			_port.ReadTimeout = 1000;
			_port.WriteTimeout = 10000;
			_port.ReadBufferSize = 65536;
			_port.WriteBufferSize = 2097152;
			_port.Open();
		}

		public void Write(byte[] data, int offset, int count)
		{
			_port.Write(data, offset, count);
		}

		public int Read(byte[] buf, int offset, int count, int timeoutMs)
		{
			_port.ReadTimeout = Math.Max(1, timeoutMs);
			return _port.Read(buf, offset, count);
		}

		public void DiscardIn()
		{
			_port.DiscardInBuffer();
		}

		public void Dispose()
		{
			try
			{
				if (_port != null && _port.IsOpen)
				{
					_port.Close();
				}
			}
			catch (Exception __e1)
			{
				Log.Debug("SerialLink:47", __e1);
			}
			try
			{
				if (_port != null)
				{
					_port.Dispose();
				}
			}
			catch (Exception __e2)
			{
				Log.Debug("SerialLink:57", __e2);
			}
			_port = null;
		}
	}
}
