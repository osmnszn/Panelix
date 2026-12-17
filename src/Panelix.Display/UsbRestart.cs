using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Panelix.Display
{
	public static class UsbRestart
	{
		private struct SP_DEVINFO_DATA
		{
			public int cbSize;

			public Guid ClassGuid;

			public int DevInst;

			public IntPtr Reserved;
		}

		private struct SP_CLASSINSTALL_HEADER
		{
			public int cbSize;

			public int InstallFunction;
		}

		private struct SP_PROPCHANGE_PARAMS
		{
			public SP_CLASSINSTALL_HEADER Header;

			public int StateChange;

			public int Scope;

			public int HwProfile;
		}

		private static readonly Guid PortsClass = new Guid("4d36e978-e325-11ce-bfc1-08002be10318");

		private const int DIGCF_PRESENT = 2;

		private const int SPDRP_FRIENDLYNAME = 12;

		private const int DIF_PROPERTYCHANGE = 18;

		private const int DICS_PROPCHANGE = 3;

		private const int DICS_FLAG_GLOBAL = 1;

		[DllImport("setupapi.dll", SetLastError = true)]
		private static extern IntPtr SetupDiGetClassDevs(ref Guid classGuid, IntPtr enumerator, IntPtr hwnd, int flags);

		[DllImport("setupapi.dll", SetLastError = true)]
		private static extern bool SetupDiEnumDeviceInfo(IntPtr set, int index, ref SP_DEVINFO_DATA data);

		[DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		private static extern bool SetupDiGetDeviceRegistryProperty(IntPtr set, ref SP_DEVINFO_DATA data, int prop, out int regType, byte[] buf, int size, out int required);

		[DllImport("setupapi.dll", SetLastError = true)]
		private static extern bool SetupDiSetClassInstallParams(IntPtr set, ref SP_DEVINFO_DATA data, ref SP_PROPCHANGE_PARAMS p, int size);

		[DllImport("setupapi.dll", SetLastError = true)]
		private static extern bool SetupDiCallClassInstaller(int func, IntPtr set, ref SP_DEVINFO_DATA data);

		[DllImport("setupapi.dll", SetLastError = true)]
		private static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);

		[DllImport("setupapi.dll", SetLastError = true)]
		private static extern IntPtr SetupDiCreateDeviceInfoList(IntPtr classGuid, IntPtr hwnd);

		[DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
		private static extern bool SetupDiOpenDeviceInfo(IntPtr set, string instanceId, IntPtr hwnd, int flags, ref SP_DEVINFO_DATA data);

		[DllImport("cfgmgr32.dll")]
		private static extern int CM_Get_Parent(out int parent, int devInst, int flags);

		[DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
		private static extern int CM_Get_Device_ID(int devInst, StringBuilder buf, int len, int flags);

		private static bool PropChange(IntPtr set, ref SP_DEVINFO_DATA d, out string err)
		{
			err = null;
			SP_PROPCHANGE_PARAMS p = default(SP_PROPCHANGE_PARAMS);
			p.Header.cbSize = Marshal.SizeOf(typeof(SP_CLASSINSTALL_HEADER));
			p.Header.InstallFunction = 18;
			p.StateChange = 3;
			p.Scope = 1;
			p.HwProfile = 0;
			if (!SetupDiSetClassInstallParams(set, ref d, ref p, Marshal.SizeOf(typeof(SP_PROPCHANGE_PARAMS))))
			{
				err = "parametre hatası " + Marshal.GetLastWin32Error();
				return false;
			}
			if (!SetupDiCallClassInstaller(18, set, ref d))
			{
				err = "hata " + Marshal.GetLastWin32Error();
				return false;
			}
			return true;
		}

		private static bool RestartParent(int devInst, out string info)
		{
			info = null;
			if (CM_Get_Parent(out var parent, devInst, 0) != 0)
			{
				info = "üst aygıt yok";
				return false;
			}
			StringBuilder stringBuilder = new StringBuilder(512);
			if (CM_Get_Device_ID(parent, stringBuilder, stringBuilder.Capacity, 0) != 0)
			{
				info = "üst aygıt kimliği okunamadı";
				return false;
			}
			string text = stringBuilder.ToString();
			if (!text.StartsWith("USB\\", StringComparison.OrdinalIgnoreCase) || text.IndexOf("ROOT_HUB", StringComparison.OrdinalIgnoreCase) >= 0 || text.IndexOf("VID_", StringComparison.OrdinalIgnoreCase) < 0)
			{
				info = "üst aygıt USB ekran değil: " + text;
				return false;
			}
			IntPtr intPtr = SetupDiCreateDeviceInfoList(IntPtr.Zero, IntPtr.Zero);
			if (intPtr == IntPtr.Zero || intPtr == new IntPtr(-1))
			{
				info = "liste oluşturulamadı";
				return false;
			}
			try
			{
				SP_DEVINFO_DATA sP_DEVINFO_DATA = default(SP_DEVINFO_DATA);
				sP_DEVINFO_DATA.cbSize = Marshal.SizeOf(typeof(SP_DEVINFO_DATA));
				SP_DEVINFO_DATA data = sP_DEVINFO_DATA;
				if (!SetupDiOpenDeviceInfo(intPtr, text, IntPtr.Zero, 0, ref data))
				{
					info = text + " açılamadı " + Marshal.GetLastWin32Error();
					return false;
				}
				string err;
				bool flag = PropChange(intPtr, ref data, out err);
				info = text + ((!flag) ? (": " + err) : string.Empty);
				return flag;
			}
			finally
			{
				SetupDiDestroyDeviceInfoList(intPtr);
			}
		}

		public static bool Restart(string comPort, out string info)
		{
			info = string.Empty;
			if (Environment.OSVersion.Platform != PlatformID.Win32NT)
			{
				info = "Windows değil";
				return false;
			}
			Guid classGuid = PortsClass;
			IntPtr intPtr = SetupDiGetClassDevs(ref classGuid, IntPtr.Zero, IntPtr.Zero, 2);
			if (intPtr == IntPtr.Zero || intPtr == new IntPtr(-1))
			{
				info = "aygıt listesi alınamadı";
				return false;
			}
			try
			{
				int num = 0;
				while (true)
				{
					SP_DEVINFO_DATA sP_DEVINFO_DATA = default(SP_DEVINFO_DATA);
					sP_DEVINFO_DATA.cbSize = Marshal.SizeOf(typeof(SP_DEVINFO_DATA));
					SP_DEVINFO_DATA data = sP_DEVINFO_DATA;
					if (!SetupDiEnumDeviceInfo(intPtr, num, ref data))
					{
						break;
					}
					byte[] array = new byte[1024];
					if (SetupDiGetDeviceRegistryProperty(intPtr, ref data, 12, out var _, array, array.Length, out var required))
					{
						string text = Encoding.Unicode.GetString(array, 0, Math.Max(0, Math.Min(required, array.Length))).TrimEnd(default(char));
						if (text.IndexOf("(" + comPort + ")", StringComparison.OrdinalIgnoreCase) >= 0)
						{
							if (RestartParent(data.DevInst, out var info2))
							{
								info = text + " / üst aygıt " + info2;
								return true;
							}
							string err;
							bool flag = PropChange(intPtr, ref data, out err);
							info = text + ((!flag) ? (": " + err) : string.Empty) + " (üst aygıt: " + info2 + ")";
							return flag;
						}
					}
					num++;
				}
				info = comPort + " aygıtı bulunamadı";
				return false;
			}
			catch (Exception ex)
			{
				info = ex.Message;
				return false;
			}
			finally
			{
				SetupDiDestroyDeviceInfoList(intPtr);
			}
		}
	}
}
