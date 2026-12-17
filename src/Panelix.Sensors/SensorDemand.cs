using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Panelix.Theming;

namespace Panelix.Sensors
{
	/// <summary>
	/// O an hangi sensor anahtarlarina gercekten ihtiyac var (ekrandaki tema, videonun ustundeki katman,
	/// RivaTuner'a paylasilanlar). Pencere aciksa ya da paylasim "hepsi" ise All = true: her sey okunur.
	/// Amac: tepside dururken yalnizca kullanilan donanimi ve servisleri calistirmak (R02, R13, R14, R44).
	/// </summary>
	public sealed class SensorDemand
	{
		public bool All;

		public readonly HashSet<string> Keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		public bool Spectrum;

		public static readonly SensorDemand Everything = new SensorDemand { All = true, Spectrum = true };

		private static readonly Regex KeyToken = new Regex("(?<![A-Za-z0-9_])(lhm:/[A-Za-z0-9_/.\\-]+|[a-z]{2,8}\\.[a-z0-9_.]+)", RegexOptions.Compiled);

		/// <summary>Temanin JSON'undaki anahtar benzeri her seyi toplar (Key, Key2, ShowIf, metin sablonlari).</summary>
		public void AddTheme(Theme t)
		{
			if (t == null || t.Widgets == null)
			{
				return;
			}
			string json;
			try
			{
				json = new JavaScriptSerializer { MaxJsonLength = 16777216 }.Serialize(t.Widgets);
			}
			catch
			{
				All = true;
				return;
			}
			foreach (Match m in KeyToken.Matches(json))
			{
				Keys.Add(m.Value.TrimEnd('.'));
			}
			foreach (Widget w in t.Widgets)
			{
				if (w == null)
				{
					continue;
				}
				string type = w.Type ?? string.Empty;
				if (type == "spectrum")
				{
					Spectrum = true;
					Keys.Add("music.spectrum");
				}
				else if (type == "cover")
				{
					Keys.Add("music.cover");
				}
				else if (type == "weather")
				{
					Keys.Add("weather.code");
				}
			}
		}

		public bool Has(string prefix)
		{
			if (All)
			{
				return true;
			}
			foreach (string k in Keys)
			{
				if (k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}
			return false;
		}

		public bool Music => All || Has("music.");

		public bool Weather => All || Has("weather.");

		public bool Ping => All || Has("net.ping") || Has("net.online");
	}
}
