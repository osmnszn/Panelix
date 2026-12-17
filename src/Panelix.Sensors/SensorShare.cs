using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace Panelix.Sensors
{
	public sealed class SensorShare : IDisposable
	{
		private struct SECURITY_ATTRIBUTES
		{
			public int nLength;

			public IntPtr lpSecurityDescriptor;

			public int bInheritHandle;
		}

		public const string MapName = "AIDA64_SensorValues";

		private const int Size = 1048576;

		private IntPtr _map = IntPtr.Zero;

		private IntPtr _view = IntPtr.Zero;

		private DateTime _retryAt = DateTime.MinValue;

		private bool _loggedBusy;

		private readonly byte[] _buf = new byte[1048576];

		private static readonly string[,] Aliases = new string[18, 2]
		{
			{ "TCPU", "cpu.temp" },
			{ "TCPUPKG", "cpu.temp" },
			{ "SCPUCLK", "cpu.clock" },
			{ "SCPUUTI", "cpu.load" },
			{ "PCPUPKG", "cpu.power" },
			{ "VCPU", "cpu.voltage" },
			{ "FCPU", "cpu.fan" },
			{ "TGPU1", "gpu.temp" },
			{ "TGPU1HOT", "gpu.hotspot" },
			{ "TGPU1MEM", "gpu.memtemp" },
			{ "SGPU1CLK", "gpu.clock" },
			{ "SGPU1MEMCLK", "gpu.memclock" },
			{ "SGPU1UTI", "gpu.load" },
			{ "PGPU1", "gpu.power" },
			{ "VGPU1", "gpu.voltage" },
			{ "FGPU1", "gpu.fan" },
			{ "SMEMUTI", "ram.load" },
			{ "SVMEMUSAGE", "gpu.vram.load" }
		};

		private static readonly string[,] MbAliases = new string[3, 2]
		{
			{ "SUSEDMEM", "ram.used" },
			{ "SFREEMEM", "ram.free" },
			{ "SGPU1USEDDEMEM", "gpu.vram.used" }
		};

		public bool Active => _view != IntPtr.Zero;

		private static bool IsWindows => Environment.OSVersion.Platform == PlatformID.Win32NT;

		/// <summary>
		/// Yalnizca kullanicinin Sensorler sayfasinda sag tikla sectigi sensorler paylasilir; secim yoksa hicbiri.
		/// only == null her seyi paylasir (yalnizca eski cagiranlar icin).
		/// </summary>
		public void Publish(Snapshot snap, ICollection<string> only = null)
		{
			if (IsWindows && snap != null && (Active || Open()))
			{
				int length = Build(snap, (only != null) ? new HashSet<string>(only, StringComparer.OrdinalIgnoreCase) : null);
				Marshal.Copy(_buf, 0, _view, length);
			}
		}

		private bool Open()
		{
			if (DateTime.UtcNow < _retryAt)
			{
				return false;
			}
			_retryAt = DateTime.UtcNow.AddSeconds(30.0);
			IntPtr sd = IntPtr.Zero;
			try
			{
				ConvertStringSecurityDescriptorToSecurityDescriptorW("D:(A;;GA;;;WD)(A;;GA;;;AN)S:(ML;;NW;;;LW)", 1u, out sd, IntPtr.Zero);
				SECURITY_ATTRIBUTES sECURITY_ATTRIBUTES = default(SECURITY_ATTRIBUTES);
				sECURITY_ATTRIBUTES.nLength = Marshal.SizeOf(typeof(SECURITY_ATTRIBUTES));
				sECURITY_ATTRIBUTES.lpSecurityDescriptor = sd;
				SECURITY_ATTRIBUTES sa = sECURITY_ATTRIBUTES;
				IntPtr intPtr = CreateFileMappingW(new IntPtr(-1), ref sa, 4u, 0u, 1048576u, "AIDA64_SensorValues");
				int lastWin32Error = Marshal.GetLastWin32Error();
				if (intPtr == IntPtr.Zero)
				{
					Log.Write("Sensor paylasimi acilamadi: hata " + lastWin32Error);
					return false;
				}
				if (lastWin32Error == 183)
				{
					CloseHandle(intPtr);
					if (!_loggedBusy)
					{
						_loggedBusy = true;
						Log.Write("Sensor paylasimi: AIDA64 bellegi baska bir programda (AIDA64 acik olabilir); Panelix yazmiyor.");
					}
					return false;
				}
				IntPtr intPtr2 = MapViewOfFile(intPtr, 2u, 0u, 0u, UIntPtr.Zero);
				if (intPtr2 == IntPtr.Zero)
				{
					CloseHandle(intPtr);
					return false;
				}
				_map = intPtr;
				_view = intPtr2;
				_loggedBusy = false;
				Log.Write("Sensor paylasimi acildi (RivaTuner Overlay Editor: AIDA veri kaynagi).");
				return true;
			}
			catch (Exception ex)
			{
				Log.Write("Sensor paylasimi: " + ex.Message);
				return false;
			}
			finally
			{
				if (sd != IntPtr.Zero)
				{
					LocalFree(sd);
				}
			}
		}

		private int Build(Snapshot snap, HashSet<string> only)
		{
			StringBuilder stringBuilder = new StringBuilder(65536);
			HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			for (int i = 0; i < Aliases.GetLength(0); i++)
			{
				if (only == null || only.Contains(Aliases[i, 1]))
				{
					Add(stringBuilder, seen, Aliases[i, 0], snap.Get(Aliases[i, 1]), 1.0, AliasLabel(snap, Aliases[i, 1], string.Empty));
				}
			}
			for (int j = 0; j < MbAliases.GetLength(0); j++)
			{
				if (only == null || only.Contains(MbAliases[j, 1]))
				{
					Add(stringBuilder, seen, MbAliases[j, 0], snap.Get(MbAliases[j, 1]), 1024.0, AliasLabel(snap, MbAliases[j, 1], " MB"));
				}
			}
			foreach (Reading value in snap.Readings.Values)
			{
				if (only != null && !only.Contains(value.Key))
				{
					continue;
				}
				if (!value.Key.StartsWith("lhm:", StringComparison.OrdinalIgnoreCase))
				{
					Add(stringBuilder, seen, value.Key, value, 1.0, (value.Group ?? string.Empty) + " " + (value.Label ?? string.Empty));
				}
			}
			foreach (Reading value2 in snap.Readings.Values)
			{
				if (only != null && !only.Contains(value2.Key))
				{
					continue;
				}
				if (value2.Key.StartsWith("lhm:", StringComparison.OrdinalIgnoreCase))
				{
					Add(stringBuilder, seen, value2.Key, value2, 1.0, (value2.Hw ?? string.Empty) + ": " + (value2.Name ?? value2.Label));
				}
			}
			int bytes = Encoding.ASCII.GetBytes(stringBuilder.ToString(), 0, Math.Min(stringBuilder.Length, 1048575), _buf, 0);
			_buf[bytes] = 0;
			return bytes + 1;
		}

		private static string AliasLabel(Snapshot snap, string key, string suffix)
		{
			Reading reading = snap.Get(key);
			return (reading != null) ? ((reading.Group ?? string.Empty) + " " + (reading.Label ?? string.Empty) + suffix + " (AIDA64)") : key;
		}

		private static void Add(StringBuilder sb, HashSet<string> seen, string id, Reading r, double scale, string label)
		{
			if (r == null || !r.Value.HasValue || r.Text != null || !seen.Add(id))
			{
				return;
			}
			double num = r.Value.Value;
			string text = r.Unit ?? string.Empty;
			if (text == "°F")
			{
				num = (num - 32.0) * 5.0 / 9.0;
				text = "°C";
			}
			num *= scale;
			if (double.IsNaN(num) || double.IsInfinity(num))
			{
				return;
			}
			object obj;
			switch (text)
			{
			case "°C":
				obj = "temp";
				break;
			case "RPM":
				obj = "fan";
				break;
			case "V":
				obj = "volt";
				break;
			case "W":
				obj = "pwr";
				break;
			case "A":
				obj = "curr";
				break;
			case "%":
				if (r.SType == "Control")
				{
					obj = "duty";
					break;
				}
				goto default;
			default:
				obj = "sys";
				break;
			}
			string value = (string)obj;
			sb.Append('<').Append(value).Append("><id>")
				.Append(Esc(id))
				.Append("</id><label>")
				.Append(Esc(label ?? id))
				.Append("</label><value>")
				.Append(num.ToString((!(Math.Abs(num) >= 100.0)) ? "0.###" : "0.#", CultureInfo.InvariantCulture))
				.Append("</value></")
				.Append(value)
				.Append('>');
		}

		private static string Esc(string s)
		{
			StringBuilder stringBuilder = new StringBuilder(s.Length);
			string text = s.Normalize(NormalizationForm.FormD);
			foreach (char c in text)
			{
				char c2 = c;
				if (CharUnicodeInfo.GetUnicodeCategory(c2) == UnicodeCategory.NonSpacingMark)
				{
					continue;
				}
				switch (c2)
				{
				case 'ı':
					c2 = 'i';
					break;
				case 'İ':
					c2 = 'I';
					break;
				}
				if (c2 == '<')
				{
					stringBuilder.Append("&lt;");
					continue;
				}
				if (c2 == '>')
				{
					stringBuilder.Append("&gt;");
					continue;
				}
				switch (c2)
				{
				case '&':
					stringBuilder.Append("&amp;");
					continue;
				case ' ':
				case '!':
				case '"':
				case '#':
				case '$':
				case '%':
				case '\'':
				case '(':
				case ')':
				case '*':
				case '+':
				case ',':
				case '-':
				case '.':
				case '/':
				case '0':
				case '1':
				case '2':
				case '3':
				case '4':
				case '5':
				case '6':
				case '7':
				case '8':
				case '9':
				case ':':
				case ';':
				case '<':
				case '=':
				case '>':
				case '?':
				case '@':
				case 'A':
				case 'B':
				case 'C':
				case 'D':
				case 'E':
				case 'F':
				case 'G':
				case 'H':
				case 'I':
				case 'J':
				case 'K':
				case 'L':
				case 'M':
				case 'N':
				case 'O':
				case 'P':
				case 'Q':
				case 'R':
				case 'S':
				case 'T':
				case 'U':
				case 'V':
				case 'W':
				case 'X':
				case 'Y':
				case 'Z':
				case '[':
				case '\\':
				case ']':
				case '^':
				case '_':
				case '`':
				case 'a':
				case 'b':
				case 'c':
				case 'd':
				case 'e':
				case 'f':
				case 'g':
				case 'h':
				case 'i':
				case 'j':
				case 'k':
				case 'l':
				case 'm':
				case 'n':
				case 'o':
				case 'p':
				case 'q':
				case 'r':
				case 's':
				case 't':
				case 'u':
				case 'v':
				case 'w':
				case 'x':
				case 'y':
				case 'z':
				case '{':
				case '|':
				case '}':
				case '~':
					stringBuilder.Append(c2);
					continue;
				}
				if (c2 != '°')
				{
					stringBuilder.Append('?');
				}
			}
			return stringBuilder.ToString();
		}

		public void Dispose()
		{
			try
			{
				if (_view != IntPtr.Zero)
				{
					UnmapViewOfFile(_view);
				}
				if (_map != IntPtr.Zero)
				{
					CloseHandle(_map);
				}
			}
			catch (Exception __e1)
			{
				Log.Debug("SensorShare:398", __e1);
			}
			_view = (_map = IntPtr.Zero);
		}

		[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		private static extern IntPtr CreateFileMappingW(IntPtr hFile, ref SECURITY_ATTRIBUTES sa, uint protect, uint maxHigh, uint maxLow, string name);

		[DllImport("kernel32.dll", SetLastError = true)]
		private static extern IntPtr MapViewOfFile(IntPtr map, uint access, uint offHigh, uint offLow, UIntPtr bytes);

		[DllImport("kernel32.dll")]
		private static extern bool UnmapViewOfFile(IntPtr view);

		[DllImport("kernel32.dll")]
		private static extern bool CloseHandle(IntPtr h);

		[DllImport("kernel32.dll")]
		private static extern IntPtr LocalFree(IntPtr h);

		[DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		private static extern bool ConvertStringSecurityDescriptorToSecurityDescriptorW(string sddl, uint rev, out IntPtr sd, IntPtr size);
	}
}
