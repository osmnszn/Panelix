using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Panelix.Display;
using Panelix.Sensors;
using Panelix.Theming;
using Microsoft.Win32;

namespace Panelix.App
{
	// MainForm: Sensorler sayfasi ve RivaTuner paylasim secimi (R57: 5 700 satirlik tek dosya sayfalara bolundu; davranis ayni)
	public partial class MainForm
	{
		private Panel BuildDataPage()
		{
			Panel panel = new Panel();
			Header(panel, T("Sensörler"), T("Başlığa tıklayınca açılır ya da kapanır. Çift tıklayınca anahtar panoya kopyalanır."), Btn(T("Sensör ayarları"), OpenSensorSettings));
			_filter = Ui.Put(panel, new KField
			{
				Placeholder = T("Ara (ör. sıcaklık, fan, gpu)")
			}, 32, 100, 320, 38);
			_filter.TextChanged += delegate
			{
				_tree.Filter = (_filter.Text ?? string.Empty).Trim();
				_tree.SetData(_app.Sensors.Current);
			};
			int num = 1112;
			KButton[] array = new KButton[4]
			{
				Btn(T("Değerleri sıfırla"), delegate
				{
					_app.Sensors.Stats.Reset();
					_tree.Invalidate();
				}),
				Btn(T("Tümünü kapat"), delegate
				{
					_tree.SetAll(open: false);
				}),
				Btn(T("Tümünü aç"), delegate
				{
					_tree.SetAll(open: true);
				}),
				Btn(T("Ayrı pencerede aç"), OpenSensorWindow)
			};
			foreach (KButton kButton in array)
			{
				int num2 = Math.Max(110, kButton.PreferredWidth);
				num -= num2;
				Ui.Put(panel, kButton, num, 100, num2, 38);
				num -= 8;
			}
			Card parent = Ui.Put(panel, new Card(), 32, 148, 1080, 692);
			_tree = Ui.Put(parent, new SensorTreeView(), 8, 8, 1064, 676);
			_tree.Stats = _app.Sensors.Stats;
			_tree.State = new HashSet<string>(_app.Config.SensorTreeState ?? new List<string>());
			_tree.StateChanged += delegate
			{
				SensorStateChanged(_tree);
			};
			_tree.Picked += SensorPicked;
			_tree.RowMenu += SensorRowMenu;
			SensorTreeView.IsShared = delegate(string k, string badge)
			{
				AppConfig cfg = _app.Config;
				if (!cfg.ShareSensors || cfg.SharedKeys == null || cfg.SharedKeys.Count == 0)
				{
					return false;
				}
				if (cfg.SharedKeys.Contains(k))
				{
					return true;
				}
				if (!string.IsNullOrEmpty(badge))
				{
					foreach (string b in badge.Split(','))
					{
						if (cfg.SharedKeys.Contains(b.Trim()))
						{
							return true;
						}
					}
				}
				return false;
			};
			return panel;
		}

		private static void SetCue(TextBox t, string cue)
		{
			t.HandleCreated += delegate
			{
				try
				{
					SendMessage(t.Handle, 5377, (IntPtr)1, cue);
				}
				catch
				{
				}
			};
		}

		private void SensorStateChanged(SensorTreeView from)
		{
			_app.Config.SensorTreeState = from.State.ToList();
			try
			{
				_app.Config.Save();
			}
			catch
			{
			}
			SensorTreeView[] array = new SensorTreeView[2]
			{
				_tree,
				(_sensorWin == null || _sensorWin.IsDisposed) ? null : _sensorWin.Tree
			};
			foreach (SensorTreeView sensorTreeView in array)
			{
				if (sensorTreeView != null && sensorTreeView != from)
				{
					sensorTreeView.SetData(_app.Sensors.Current);
				}
			}
		}

		private void SensorPicked(string key)
		{
			try
			{
				Clipboard.SetText(key);
				Balloon(T("Kopyalandı"), key, null);
			}
			catch
			{
			}
		}

		private void SensorRowMenu(string key, string badge, Point pt)
		{
			ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
			contextMenuStrip.RightToLeft = (Lang.Rtl ? RightToLeft.Yes : RightToLeft.No);
			ContextMenuStrip contextMenuStrip2 = contextMenuStrip;
			List<string> list = new List<string>();
			if (!string.IsNullOrEmpty(badge))
			{
				string[] array = badge.Split(',');
				foreach (string text in array)
				{
					if (text.Trim() != key)
					{
						list.Add(text.Trim());
					}
				}
			}
			list.Add(key);
			AppConfig cfg = _app.Config;
			bool shared = cfg.ShareSensors && cfg.SharedKeys != null && list.Exists((string k) => cfg.SharedKeys.Contains(k));
			ToolStripMenuItem shareItem = new ToolStripMenuItem(T("RivaTuner'a paylaş"))
			{
				Checked = shared,
				CheckOnClick = false
			};
			List<string> rowKeys = list;
			shareItem.Click += delegate
			{
				ToggleShare(rowKeys, shared);
			};
			contextMenuStrip2.Items.Add(shareItem);
			contextMenuStrip2.Items.Add(new ToolStripSeparator());
			foreach (string item in list)
			{
				string kk = item;
				contextMenuStrip2.Items.Add(F("Anahtarı kopyala: {0}", kk), null, delegate
				{
					try
					{
						Clipboard.SetText(kk);
					}
					catch
					{
					}
				});
			}
			UiStyle.Menu(contextMenuStrip2);
			contextMenuStrip2.Show(pt);
		}

		/// <summary>
		/// Sensoru RivaTuner paylasim listesine ekler ya da cikarir. Ayarlardaki anahtar paylasimi acar/kapatir;
		/// acikken yalnizca bu listedekiler paylasilir (liste bossa hicbiri). Kapaliyken bir sensor secmek paylasimi da acar.
		/// </summary>
		private void ToggleShare(List<string> rowKeys, bool shared)
		{
			Action<AppConfig> edit = delegate(AppConfig n)
			{
				if (n.SharedKeys == null)
				{
					n.SharedKeys = new List<string>();
				}
				if (!shared)
				{
					n.ShareSensors = true;
					foreach (string k in rowKeys)
					{
						if (!n.SharedKeys.Contains(k))
						{
							n.SharedKeys.Add(k);
						}
					}
				}
				else
				{
					n.SharedKeys.RemoveAll((string k3) => rowKeys.Contains(k3));
				}
			};
			Change(edit);
			if (_draft != null)
			{
				edit(_draft);
			}
			_tree?.Invalidate();
			if (_sensorWin != null && !_sensorWin.IsDisposed)
			{
				_sensorWin.Invalidate(invalidateChildren: true);
			}
		}

		private void OpenSensorSettings()
		{
			SelectPage(4);
			if (_page == 4)
			{
				ShowSettingsTab(2);
			}
		}

		private void OpenSensorWindow()
		{
			if (_sensorWin != null && !_sensorWin.IsDisposed)
			{
				if (_sensorWin.WindowState == FormWindowState.Minimized)
				{
					_sensorWin.WindowState = FormWindowState.Normal;
				}
				_sensorWin.Show();
				_sensorWin.Activate();
				return;
			}
			_sensorWin = new SensorWindow(_app, _tree.State, SensorRowMenu, SensorPicked, null);
			SensorWindow w = _sensorWin;
			w.Tree.StateChanged += delegate
			{
				SensorStateChanged(w.Tree);
			};
			w.FormClosed += delegate
			{
				if (_sensorWin == w)
				{
					_sensorWin = null;
				}
			};
			w.Show();
			w.Activate();
		}

		private void RefreshDataList(Snapshot snap)
		{
			_tree.Fahrenheit = _app.Config.Fahrenheit;
			_tree.SetData(snap);
		}
	}
}
