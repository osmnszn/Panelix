using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Panelix.App;

namespace Panelix.Display
{
	// DisplayService: video ustu sensor katmani (0xCA/0xCC), tempo uyarlama (R18: tek dosya bolundu; davranis ayni)
	public partial class DisplayService
	{
		private void PushOverlay(RevCDevice dev)
		{
			AppConfig appConfig = _config();
			if ((appConfig.VideoPriority ?? "katman") != "katman")
			{
				OverlayStatus = "Kapalı.";
				return;
			}
			if (OverlaySuspended)
			{
				OverlayStatus = "Güvenlik için birkaç dakika durduruldu: ekran katman gönderilirken yanıt vermeyi kesti.";
				_lastOverlay = null;
				return;
			}
			if (RenderOverlay == null || _playingRemote == null)
			{
				OverlayStatus = "Beklemede: katman yalnızca video ekranın kendi oynatıcısında oynarken gönderilir.";
				return;
			}
			bool overlayIsFast = OverlayIsFast;
			if (!overlayIsFast)
			{
				OverlayRate = 0.0;
			}
			if ((!overlayIsFast) ? ((DateTime.Now - _lastOverlayAt).TotalMilliseconds < (double)Math.Max(1000, appConfig.RefreshMs)) : (_ovClock.Elapsed.TotalMilliseconds - _ovLastStart < (double)(_ovInterval - 1)))
			{
				return;
			}
			double totalMilliseconds = _ovClock.Elapsed.TotalMilliseconds;
			if (overlayIsFast)
			{
				if (_ovLastStart > 0.0)
				{
					_ovPeriods.Add(totalMilliseconds - _ovLastStart);
				}
				_ovLastStart = totalMilliseconds;
			}
			// R03: eski 5 dakikalik tam yeniden gonderim kaldirildi (her seferinde 5-10 sn takilma yapiyordu).
			// Yerine hafif denetim: ekran "needReSend" derse (asagida) ya da kare sayaci 15 sn ilerlemezse katman bastan kurulur.
			bool stalled = _lastOverlay != null && _rcLast >= 0 && _rcChangedAt > 0.0 && _ovClock.Elapsed.TotalMilliseconds - _rcChangedAt > 15000.0 && (DateTime.UtcNow - _stallRedrawAt).TotalMinutes >= 2.0;
			if (stalled)
			{
				_stallRedrawAt = DateTime.UtcNow;
			}
			if (_lastOverlay != null && ((!overlayIsFast && appConfig.RefreshMs != _overlayRefreshMs) || stalled || _overlayRedraw))
			{
				Log.Write("Katman bastan kuruluyor (" + (_overlayRedraw ? "tam yenile" : (stalled ? "ekranin kare sayaci 15 sn ilerlemedi" : "guncelleme araligi degisti")) + ")");
				_lastOverlay = null;
				_rcChangedAt = 0.0;
			}
			double totalMilliseconds2 = _ovClock.Elapsed.TotalMilliseconds;
			Bitmap bitmap;
			try
			{
				bitmap = RenderOverlay();
			}
			catch (Exception ex)
			{
				Log.Write("Katman cizilemedi: " + ex.Message);
				return;
			}
			if (bitmap == null)
			{
				OverlayStatus = "Videonun üstünde gösterilecek sensör öğesi yok.";
				return;
			}
			using (bitmap)
			{
				Bitmap bitmap2 = ToPhysicalBitmap(bitmap, _orientation());
				try
				{
					// Iki tampon donusumlu: biri onceki kare (_lastOverlay, fark icin), digeri yeni kare
					bool useB = object.ReferenceEquals(_ovBufA, _lastOverlay);
					int[] spare = useB ? _ovBufB : _ovBufA;
					int[] array = RevCProtocol.ToArgb(bitmap2, spare);
					if (!object.ReferenceEquals(array, spare))
					{
						if (useB)
						{
							_ovBufB = array;
						}
						else
						{
							_ovBufA = array;
						}
					}
					if (overlayIsFast && KeyBlackOn() && OverlayOnCarrier)
					{
						OverlayCodec.KeyBlack(array, _lastOverlay, bitmap2.Width, 64);
					}
					if (overlayIsFast && _ovVisCount++ % 50 == 0)
					{
						OverlayCodec.MaskStats(array, out var visible, out var _);
						_ovVisiblePct = 100.0 * (double)visible / (double)array.Length;
					}
					_lastOverlayAt = DateTime.Now;
					if (_lastOverlay == null)
					{
						string text = dev.SendOverlayFull(array);
						Log.Write("Katman baslatildi (" + dev.LastOverlayInfo + "), ekran yaniti: " + text);
						_lastOverlay = array;
						_overlayRefreshMs = appConfig.RefreshMs;
						LastFullAt = DateTime.Now;
						_overlayRedraw = false;
						_ovInterval = 80;
						_ovSent = 0;
						_ovSentMs = 0.0;
						_ovRenderMs = 0.0;
						_ovPx = 0.0;
						_ovKB = 0.0;
						_ovBad = 0;
						_ovCosts.Clear();
						_ovPeriods.Clear();
						_ovLastStart = 0.0;
						_ovStatAt = DateTime.UtcNow;
						// Kare sayaci denetimi yeni katmanla sifirdan baslar: eski oturumun (ekran kapali, yeniden baglanti,
						// yukleme) zamani "15 sn ilerlemedi" sayilip 6-12 sn'lik gereksiz ikinci tam gonderime yol aciyordu
						_rcChangedAt = _ovClock.Elapsed.TotalMilliseconds;
						_rcSeen = -1L;
						OverlayStatus = "Sensör katmanı ekrana gönderildi (" + DateTime.Now.ToString("HH:mm:ss") + ").";
						return;
					}
					int[] lastOverlay = _lastOverlay;
					double renderMs = _ovClock.Elapsed.TotalMilliseconds - totalMilliseconds2;
					bool flag = overlayIsFast && CountChanges(lastOverlay, array, 40000) > 40000;
					Stopwatch stopwatch = Stopwatch.StartNew();
					double totalMilliseconds3 = _ovClock.Elapsed.TotalMilliseconds;
					bool flag2 = !overlayIsFast || flag || totalMilliseconds3 - _ovLastQuery >= 250.0;
					if (flag2)
					{
						_ovLastQuery = totalMilliseconds3;
					}
					// R53 maskeyi yalnizca degisince gonderme 03.12'de cihazda denendi: muzik temasinda maske hemen
					// her karede degistigi icin kazanc yoktu, maskesiz karelerde titreme goruldu. Maske her karede gider.
					string text2 = dev.SendOverlay(lastOverlay, array, withMask: true, flag2);
					if (flag2 && text2 != null)
					{
						NoteRenderCount(text2);
					}
					if (flag)
					{
						Log.Write($"Katman: buyuk degisim tek seferde gonderildi ({dev.LastOverlayChanged} px, {dev.LastOverlayKB:0} KB, {stopwatch.ElapsedMilliseconds} ms)");
						_ovInterval = 80;
						_ovCosts.Clear();
						_ovPenaltyUntil = 0.0;
						_ovLastStart = _ovClock.Elapsed.TotalMilliseconds;
					}
					else if (overlayIsFast)
					{
						AdaptOverlay(stopwatch.ElapsedMilliseconds, text2, renderMs, dev.LastOverlayChanged, dev.LastOverlayKB);
					}
					if (text2 == null)
					{
						Log.Write("Katman kodlanamadi (cok fazla degisen piksel); sonraki turda bastan gonderilecek.");
						_lastOverlay = null;
						return;
					}
					if ((!overlayIsFast && _overlayLogs++ < 20) || text2.Length == 0)
					{
						Log.Write("Katman gonderildi (" + dev.LastOverlayInfo + "), ekran yaniti: " + ((text2.Length != 0) ? text2 : "(yok)"));
					}
					if (text2.Length == 0)
					{
						Thread.Sleep(1500);
						dev.WriteRaw(RevCProtocol.QueryStatusMessage());
						byte[] array2 = dev.ReadRaw(1024, 1500, 80);
						Log.Write("Katman sonrasi durum sorgusu: " + ((array2.Length != 0) ? Encoding.ASCII.GetString(array2).Trim(default(char)) : "(yanit yok)"));
					}
					if (text2.IndexOf("needReSend:1", StringComparison.OrdinalIgnoreCase) >= 0)
					{
						_lastOverlay = null;
						OverlayStatus = "Ekran katmanı yeniden istedi; tamamı tekrar gönderilecek.";
					}
					else
					{
						_lastOverlay = array;
						OverlayStatus = "Sensörler videonun üstüne gönderiliyor (son: " + DateTime.Now.ToString("HH:mm:ss") + ").";
					}
				}
				finally
				{
					if (!object.ReferenceEquals(bitmap2, bitmap))
					{
						bitmap2.Dispose();
					}
				}
			}
		}

		private static int CountChanges(int[] prev, int[] cur, int stopAfter)
		{
			int num = 0;
			for (int i = 0; i < cur.Length; i++)
			{
				if (cur[i] != prev[i] && ++num > stopAfter)
				{
					break;
				}
			}
			return num;
		}

		private bool KeyBlackOn()
		{
			bool flag = true;
			try
			{
				flag = _config().BlackTransparent;
			}
			catch (Exception __e25)
			{
				Log.Debug("DisplayService:2214", __e25);
			}
			if (_kbKnown && flag != _kbLast)
			{
				Log.Write("Siyah alanlari saydam gonderme: " + ((!flag) ? "kapali" : "acik"));
				_overlayRedraw = true;
			}
			_kbLast = flag;
			_kbKnown = true;
			return flag;
		}

		private void NoteRenderCount(string resp)
		{
			Match match = Regex.Match(resp, "renderCnt:(\\d+)");
			if (!match.Success || !long.TryParse(match.Groups[1].Value, out var result))
			{
				return;
			}
			double totalMilliseconds = _ovClock.Elapsed.TotalMilliseconds;
			if (result != _rcSeen || _rcChangedAt <= 0.0)
			{
				_rcSeen = result;
				_rcChangedAt = totalMilliseconds;
			}
			if (_rcLast >= 0 && result > _rcLast && totalMilliseconds - _rcAt >= 900.0 && totalMilliseconds - _rcAt < 10000.0)
			{
				double num = (double)(result - _rcLast) * 1000.0 / (totalMilliseconds - _rcAt);
				if (num >= 5.0 && num <= 70.0)
				{
					_devRate = _devRate * 0.7 + num * 0.3;
				}
				_ovMinInterval = (int)Math.Max(30.0, Math.Min(70.0, 1000.0 / (_devRate * 1.15)));
			}
			if (_rcLast < 0 || result < _rcLast || totalMilliseconds - _rcAt >= 900.0)
			{
				_rcLast = result;
				_rcAt = totalMilliseconds;
			}
		}

		private static double Pct(List<double> v, double p)
		{
			if (v.Count == 0)
			{
				return 0.0;
			}
			double[] array = v.ToArray();
			Array.Sort(array);
			return array[Math.Min(array.Length - 1, (int)((double)array.Length * p))];
		}

		private void AdaptOverlay(long ms, string resp, double renderMs, int changedPx, double kb)
		{
			bool flag = resp == null || resp.Length == 0 || resp.IndexOf("needReSend:1", StringComparison.OrdinalIgnoreCase) >= 0 || ms > 400;
			double totalMilliseconds = _ovClock.Elapsed.TotalMilliseconds;
			_ovCosts.Add((double)ms + renderMs);
			if (_ovCosts.Count > 40)
			{
				_ovCosts.RemoveAt(0);
			}
			if (flag)
			{
				_ovBad++;
				_ovPenaltyUntil = totalMilliseconds + 3000.0;
				_ovInterval = Math.Min(600, (int)((double)_ovInterval * 1.3) + 10);
			}
			else if (totalMilliseconds >= _ovPenaltyUntil && _ovCosts.Count >= 5)
			{
				int val = (int)Math.Round((Pct(_ovCosts, 0.8) + 10.0) / 5.0) * 5;
				val = Math.Max(_ovMinInterval, Math.Min(600, val));
				if (val >= _ovInterval + 10 || val <= _ovInterval - 3)
				{
					_ovInterval = val;
				}
			}
			_ovSent++;
			_ovSentMs += ms;
			_ovRenderMs += renderMs;
			_ovPx += changedPx;
			_ovKB += kb;
			DateTime utcNow = DateTime.UtcNow;
			double totalSeconds = (utcNow - _ovStatAt).TotalSeconds;
			if (totalSeconds >= 10.0)
			{
				OverlayRate = (double)_ovSent / totalSeconds;
				int num = Math.Max(1, _ovSent);
				if ((utcNow - _ovLogAt).TotalSeconds >= 60.0 || _ovBad > 0 || OverlayRate < 10.0)
				{
					_ovLogAt = utcNow;
					Log.Write(string.Format(CultureInfo.InvariantCulture, "Hizli katman: {0:0.0} guncelleme/sn, gonderim ortalama {1:0} ms, cizim {2:0} ms, degisen {3:0} px ({4:0.0} KB), kare araligi ort {5:0} / %90 {6:0} ms, hedef {7} ms, ekranin cizim hizi {9:0.0}/sn, katmanin gorunur kismi %{10:0}{8}", OverlayRate, _ovSentMs / (double)num, _ovRenderMs / (double)num, _ovPx / (double)num, _ovKB / (double)num, (_ovPeriods.Count <= 0) ? 0.0 : _ovPeriods.Average(), Pct(_ovPeriods, 0.9), _ovInterval, (_ovBad <= 0) ? string.Empty : (", ekran " + _ovBad + " kez zorlandi"), _devRate, _ovVisiblePct));
				}
				_ovSent = 0;
				_ovSentMs = 0.0;
				_ovRenderMs = 0.0;
				_ovPx = 0.0;
				_ovKB = 0.0;
				_ovBad = 0;
				_ovPeriods.Clear();
				_ovStatAt = utcNow;
			}
		}

		public static Bitmap ToPhysicalBitmap(Bitmap logical, Orientation o)
		{
			Bitmap bitmap = new Bitmap(logical);
			switch (o)
			{
			case Orientation.Dikey:
				bitmap.RotateFlip(RotateFlipType.Rotate270FlipNone);
				break;
			case Orientation.DikeyTers:
				bitmap.RotateFlip(RotateFlipType.Rotate270FlipXY);
				break;
			case Orientation.YatayTers:
				bitmap.RotateFlip(RotateFlipType.Rotate180FlipNone);
				break;
			}
			if (bitmap.Width == 800 && bitmap.Height == 480)
			{
				return bitmap;
			}
			Bitmap bitmap2 = new Bitmap(800, 480, PixelFormat.Format32bppArgb);
			using (Graphics graphics = Graphics.FromImage(bitmap2))
			{
				graphics.DrawImage(bitmap, 0, 0, bitmap2.Width, bitmap2.Height);
			}
			bitmap.Dispose();
			return bitmap2;
		}
	}
}
