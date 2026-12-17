using System;
using System.Net;

namespace Panelix
{
	/// <summary>
	/// Programin internete cikan tek kapisi. NetworkEnabled kapaliysa hicbir istek yapilmaz;
	/// her istekte zaman asimi 8 sn (varsayilan 100 sn idi, ag yokken is parcaciklari uzun sure takiliyordu) (R14, R16).
	/// </summary>
	public static class Net
	{
		public static Func<bool> Enabled = () => true;

		public static bool Allowed
		{
			get
			{
				try
				{
					return Enabled();
				}
				catch
				{
					return true;
				}
			}
		}

		public static WebClient Client(int timeoutMs = 8000)
		{
			return new TimedWebClient(timeoutMs);
		}

		private sealed class TimedWebClient : WebClient
		{
			private readonly int _timeout;

			public TimedWebClient(int timeoutMs)
			{
				_timeout = timeoutMs;
			}

			protected override WebRequest GetWebRequest(Uri address)
			{
				WebRequest req = base.GetWebRequest(address);
				if (req != null)
				{
					req.Timeout = _timeout;
					if (req is HttpWebRequest http)
					{
						http.ReadWriteTimeout = _timeout;
					}
				}
				return req;
			}
		}
	}
}
