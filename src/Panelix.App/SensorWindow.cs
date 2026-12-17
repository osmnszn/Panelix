using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Panelix.Sensors;

namespace Panelix.App
{
	public sealed class SensorWindow : Form
	{
		private readonly AppController _app;

		private readonly Panel _top;

		private readonly KField _search;

		private readonly SensorTreeView _tree;

		private readonly ToggleCheck _onTop;

		private readonly Timer _timer = new Timer();

		private readonly KButton[] _buttons;

		private readonly KButton _colMinus;

		private readonly KButton _colPlus;

		private readonly Label _colLbl;

		private Snapshot _lastSnap;

		public SensorTreeView Tree => _tree;

		public SensorWindow(AppController app, HashSet<string> state, Action<string, string, Point> rowMenu, Action<string> picked, Action stateChanged)
		{
			SensorWindow sensorWindow = this;
			_app = app;
			Text = T("Sensörler") + " - Panelix";
			base.Icon = MainForm.AppIcon;
			Font = UiStyle.F(14f);
			base.ClientSize = new Size(980, 820);
			MinimumSize = new Size(560, 360);
			base.StartPosition = FormStartPosition.CenterScreen;
			base.KeyPreview = true;
			base.ShowInTaskbar = true;
			RightToLeft = (Lang.Rtl ? RightToLeft.Yes : RightToLeft.No);
			_top = new Panel
			{
				Dock = DockStyle.Top,
				Height = 58,
				Tag = "surface"
			};
			_search = Ui.Put(_top, new KField
			{
				Placeholder = T("Ara (ör. sıcaklık, fan, gpu)")
			}, 12, 10, 260, 38);
			_onTop = Ui.Put(_top, new ToggleCheck
			{
				Text = T("Her zaman üstte"),
				Checked = app.Config.SensorWindowTopMost,
				Font = UiStyle.F(14f),
				AutoEllipsis = true
			}, 284, 14, 190, 30);
			KButton kButton = new KButton(T("Değerleri sıfırla"));
			kButton.Click += delegate
			{
				sensorWindow._app.Sensors.Stats.Reset();
				sensorWindow._tree.Invalidate();
			};
			KButton kButton2 = new KButton(T("Tümünü kapat"));
			kButton2.Click += delegate
			{
				sensorWindow._tree.SetAll(open: false);
			};
			KButton kButton3 = new KButton(T("Tümünü aç"));
			kButton3.Click += delegate
			{
				sensorWindow._tree.SetAll(open: true);
			};
			_buttons = new KButton[3] { kButton, kButton2, kButton3 };
			KButton[] buttons = _buttons;
			foreach (KButton value in buttons)
			{
				_top.Controls.Add(value);
			}
			_colLbl = new Label
			{
				Text = T("Sütun"),
				Font = UiStyle.F(14f),
				TextAlign = ContentAlignment.MiddleRight,
				AutoSize = false
			};
			_colMinus = new KButton("−");
			_colPlus = new KButton("+");
			ToolTip toolTip = new ToolTip();
			toolTip.SetToolTip(_colMinus, T("Sütun azalt"));
			toolTip.SetToolTip(_colPlus, T("Sütun ekle"));
			_colMinus.Click += delegate
			{
				sensorWindow.SetCols(sensorWindow._tree.Panes - 1);
			};
			_colPlus.Click += delegate
			{
				sensorWindow.SetCols(sensorWindow._tree.Panes + 1);
			};
			_top.Controls.Add(_colLbl);
			_top.Controls.Add(_colMinus);
			_top.Controls.Add(_colPlus);
			_top.Resize += delegate
			{
				sensorWindow.LayoutTop();
			};
			Panel panel = new Panel
			{
				Dock = DockStyle.Fill,
				Padding = new Padding(8, 4, 4, 8)
			};
			_tree = new SensorTreeView
			{
				Dock = DockStyle.Fill
			};
			panel.Controls.Add(_tree);
			base.Controls.Add(panel);
			base.Controls.Add(_top);
			_tree.Stats = app.Sensors.Stats;
			_tree.Panes = app.Config.SensorWindowPanes;
			UpdateColButtons();
			_tree.State = state;
			_tree.StateChanged += delegate
			{
				if (stateChanged != null)
				{
					stateChanged();
				}
			};
			_tree.Picked += delegate(string k)
			{
				if (picked != null)
				{
					picked(k);
				}
			};
			_tree.RowMenu += delegate(string k, string badge, Point pt)
			{
				if (rowMenu != null)
				{
					rowMenu(k, badge, pt);
				}
			};
			_search.TextChanged += delegate
			{
				sensorWindow._tree.Filter = (sensorWindow._search.Text ?? string.Empty).Trim();
				sensorWindow.Pull(force: true);
			};
			_onTop.CheckedChanged += delegate
			{
				sensorWindow.TopMost = sensorWindow._onTop.Checked;
				sensorWindow._app.Config.SensorWindowTopMost = sensorWindow._onTop.Checked;
				try
				{
					sensorWindow._app.Config.Save();
				}
				catch
				{
				}
			};
			base.TopMost = _onTop.Checked;
			base.KeyDown += delegate(object s, KeyEventArgs e)
			{
				if (e.KeyCode == Keys.Escape)
				{
					if (!string.IsNullOrEmpty(sensorWindow._search.Text))
					{
						sensorWindow._search.Text = string.Empty;
					}
					else
					{
						sensorWindow.Close();
					}
					e.Handled = true;
				}
				else if (e.Control && e.KeyCode == Keys.F)
				{
					sensorWindow._search.Focus();
					e.Handled = true;
				}
			};
			LoadBounds();
			_timer.Interval = Math.Max(250, Math.Min(2000, app.Config.RefreshMs));
			_timer.Tick += delegate
			{
				sensorWindow.Pull(force: false);
			};
			Restyle();
			UiStyle.Changed += Restyle;
			base.Shown += delegate
			{
				UiStyle.TitleBar(sensorWindow);
				sensorWindow.LayoutTop();
				sensorWindow.Pull(force: true);
				sensorWindow._timer.Start();
			};
			base.FormClosing += delegate
			{
				sensorWindow.SaveBounds();
			};
		}

		private static string T(string s)
		{
			return Lang.T(s);
		}

		private void SetCols(int n)
		{
			bool flag = n > _tree.Panes;
			_tree.Panes = n;
			_app.Config.SensorWindowPanes = _tree.Panes;
			if (flag)
			{
				int num = _tree.Panes * 600 + (_tree.Panes - 1) * 14 + 40;
				Rectangle workingArea = Screen.FromControl(this).WorkingArea;
				if (base.WindowState == FormWindowState.Normal && base.ClientSize.Width < num)
				{
					base.Width = Math.Min(workingArea.Width, base.Width + num - base.ClientSize.Width);
					if (base.Right > workingArea.Right)
					{
						base.Left = Math.Max(workingArea.Left, workingArea.Right - base.Width);
					}
				}
			}
			try
			{
				_app.Config.Save();
			}
			catch
			{
			}
			UpdateColButtons();
		}

		private void UpdateColButtons()
		{
			_colMinus.Enabled = _tree.Panes > 1;
			_colPlus.Enabled = _tree.Panes < 4;
		}

		private void LayoutTop()
		{
			int num = _top.ClientSize.Width - 12;
			KButton[] buttons = _buttons;
			foreach (KButton kButton in buttons)
			{
				int num2 = Math.Max(104, kButton.PreferredWidth);
				num -= num2;
				kButton.SetBounds(num, 10, num2, 38);
				num -= 8;
			}
			num -= 4;
			_colPlus.SetBounds(num - 38, 10, 38, 38);
			num -= 44;
			_colMinus.SetBounds(num - 38, 10, 38, 38);
			num -= 44;
			int num3 = Ui.Measure(_colLbl.Text, _colLbl.Font).Width + 6;
			_colLbl.SetBounds(num - num3, 10, num3, 38);
			num -= num3 + 10;
			int num4 = num - 12;
			int num5 = Math.Max(140, Math.Min(260, num4 - 200));
			_search.Width = num5;
			_onTop.Left = 12 + num5 + 12;
			_onTop.Width = Math.Max(0, Math.Min(190, num - _onTop.Left));
			_onTop.Visible = _onTop.Width > 90;
		}

		private void Pull(bool force)
		{
			Snapshot current = _app.Sensors.Current;
			if (force || !object.ReferenceEquals(current, _lastSnap))
			{
				_lastSnap = current;
				_tree.Fahrenheit = _app.Config.Fahrenheit;
				_tree.SetData(current);
			}
		}

		private void Restyle()
		{
			if (base.IsDisposed)
			{
				return;
			}
			UiStyle.Apply(this);
			BackColor = UiStyle.Back;
			_top.BackColor = UiStyle.Surface;
			foreach (Control control in base.Controls)
			{
				if (control != _top)
				{
					control.BackColor = UiStyle.Back;
				}
			}
			Invalidate(invalidateChildren: true);
		}

		private void LoadBounds()
		{
			try
			{
				int[] array = (_app.Config.SensorWindowBounds ?? string.Empty).Split(',').Select(int.Parse).ToArray();
				if (array.Length == 4)
				{
					Rectangle r = new Rectangle(array[0], array[1], Math.Max(MinimumSize.Width, array[2]), Math.Max(MinimumSize.Height, array[3]));
					if (Screen.AllScreens.Any((Screen s) => s.WorkingArea.IntersectsWith(new Rectangle(r.X, r.Y, r.Width, 40))))
					{
						base.StartPosition = FormStartPosition.Manual;
						base.Bounds = r;
					}
				}
			}
			catch
			{
			}
		}

		private void SaveBounds()
		{
			try
			{
				Rectangle rectangle = ((base.WindowState != 0) ? base.RestoreBounds : base.Bounds);
				_app.Config.SensorWindowBounds = rectangle.X + "," + rectangle.Y + "," + rectangle.Width + "," + rectangle.Height;
				_app.Config.Save();
			}
			catch
			{
			}
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				UiStyle.Changed -= Restyle;
				_timer.Dispose();
			}
			base.Dispose(disposing);
		}
	}
}
