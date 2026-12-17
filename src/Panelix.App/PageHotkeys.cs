using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Panelix.Theming;

namespace Panelix.App
{
	/// <summary>Sayfali temalar icin genel klavye kisayollari: Ctrl+Alt+Sag = sonraki sayfa, Ctrl+Alt+Sol = onceki sayfa.
	/// Gizli bir ileti penceresi uzerinden RegisterHotKey kullanir; program tepsideyken ve oyun acikken de calisir.</summary>
	internal sealed class PageHotkeys : NativeWindow, IDisposable
	{
		[DllImport("user32.dll", SetLastError = true)]
		private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

		[DllImport("user32.dll")]
		private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

		private const int WM_HOTKEY = 0x0312;
		private const uint MOD_ALT = 1u, MOD_CONTROL = 2u, MOD_NOREPEAT = 0x4000u;
		private const uint VK_LEFT = 0x25, VK_RIGHT = 0x27;
		private const int IdNext = 0x5101, IdPrev = 0x5102;

		/// <summary>Sayfa degisince cagrilir (ekrani hemen yenilemek icin).</summary>
		public Action Changed;

		public PageHotkeys()
		{
			try
			{
				CreateHandle(new CreateParams { Caption = "PanelixSayfaKisayol" });   // gorunmez pencere (yalnizca kisayol iletileri)
				bool a = RegisterHotKey(Handle, IdNext, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, VK_RIGHT);
				bool b = RegisterHotKey(Handle, IdPrev, MOD_CONTROL | MOD_ALT | MOD_NOREPEAT, VK_LEFT);
				Log.Write("Sayfa kisayollari (Ctrl+Alt+Sag/Sol): " + ((a && b) ? "kaydedildi" : ("kaydedilemedi, hata " + Marshal.GetLastWin32Error())));
			}
			catch (Exception ex)
			{
				Log.Write("Sayfa kisayollari kurulamadi: " + ex.Message);
			}
		}

		protected override void WndProc(ref Message m)
		{
			if (m.Msg == WM_HOTKEY)
			{
				int id = m.WParam.ToInt32();
				if (id == IdNext || id == IdPrev)
				{
					Renderer.StepPage(id == IdNext ? 1 : -1);
					try { Changed?.Invoke(); } catch { }
					return;
				}
			}
			base.WndProc(ref m);
		}

		public void Dispose()
		{
			if (Handle != IntPtr.Zero)
			{
				UnregisterHotKey(Handle, IdNext);
				UnregisterHotKey(Handle, IdPrev);
				DestroyHandle();
			}
		}
	}
}
