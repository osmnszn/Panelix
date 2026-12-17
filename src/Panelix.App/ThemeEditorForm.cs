using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Panelix.Display;
using Panelix.Sensors;
using Panelix.Theming;

namespace Panelix.App
{
	public sealed class ThemeEditorForm : Form
	{
		private sealed class PropBuilder
		{
			private readonly ThemeEditorForm _f;

			private readonly Panel _host;

			private int _y = 20;

			private const int X = 20;

			private const int LW = 128;

			private const int CX = 156;

			private int W => 316;

			private int CW => 180;

			public PropBuilder(ThemeEditorForm f, Panel host)
			{
				_f = f;
				_host = host;
			}

			public void Finish()
			{
				Ui.Put(_host, new Panel
				{
					BackColor = System.Drawing.Color.Transparent
				}, 0, _y, 10, 16);
			}

			private T Put<T>(T c, int x, int y, int w, int h) where T : Control
			{
				return Ui.Put(_host, c, x, y, w, h);
			}

			public void Title(string t, string help)
			{
				Put(Ui.Lbl(t, UiStyle.D(22f, 2)), 20, _y, W, 32);
				_y += 34;
				if (!string.IsNullOrEmpty(help))
				{
					int num = PanelDialog.TextHeight(help, UiStyle.F(13f), W);
					Label label = Put(Ui.Lbl(help, UiStyle.F(13f), "sub", (!Lang.Rtl) ? ContentAlignment.TopLeft : ContentAlignment.TopRight), 20, _y, W, num);
					label.AutoEllipsis = false;
					_y += num;
				}
				_y += 6;
			}

			public void Section(string t)
			{
				_y += 14;
				Put(new Divider(), 20, _y, W, 1);
				_y += 12;
				Put(Ui.Lbl(t, UiStyle.F(14f, 2)), 20, _y, W, 24);
				_y += 30;
			}

			public void Note(string t)
			{
				int num = PanelDialog.TextHeight(t, UiStyle.F(12f), W);
				Label label = Put(Ui.Lbl(t, UiStyle.F(12f), "sub", (!Lang.Rtl) ? ContentAlignment.TopLeft : ContentAlignment.TopRight), 20, _y, W, num);
				label.AutoEllipsis = false;
				_y += num + 6;
			}

			private void Label(string text, int h = 34)
			{
				Label label = Put(Ui.Lbl(text, UiStyle.F(13f), "sub"), 20, _y, 128, h);
				label.AutoEllipsis = true;
			}

			private void Commit(string key, Action a, bool structure = false)
			{
				_f.BeginChange(key);
				a();
				_f.Changed(structure);
			}

			public void Text(string label, Func<string> get, Action<string> set, bool structure = false, bool full = false)
			{
				Label(label);
				KField tb = Put(new KField
				{
					Text = (get() ?? string.Empty)
				}, 156, _y, CW, 34);
				tb.TextChanged += delegate
				{
					Commit("p:" + label, delegate
					{
						set(tb.Text);
					}, structure: true);
				};
				_y += 42;
			}

			public void Bool(string label, Func<bool> get, Action<bool> set, bool structure = false)
			{
				ToggleCheck cb = Put(new ToggleCheck
				{
					Text = label,
					Checked = get(),
					Font = UiStyle.F(13f)
				}, 20, _y, W, 30);
				cb.CheckedChanged += delegate
				{
					Commit("p:" + label + Guid.NewGuid(), delegate
					{
						set(cb.Checked);
					}, structure);
				};
				_y += 36;
			}

			public void Segment(string label, string[] items, Func<int> get, Action<int> set)
			{
				Label(label);
				Segmented sg = Put(new Segmented
				{
					Items = items,
					Font = UiStyle.F(13f, 2)
				}, 156, _y, CW, 34);
				sg.SelectedIndex = Math.Max(0, Math.Min(items.Length - 1, get()));
				sg.Changed += delegate
				{
					Commit("p:" + label + Guid.NewGuid(), delegate
					{
						set(sg.SelectedIndex);
					});
				};
				_y += 42;
			}

			public void Choice(string label, string[] items, Func<int> get, Action<int> set)
			{
				Label(label);
				KSelect cb = Put(new KSelect
				{
					Font = UiStyle.F(13f)
				}, 156, _y, CW, 34);
				foreach (string x in items)
				{
					cb.Items.Add(x);
				}
				cb.SelectedIndex = Math.Max(0, Math.Min(items.Length - 1, get()));
				cb.SelectionChangeCommitted += delegate
				{
					Commit("p:" + label + Guid.NewGuid(), delegate
					{
						set(cb.SelectedIndex);
					});
				};
				_y += 42;
			}

			public void Font(string label, Func<string> get, Action<string> set)
			{
				Label(label);
				KSelect cb = Put(new KSelect
				{
					Font = UiStyle.F(13f),
					MaxDropDownItems = 18
				}, 156, _y, CW, 34);
				string cur = get();
				cb.Items.Add(T("Temanın yazı tipi"));
				foreach (string item in _f.FontNames())
				{
					cb.Items.Add(item);
				}
				int num = ((!string.IsNullOrEmpty(cur)) ? cb.Items.FindIndex((object o) => string.Equals(o as string, cur, StringComparison.OrdinalIgnoreCase)) : 0);
				if (num < 0)
				{
					cb.Items.Add(cur);
					num = cb.Items.Count - 1;
				}
				cb.SelectedIndex = num;
				cb.SelectionChangeCommitted += delegate
				{
					Commit("p:" + label, delegate
					{
						set((cb.SelectedIndex > 0) ? (cb.SelectedItem as string) : null);
					});
				};
				_y += 42;
			}

			public Action Stepper(string label, Func<double> get, Action<double> set, double min, double max, double step, string unit)
			{
				Label(label);
				NumberStepper st = Put(new NumberStepper
				{
					Min = min,
					Max = max,
					Step = step,
					Unit = unit,
					Value = get()
				}, 156, _y, CW, 34);
				st.ValueChanged += delegate
				{
					Commit("p:" + label, delegate
					{
						set(st.Value);
					});
				};
				_y += 42;
				return delegate
				{
					st.SetSilently(get());
				};
			}

			public void Number(string label, Func<double> get, Action<double> set)
			{
				Label(label);
				KField tb = Put(new KField
				{
					Text = get().ToString("0.###", Lang.Culture)
				}, 156, _y, CW, 34);
				tb.Committed += delegate
				{
					if (NumberStepper.TryParse(tb.Text, out var v) && v != get())
					{
						Commit("p:" + label, delegate
						{
							set(v);
						});
					}
					tb.Text = get().ToString("0.###", Lang.Culture);
				};
				_y += 42;
			}

			public void OptNumber(string label, Func<double?> get, Action<double?> set)
			{
				Label(label);
				Func<string> show = () => (!get().HasValue) ? string.Empty : get().Value.ToString("0.###", Lang.Culture);
				KField tb = Put(new KField
				{
					Text = show(),
					Placeholder = T("yok")
				}, 156, _y, CW, 34);
				tb.Committed += delegate
				{
					string text = tb.Text.Trim();
					double v;
					if (text.Length == 0)
					{
						if (get().HasValue)
						{
							Commit("p:" + label, delegate
							{
								set(null);
							});
						}
					}
					else if (NumberStepper.TryParse(text, out v))
					{
						Commit("p:" + label, delegate
						{
							set(v);
						});
					}
					tb.Text = show();
				};
				_y += 42;
			}

			public void Color(string label, Func<string> get, Action<string> set, bool allowEmpty = false)
			{
				Label(label, 24);
				_y += 24;
				SwatchRow sw = Put(new SwatchRow
				{
					AllowEmpty = allowEmpty,
					Value = get()
				}, 18, _y, W + 4, 30);
				sw.ValueChanged += delegate
				{
					Commit("p:" + label, delegate
					{
						set(sw.Value);
					});
				};
				_y += 40;
			}

			public void Sensor(string label, Func<string> get, Action<string> set, bool optional = false)
			{
				Label(label, 48);
				SensorButton b = Put(new SensorButton(_f)
				{
					Key = get()
				}, 156, _y, CW, 48);
				b.Click += delegate
				{
					using (SensorPicker sensorPicker = new SensorPicker(_f.Snapshot, get(), optional))
					{
						if (sensorPicker.ShowDialog(_f) == DialogResult.OK)
						{
							string i = sensorPicker.Result;
							Commit("p:" + label + Guid.NewGuid(), delegate
							{
								set(i);
							}, structure: true);
							b.Key = i;
							b.Invalidate();
						}
					}
				};
				_y += 56;
			}

			public void File(string label, Func<string> get, Action<string> set, string filter)
			{
				Label(label);
				string text = get();
				KButton kButton = Put(new KButton((!string.IsNullOrEmpty(text)) ? Path.GetFileName(text) : T("Seç…"))
				{
					Font = UiStyle.F(13f)
				}, 156, _y, CW - ((!string.IsNullOrEmpty(text)) ? 42 : 0), 34);
				kButton.Click += delegate
				{
					string rel = _f.PickAsset(filter);
					if (rel != null)
					{
						Commit("p:" + label + Guid.NewGuid(), delegate
						{
							set(rel);
						});
						_f.BeginInvoke(new Action(_f.BuildProps));
					}
				};
				if (!string.IsNullOrEmpty(text))
				{
					KButton kButton2 = Put(new KButton("✕", "icon"), 156 + CW - 36, _y, 36, 34);
					kButton2.Click += delegate
					{
						Commit("p:" + label + Guid.NewGuid(), delegate
						{
							set(null);
						});
						_f.BeginInvoke(new Action(_f.BuildProps));
					};
				}
				_y += 42;
			}

			public void Button(string text, Action click)
			{
				KButton kButton = Put(new KButton(text)
				{
					Font = UiStyle.F(13f)
				}, 156, _y, CW, 34);
				kButton.Click += delegate
				{
					Commit("p:" + text + Guid.NewGuid(), click);
				};
				_y += 42;
			}

			public Action Position(Func<int> gx, Action<int> sx, Func<int> gy, Action<int> sy, Func<int> gw, Action<int> sw, Func<int> gh, Action<int> sh)
			{
				List<Action> fields = new List<Action>();
				List<Tuple<string, Func<int>, Action<int>>> list = new List<Tuple<string, Func<int>, Action<int>>>();
				list.Add(Tuple.Create("X", gx, sx));
				list.Add(Tuple.Create("Y", gy, sy));
				List<Tuple<string, Func<int>, Action<int>>> list2 = list;
				if (gw != null)
				{
					list2.Add(Tuple.Create(T("Gen."), gw, sw));
					list2.Add(Tuple.Create(T("Yük."), gh, sh));
				}
				int num = 4;
				int num2 = 8;
				int num3 = (W - num2 * (num - 1)) / num;
				for (int i = 0; i < list2.Count; i++)
				{
					Tuple<string, Func<int>, Action<int>> d = list2[i];
					KField f = Put(new KField
					{
						Text = d.Item2().ToString(),
						Prefix = d.Item1
					}, 20 + i * (num3 + num2), _y, num3, 34);
					string key = "p:pos" + i;
					f.Committed += delegate
					{
						if (int.TryParse(f.Text.Trim(), out var v) && v != d.Item2())
						{
							Commit(key, delegate
							{
								d.Item3(v);
							});
						}
						f.Text = d.Item2().ToString();
					};
					fields.Add(delegate
					{
						if (!f.Focused)
						{
							f.Text = d.Item2().ToString();
						}
					});
				}
				_y += 42;
				return delegate
				{
					foreach (Action item in fields)
					{
						item();
					}
				};
			}
		}

		private readonly AppController _app;

		private Theme _theme;

		private string _name;

		private bool _dirty;

		private readonly List<string> _undo = new List<string>();

		private readonly List<string> _redo = new List<string>();

		private string _lastChangeKey;

		private DateTime _lastChangeTime;

		private readonly EditorCanvas _canvas;

		private readonly Panel _canvasHost;

		private readonly Panel _left;

		private readonly Panel _right;

		private readonly Panel _top;

		private readonly Panel _props;

		private readonly Panel _propsFooter;

		private readonly LayerList _layers;

		private readonly Label _nameLbl;

		private readonly Label _stateLbl;

		private readonly Label _zoomLbl;

		private readonly Label _hint;

		private readonly KButton _undoBtn;

		private readonly KButton _redoBtn;

		private readonly Timer _timer = new Timer
		{
			Interval = 1000
		};

		private VideoPlayer _video;

		private float _zoom;

		private bool _snap;

		private bool _showGrid = true;

		private int _gridSize;

		private static readonly string[][] AddTypes = new string[9][]
		{
			new string[3] { "Metin", "text", "Aa" },
			new string[3] { "Değer", "value", "°" },
			new string[3] { "Çubuk", "bar", "▬" },
			new string[3] { "Halka", "ring", "◔" },
			new string[3] { "Grafik", "chart", "∿" },
			new string[3] { "Ekolayzır", "spectrum", "▮" },
			new string[3] { "Resim", "image", "▣" },
			new string[3] { "Dikdörtgen", "rect", "▭" },
			new string[3] { "Çizgi", "line", "—" }
		};

		private int _videoRot;

		private static readonly Dictionary<string, string> TypeNames = new Dictionary<string, string>
		{
			{ "text", "Metin" },
			{ "value", "Değer" },
			{ "bar", "Çubuk" },
			{ "ring", "Halka" },
			{ "chart", "Grafik" },
			{ "spectrum", "Ekolayzır" },
			{ "image", "Resim" },
			{ "rect", "Dikdörtgen" },
			{ "line", "Çizgi" }
		};

		private static readonly Dictionary<string, string> TypeHelp = new Dictionary<string, string>
		{
			{ "text", "Sabit bir yazı gösterir." },
			{ "value", "Bir sensörün anlık değerini yazar." },
			{ "bar", "Değeri dolan bir çubukla gösterir." },
			{ "ring", "Değeri dolan bir halkayla gösterir." },
			{ "chart", "Son değerleri çizgi grafik olarak gösterir." },
			{ "spectrum", "Çalan müziğin ses spektrumunu gösterir." },
			{ "image", "Bir resim gösterir." },
			{ "rect", "Arka plan ya da kutu olarak kullanılır." },
			{ "line", "Ayırıcı çizgi." }
		};

		private static readonly float[] Zooms = new float[6] { 0.5f, 0.75f, 1f, 1.25f, 1.5f, 2f };

		private readonly List<Action> _posRefreshers = new List<Action>();

		public bool SnapOn => _snap;

		public int GridSize => _gridSize;

		public bool GridVisible => _showGrid;

		public Theme Theme => _theme;

		public Snapshot Snapshot => _app.Sensors.Current;

		public Widget SelectedWidget => _canvas.Selected;

		public ThemeEditorForm(AppController app, string themeName)
		{
			ThemeEditorForm themeEditorForm = this;
			_app = app;
			Text = T("Tema düzenleyici");
			base.Icon = MainForm.AppIcon;
			Font = UiStyle.F(14f);
			base.ClientSize = new Size(1400, 860);
			MinimumSize = new Size(1120, 680);
			base.StartPosition = FormStartPosition.CenterScreen;
			base.KeyPreview = true;
			RightToLeft = (Lang.Rtl ? RightToLeft.Yes : RightToLeft.No);
			_snap = app.Config.EditorSnap;
			_gridSize = Math.Max(2, Math.Min(100, app.Config.EditorGrid));
			_top = new Panel
			{
				Dock = DockStyle.Top,
				Height = 64,
				Tag = "surface"
			};
			KButton kButton = Ui.Put(_top, new KButton("‹  " + T("Temalar"), "ghost"), 16, 12, 130, 40);
			kButton.Click += delegate
			{
				themeEditorForm.Close();
			};
			_nameLbl = Ui.Put(_top, Ui.Lbl(string.Empty, UiStyle.F(16f, 2)), 160, 10, 420, 26);
			_stateLbl = Ui.Put(_top, Ui.Lbl(string.Empty, UiStyle.F(13f), "sub"), 160, 34, 420, 20);
			_nameLbl.Cursor = Cursors.Hand;
			_nameLbl.Click += delegate
			{
				themeEditorForm._canvas.Selected = null;
				themeEditorForm.OnSelectionChanged();
			};
			KButton save = new KButton(T("Kaydet"), "primary");
			save.Click += delegate
			{
				themeEditorForm.Save(saveAs: false);
			};
			KButton cancel = new KButton(T("Vazgeç"));
			cancel.Click += delegate
			{
				themeEditorForm.Discard();
			};
			KButton preview = new KButton(T("Ekranda önizle"));
			preview.Click += delegate
			{
				themeEditorForm.PreviewOnScreen();
			};
			KButton more = new KButton("⋯");
			more.Click += delegate(object s, EventArgs e)
			{
				themeEditorForm.ShowMoreMenu((Control)s);
			};
			_undoBtn = new KButton("↶", "icon")
			{
				Font = UiStyle.F(20f)
			};
			_undoBtn.Click += delegate
			{
				themeEditorForm.Undo();
			};
			_redoBtn = new KButton("↷", "icon")
			{
				Font = UiStyle.F(20f)
			};
			_redoBtn.Click += delegate
			{
				themeEditorForm.Redo();
			};
			KButton zoomOut = new KButton("−", "icon")
			{
				Font = UiStyle.F(18f)
			};
			zoomOut.Click += delegate
			{
				themeEditorForm.StepZoom(-1);
			};
			KButton zoomIn = new KButton("+", "icon")
			{
				Font = UiStyle.F(18f)
			};
			zoomIn.Click += delegate
			{
				themeEditorForm.StepZoom(1);
			};
			_zoomLbl = Ui.Lbl(string.Empty, UiStyle.F(13f, 2), null, ContentAlignment.MiddleCenter);
			_zoomLbl.Cursor = Cursors.Hand;
			_zoomLbl.Click += delegate
			{
				themeEditorForm._zoom = 0f;
				themeEditorForm.LayoutCanvas();
			};
			ToolTip toolTip = new ToolTip();
			toolTip.SetToolTip(_undoBtn, T("Geri al") + " (Ctrl+Z)");
			toolTip.SetToolTip(_redoBtn, T("Yinele") + " (Ctrl+Y)");
			toolTip.SetToolTip(zoomOut, T("Uzaklaştır"));
			toolTip.SetToolTip(zoomIn, T("Yakınlaştır"));
			toolTip.SetToolTip(_zoomLbl, T("Sığdır"));
			toolTip.SetToolTip(more, T("Diğer"));
			_top.Resize += delegate
			{
				int num = themeEditorForm._top.ClientSize.Width - 16;
				KButton[] array = new KButton[3] { save, cancel, preview };
				foreach (KButton kButton2 in array)
				{
					int num2 = Math.Max(100, kButton2.PreferredWidth);
					num -= num2;
					Ui.Put(themeEditorForm._top, kButton2, num, 12, num2, 40);
					num -= 8;
				}
				num -= 4;
				Ui.Put(themeEditorForm._top, more, num - 44, 12, 44, 40);
				num -= 60;
				Ui.Put(themeEditorForm._top, zoomIn, num - 36, 14, 36, 36);
				num -= 36;
				Ui.Put(themeEditorForm._top, themeEditorForm._zoomLbl, num - 56, 14, 56, 36);
				num -= 56;
				Ui.Put(themeEditorForm._top, zoomOut, num - 36, 14, 36, 36);
				num -= 52;
				Ui.Put(themeEditorForm._top, themeEditorForm._redoBtn, num - 36, 14, 36, 36);
				num -= 40;
				Ui.Put(themeEditorForm._top, themeEditorForm._undoBtn, num - 36, 14, 36, 36);
			};
			_left = new Panel
			{
				Dock = DockStyle.Left,
				Width = 270,
				Tag = "surface"
			};
			Ui.Put(_left, Ui.Lbl(T("Öğeler"), UiStyle.F(16f, 2)), 18, 16, 140, 28);
			KButton add = Ui.Put(_left, new KButton("+  " + T("Ekle")), 160, 12, 92, 36);
			add.Click += delegate
			{
				themeEditorForm.ShowAddMenu(add);
			};
			_layers = Ui.Put(_left, new LayerList(this), 10, 60, 250, 600);
			_left.Resize += delegate
			{
				themeEditorForm._layers.Height = themeEditorForm._left.ClientSize.Height - 70;
			};
			_right = new Panel
			{
				Dock = DockStyle.Right,
				Width = 360,
				Tag = "surface"
			};
			_props = new Panel
			{
				AutoScroll = true,
				Tag = "surface"
			};
			_propsFooter = new Panel
			{
				Tag = "surface"
			};
			Ui.Put(_right, _props, 0, 0, 360, 600);
			Ui.Put(_right, _propsFooter, 0, 600, 360, 72);
			_right.Resize += delegate
			{
				int height = themeEditorForm._right.ClientSize.Height;
				themeEditorForm._props.SetBounds(0, 0, themeEditorForm._right.ClientSize.Width, height - (themeEditorForm._propsFooter.Visible ? 72 : 0));
				themeEditorForm._propsFooter.SetBounds(0, height - 72, themeEditorForm._right.ClientSize.Width, 72);
			};
			_canvas = new EditorCanvas(this)
			{
				Location = new Point(20, 20)
			};
			_canvasHost = new Panel
			{
				Dock = DockStyle.Fill,
				AutoScroll = true,
				Tag = "keep"
			};
			_canvasHost.Controls.Add(_canvas);
			_canvasHost.Resize += delegate
			{
				themeEditorForm.LayoutCanvas();
			};
			_canvasHost.MouseDown += delegate
			{
				themeEditorForm._canvas.Selected = null;
				themeEditorForm.OnSelectionChanged();
			};
			_hint = new Label
			{
				Dock = DockStyle.Bottom,
				Height = 34,
				TextAlign = ContentAlignment.MiddleCenter,
				Tag = "sub",
				Font = UiStyle.F(13f),
				Text = T("Sürükleyerek taşıyın, köşelerden boyutlandırın, yön tuşlarıyla 1 piksel kaydırın.")
			};
			base.Controls.Add(_canvasHost);
			base.Controls.Add(_hint);
			base.Controls.Add(_right);
			base.Controls.Add(_left);
			base.Controls.Add(_top);
			LoadTheme(themeName);
			_timer.Tick += delegate
			{
				themeEditorForm._canvas.Invalidate();
			};
			_timer.Start();
			Restyle();
			UiStyle.Changed += Restyle;
			base.Shown += delegate
			{
				UiStyle.TitleBar(themeEditorForm);
				themeEditorForm.LayoutCanvas();
			};
		}

		private static string T(string s)
		{
			return Lang.T(s);
		}

		private static string F(string s, params object[] a)
		{
			return Lang.F(s, a);
		}

		private void Restyle()
		{
			if (!base.IsDisposed)
			{
				UiStyle.Apply(this);
				BackColor = UiStyle.Back;
				_canvasHost.BackColor = UiStyle.Back;
				_hint.BackColor = UiStyle.Back;
				_hint.ForeColor = UiStyle.Sub;
				Panel[] array = new Panel[5] { _top, _left, _right, _props, _propsFooter };
				foreach (Panel panel in array)
				{
					panel.BackColor = UiStyle.Surface;
				}
				_layers.Invalidate();
				Invalidate(invalidateChildren: true);
			}
		}

		public Bitmap VideoFrame()
		{
			return (_video != null) ? _video.GetFrame() : null;
		}

		private void SaveEditorPrefs()
		{
			AppConfig appConfig = _app.Config.Clone();
			appConfig.EditorSnap = _snap;
			appConfig.EditorGrid = _gridSize;
			_app.ApplyConfig(appConfig);
		}

		private void ShowAddMenu(Control anchor)
		{
			ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
			string[][] addTypes = AddTypes;
			foreach (string[] array in addTypes)
			{
				string type = array[1];
				contextMenuStrip.Items.Add(array[2] + "   " + T(array[0]), null, delegate
				{
					AddWidget(type);
				});
			}
			UiStyle.Menu(contextMenuStrip);
			contextMenuStrip.RightToLeft = RightToLeft;
			contextMenuStrip.Show(anchor, new Point(0, anchor.Height + 4));
		}

		private void ShowMoreMenu(Control anchor)
		{
			ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
			contextMenuStrip.ShowCheckMargin = true;
			ContextMenuStrip contextMenuStrip2 = contextMenuStrip;
			contextMenuStrip2.Items.Add(T("Farklı kaydet…"), null, delegate
			{
				Save(saveAs: true);
			});
			contextMenuStrip2.Items.Add(new ToolStripSeparator());
			ToolStripMenuItem toolStripMenuItem = new ToolStripMenuItem(T("Izgarayı göster"));
			toolStripMenuItem.Checked = _showGrid;
			ToolStripMenuItem toolStripMenuItem2 = toolStripMenuItem;
			toolStripMenuItem2.Click += delegate
			{
				_showGrid = !_showGrid;
				_canvas.Invalidate();
			};
			toolStripMenuItem = new ToolStripMenuItem(T("Izgaraya yasla"));
			toolStripMenuItem.Checked = _snap;
			ToolStripMenuItem toolStripMenuItem3 = toolStripMenuItem;
			toolStripMenuItem3.Click += delegate
			{
				_snap = !_snap;
				SaveEditorPrefs();
			};
			contextMenuStrip2.Items.Add(toolStripMenuItem2);
			contextMenuStrip2.Items.Add(toolStripMenuItem3);
			ToolStripMenuItem toolStripMenuItem4 = new ToolStripMenuItem(T("Izgara aralığı"));
			int[] array = new int[7] { 4, 5, 8, 10, 16, 20, 40 };
			foreach (int num in array)
			{
				int gg = num;
				toolStripMenuItem = new ToolStripMenuItem(num + " px");
				toolStripMenuItem.Checked = num == _gridSize;
				ToolStripMenuItem toolStripMenuItem5 = toolStripMenuItem;
				toolStripMenuItem5.Click += delegate
				{
					_gridSize = gg;
					SaveEditorPrefs();
					_canvas.Invalidate();
				};
				toolStripMenuItem4.DropDownItems.Add(toolStripMenuItem5);
			}
			contextMenuStrip2.Items.Add(toolStripMenuItem4);
			UiStyle.Menu(contextMenuStrip2);
			contextMenuStrip2.RightToLeft = RightToLeft;
			contextMenuStrip2.Show(anchor, new Point(0, anchor.Height + 4));
		}

		private void LoadTheme(string name)
		{
			Theme theme = null;
			if (name != null)
			{
				try
				{
					theme = Theme.Load(name);
				}
				catch (Exception ex)
				{
					Dialogs.Info(this, T("Tema"), T("Tema okunamadı:") + " " + ex.Message);
				}
			}
			if (theme == null)
			{
				Theme theme2 = new Theme();
				theme2.Name = T("Yeni tema");
				theme2.Width = 800;
				theme2.Height = 480;
				theme2.Background = "#0B0F14";
				theme2.Font = "Segoe UI";
				theme = theme2;
				name = null;
			}
			_theme = theme;
			_name = name;
			_dirty = false;
			_undo.Clear();
			_redo.Clear();
			_canvas.Selected = null;
			RefreshVideo();
			UpdateTitle();
			RefreshLayers();
			OnSelectionChanged();
			LayoutCanvas();
		}

		private void RefreshVideo()
		{
			string backgroundVideo = _theme.BackgroundVideo;
			string text = ((!string.IsNullOrEmpty(backgroundVideo)) ? ThemeStore.Resolve(backgroundVideo) : null);
			int num = ((text != null) ? ThemeVideo.RotationFor(_theme, text) : 0);
			if (_video != null && (text == null || !string.Equals(_video.Path, text, StringComparison.OrdinalIgnoreCase) || num != _videoRot))
			{
				_video.Dispose();
				_video = null;
			}
			if (_video == null && text != null && VideoPlayer.IsSupported(text))
			{
				_video = new VideoPlayer(text, _theme.Width, _theme.Height, num);
				_videoRot = num;
			}
			_timer.Interval = ((_video == null && !AppController.HasSpectrum(_theme)) ? 1000 : 80);
		}

		private void UpdateTitle()
		{
			string text = ((!string.IsNullOrWhiteSpace(_theme.Name)) ? T(_theme.Name) : (_name ?? T("Yeni tema")));
			_nameLbl.Text = text;
			_stateLbl.Text = _theme.Width + " × " + _theme.Height + ", " + ((_name == null) ? T("kaydedilmedi") : ((!_dirty) ? T("kaydedildi") : T("kaydedilmemiş değişiklikler var")));
			_stateLbl.ForeColor = ((!_dirty && _name != null) ? UiStyle.Sub : UiStyle.WarnFore);
			Text = T("Tema düzenleyici") + " — " + text + ((!_dirty) ? string.Empty : " *");
			if (_undoBtn != null)
			{
				_undoBtn.Enabled = _undo.Count > 0;
				_redoBtn.Enabled = _redo.Count > 0;
			}
		}

		private bool Save(bool saveAs)
		{
			string text = _name;
			if (saveAs || text == null)
			{
				text = Dialogs.Input(this, T("Temayı kaydet"), T("Tema adı:"), _theme.Name ?? T("Yeni tema"));
				if (text == null)
				{
					return false;
				}
				string name = text;
				text = Theme.SafeName(text);
				if ((saveAs || _name == null) && ThemeStore.Exists(text) && Dialogs.Ask(this, T("Temayı kaydet"), F("\"{0}\" adında bir tema zaten var. Üzerine yazılsın mı?", text), new string[2]
				{
					T("Üzerine yaz"),
					T("Vazgeç")
				}, null, out var _) != 0)
				{
					return false;
				}
				_theme.Name = name;
				if (text != _name)
				{
					_theme.Builtin = null;
					_theme.BuiltinVersion = 0;
				}
			}
			try
			{
				_theme.Save(text);
				_name = text;
				_dirty = false;
				UpdateTitle();
				return true;
			}
			catch (Exception ex)
			{
				Dialogs.Info(this, T("Kaydedilemedi"), ex.Message);
				return false;
			}
		}

		private void PreviewOnScreen()
		{
			if (Save(saveAs: false))
			{
				_app.UseTheme(_name);
			}
		}

		private void Discard()
		{
			if (_dirty)
			{
				if (Dialogs.Ask(this, T("Vazgeç"), T("Kaydedilmemiş değişiklikler silinsin mi?"), new string[2]
				{
					T("Değişiklikleri sil"),
					T("Düzenlemeye devam et")
				}, null, out var _, 1) != 0)
				{
					return;
				}
				_dirty = false;
			}
			Close();
		}

		protected override void OnFormClosing(FormClosingEventArgs e)
		{
			if (_dirty)
			{
				bool isChecked;
				switch (Dialogs.Ask(this, T("Tema düzenleyici"), T("Değişiklikler kaydedilmedi. Kaydetmek ister misiniz?"), new string[3]
				{
					T("Kaydet"),
					T("Kaydetme"),
					T("Vazgeç")
				}, null, out isChecked))
				{
				case 0:
					if (!Save(saveAs: false))
					{
						e.Cancel = true;
						return;
					}
					break;
				default:
					e.Cancel = true;
					return;
				case 1:
					break;
				}
			}
			base.OnFormClosing(e);
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				UiStyle.Changed -= Restyle;
				_timer.Dispose();
				if (_video != null)
				{
					_video.Dispose();
				}
				_canvas.DisposeRenderer();
			}
			base.Dispose(disposing);
		}

		public void BeginChange(string key)
		{
			DateTime now = DateTime.Now;
			if (key != null && key == _lastChangeKey && (now - _lastChangeTime).TotalMilliseconds < 1500.0)
			{
				_lastChangeTime = now;
				return;
			}
			_lastChangeKey = key;
			_lastChangeTime = now;
			_undo.Add(_theme.ToJson());
			if (_undo.Count > 100)
			{
				_undo.RemoveAt(0);
			}
			_redo.Clear();
		}

		public void Changed(bool structure = false)
		{
			_dirty = true;
			UpdateTitle();
			_canvas.Invalidate();
			if (structure)
			{
				RefreshLayers();
			}
			else
			{
				_layers.Invalidate();
			}
		}

		private void Undo()
		{
			if (_undo.Count != 0)
			{
				int sel = ((_canvas.Selected != null) ? _theme.Widgets.IndexOf(_canvas.Selected) : (-1));
				_redo.Add(_theme.ToJson());
				_theme = Theme.FromJson(_undo[_undo.Count - 1]);
				_undo.RemoveAt(_undo.Count - 1);
				AfterHistory(sel);
			}
		}

		private void Redo()
		{
			if (_redo.Count != 0)
			{
				int sel = ((_canvas.Selected != null) ? _theme.Widgets.IndexOf(_canvas.Selected) : (-1));
				_undo.Add(_theme.ToJson());
				_theme = Theme.FromJson(_redo[_redo.Count - 1]);
				_redo.RemoveAt(_redo.Count - 1);
				AfterHistory(sel);
			}
		}

		private void AfterHistory(int sel)
		{
			_lastChangeKey = null;
			_canvas.Selected = ((sel < 0 || sel >= _theme.Widgets.Count) ? null : _theme.Widgets[sel]);
			_dirty = true;
			UpdateTitle();
			RefreshVideo();
			RefreshLayers();
			OnSelectionChanged();
			LayoutCanvas();
		}

		private void AddWidget(string type)
		{
			int num = _theme.Width / 2;
			int num2 = _theme.Height / 2;
			string color = Renderer.ToHex(UiStyle.Accent);
			Widget widget2;
			switch (type)
			{
			default:
				return;
			case "text":
			{
				Widget widget = new Widget();
				widget.Type = "text";
				widget.Text = T("Metin");
				widget.Anchor = "top";
				widget.Size = 28f;
				widget.Color = "#FFFFFF";
				widget.Bold = true;
				widget2 = widget;
				break;
			}
			case "value":
			{
				Widget widget = new Widget();
				widget.Type = "value";
				widget.Key = "cpu.temp";
				widget.Anchor = "top";
				widget.Size = 32f;
				widget.Color = "#FFFFFF";
				widget.Bold = true;
				widget2 = widget;
				break;
			}
			case "bar":
			{
				Widget widget = new Widget();
				widget.Type = "bar";
				widget.Key = "cpu.load";
				widget.W = 240;
				widget.H = 14;
				widget.Color = color;
				widget.Back = "#2C2C2E";
				widget.Radius = 7;
				widget2 = widget;
				break;
			}
			case "ring":
			{
				Widget widget = new Widget();
				widget.Type = "ring";
				widget.Key = "cpu.load";
				widget.W = 140;
				widget.H = 140;
				widget.Thickness = 12;
				widget.Size = 36f;
				widget.Color = color;
				widget.Back = "#2C2C2E";
				widget2 = widget;
				break;
			}
			case "chart":
			{
				Widget widget = new Widget();
				widget.Type = "chart";
				widget.Key = "cpu.load";
				widget.W = 320;
				widget.H = 110;
				widget.Color = color;
				widget.Back = "#1C1C1E";
				widget.Radius = 8;
				widget.Points = 60;
				widget2 = widget;
				break;
			}
			case "spectrum":
			{
				Widget widget = new Widget();
				widget.Type = "spectrum";
				widget.W = 480;
				widget.H = 140;
				widget.Points = 24;
				widget.Segments = 12;
				widget.Radius = 2;
				widget.Color = "#FF9230";
				widget.Color2 = "#FFD600";
				widget2 = widget;
				break;
			}
			case "rect":
			{
				Widget widget = new Widget();
				widget.Type = "rect";
				widget.W = 240;
				widget.H = 120;
				widget.Back = "#1C1C1E";
				widget.Radius = 12;
				widget2 = widget;
				break;
			}
			case "line":
			{
				Widget widget = new Widget();
				widget.Type = "line";
				widget.W = 240;
				widget.H = 0;
				widget.Color = "#3A3A3C";
				widget.Thickness = 2;
				widget2 = widget;
				break;
			}
			case "image":
			{
				string text = PickFile(T("Resim seç"), T("Resimler") + "|*.png;*.jpg;*.jpeg;*.bmp;*.gif");
				if (text == null)
				{
					return;
				}
				string text2 = CopyAsset(text);
				if (text2 == null)
				{
					return;
				}
				int num3 = 200;
				int num4 = 200;
				try
				{
					using (Image image = Image.FromFile(text))
					{
						num3 = image.Width;
						num4 = image.Height;
					}
				}
				catch
				{
				}
				if (num3 > _theme.Width || num4 > _theme.Height)
				{
					double num5 = Math.Min((double)_theme.Width / (double)num3, (double)_theme.Height / (double)num4);
					num3 = (int)((double)num3 * num5);
					num4 = (int)((double)num4 * num5);
				}
				Widget widget = new Widget();
				widget.Type = "image";
				widget.Image = text2;
				widget.W = num3;
				widget.H = num4;
				widget2 = widget;
				break;
			}
			}
			RectangleF rectangleF = _canvas.WidgetBounds(widget2);
			widget2.X = Snap(num - (int)rectangleF.Width / 2);
			widget2.Y = Snap(num2 - (int)rectangleF.Height / 2);
			if (widget2.Anchor == "top" && widget2.Align == "right")
			{
				widget2.X += (int)rectangleF.Width;
			}
			BeginChange(null);
			_theme.Widgets.Add(widget2);
			_canvas.Selected = widget2;
			if (type == "spectrum")
			{
				RefreshVideo();
			}
			Changed(structure: true);
			OnSelectionChanged();
		}

		public int Snap(int v)
		{
			if (!SnapOn)
			{
				return v;
			}
			int gridSize = GridSize;
			return (int)Math.Round((double)v / (double)gridSize) * gridSize;
		}

		private void DeleteSelected()
		{
			Widget selected = _canvas.Selected;
			if (selected != null)
			{
				BeginChange(null);
				_theme.Widgets.Remove(selected);
				_canvas.Selected = null;
				Changed(structure: true);
				OnSelectionChanged();
			}
		}

		private void Duplicate()
		{
			Widget selected = _canvas.Selected;
			if (selected != null)
			{
				BeginChange(null);
				Widget widget = selected.Clone();
				int num = ((!SnapOn) ? 10 : GridSize);
				widget.X += num;
				widget.Y += num;
				_theme.Widgets.Insert(_theme.Widgets.IndexOf(selected) + 1, widget);
				_canvas.Selected = widget;
				Changed(structure: true);
				OnSelectionChanged();
			}
		}

		public void MoveLayer(Widget w, int dir)
		{
			if (w != null)
			{
				int num = _theme.Widgets.IndexOf(w);
				int num2 = num + dir;
				if (num2 >= 0 && num2 < _theme.Widgets.Count)
				{
					BeginChange(null);
					_theme.Widgets.RemoveAt(num);
					_theme.Widgets.Insert(num2, w);
					Changed(structure: true);
				}
			}
		}

		public void ToggleHidden(Widget w)
		{
			if (w != null)
			{
				BeginChange(null);
				w.Hidden = !w.Hidden;
				Changed(structure: true);
			}
		}

		public void SelectWidget(Widget w)
		{
			_canvas.Selected = w;
			OnSelectionChanged();
		}

		public void ShowLayerMenu(Widget w, Control c, Point p)
		{
			ContextMenuStrip contextMenuStrip = new ContextMenuStrip();
			contextMenuStrip.Items.Add(T("Öne getir"), null, delegate
			{
				MoveLayer(w, 1);
			});
			contextMenuStrip.Items.Add(T("Arkaya gönder"), null, delegate
			{
				MoveLayer(w, -1);
			});
			contextMenuStrip.Items.Add((!w.Hidden) ? T("Gizle") : T("Göster"), null, delegate
			{
				ToggleHidden(w);
			});
			contextMenuStrip.Items.Add(T("Çoğalt"), null, delegate
			{
				SelectWidget(w);
				Duplicate();
			});
			contextMenuStrip.Items.Add(new ToolStripSeparator());
			contextMenuStrip.Items.Add(T("Öğeyi sil"), null, delegate
			{
				SelectWidget(w);
				DeleteSelected();
			}).Tag = "danger";
			UiStyle.Menu(contextMenuStrip);
			contextMenuStrip.RightToLeft = RightToLeft;
			contextMenuStrip.Show(c, p);
		}

		protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
		{
			bool flag = base.ActiveControl is TextBoxBase || (base.ActiveControl != null && base.ActiveControl.Parent is KField);
			if (keyData == (Keys.S | Keys.Control))
			{
				Save(saveAs: false);
				return true;
			}
			if (!flag)
			{
				switch (keyData)
				{
				case Keys.Z | Keys.Control:
					Undo();
					return true;
				case Keys.Y | Keys.Control:
				case Keys.Z | Keys.Control | Keys.Shift:
					Redo();
					return true;
				case Keys.D | Keys.Control:
					Duplicate();
					return true;
				case Keys.Up | Keys.Control:
					MoveLayer(_canvas.Selected, 1);
					return true;
				case Keys.Down | Keys.Control:
					MoveLayer(_canvas.Selected, -1);
					return true;
				case Keys.Delete:
					DeleteSelected();
					return true;
				case Keys.Escape:
					_canvas.Selected = null;
					OnSelectionChanged();
					return true;
				case Keys.Add | Keys.Control:
				case Keys.Oemplus | Keys.Control:
					StepZoom(1);
					return true;
				case Keys.Subtract | Keys.Control:
				case Keys.OemMinus | Keys.Control:
					StepZoom(-1);
					return true;
				case Keys.D0 | Keys.Control:
					_zoom = 0f;
					LayoutCanvas();
					return true;
				}
				Widget selected = _canvas.Selected;
				if (selected != null)
				{
					Keys keys = keyData & Keys.KeyCode;
					bool flag2 = (keyData & Keys.Shift) != 0;
					int num = ((!flag2) ? 1 : GridSize);
					int num2;
					switch (keys)
					{
					case Keys.Left:
						num2 = -num;
						break;
					case Keys.Right:
						num2 = num;
						break;
					default:
						num2 = 0;
						break;
					}
					int num3 = num2;
					int num4;
					switch (keys)
					{
					case Keys.Up:
						num4 = -num;
						break;
					case Keys.Down:
						num4 = num;
						break;
					default:
						num4 = 0;
						break;
					}
					int num5 = num4;
					if ((num3 != 0 || num5 != 0) && (keyData & Keys.Control) == 0)
					{
						BeginChange("nudge");
						selected.X += num3;
						selected.Y += num5;
						if (flag2)
						{
							selected.X = Snap(selected.X);
							selected.Y = Snap(selected.Y);
						}
						Changed();
						RefreshPositionFields();
						return true;
					}
				}
			}
			return base.ProcessCmdKey(ref msg, keyData);
		}

		private void RefreshLayers()
		{
			_layers.Reload();
		}

		public static string TypeName(Widget w)
		{
			string value;
			return (!TypeNames.TryGetValue(w.Type ?? string.Empty, out value)) ? (w.Type ?? string.Empty) : T(value);
		}

		public static string Glyph(Widget w)
		{
			string[][] addTypes = AddTypes;
			foreach (string[] array in addTypes)
			{
				if (array[1] == w.Type)
				{
					return array[2];
				}
			}
			return "•";
		}

		public string Describe(Widget w)
		{
			if (!string.IsNullOrEmpty(w.Name))
			{
				return w.Name;
			}
			string text = TypeName(w);
			string text2 = string.Empty;
			if (w.Type == "text")
			{
				text2 = "\"" + T(w.Text ?? string.Empty) + "\"";
			}
			else if (w.Type == "image")
			{
				text2 = Path.GetFileName(w.Image ?? string.Empty);
			}
			else if (!string.IsNullOrEmpty(w.Key))
			{
				Reading reading = Snapshot.Get(w.Key);
				text2 = ((reading == null) ? w.Key : (Lang.SensorText(reading.Group) + ", " + Lang.SensorText(reading.Label)));
			}
			return (text2.Length <= 0) ? text : (text + ": " + text2);
		}

		private void StepZoom(int dir)
		{
			float zoom = _canvas.Zoom;
			float zoom2 = zoom;
			if (dir > 0)
			{
				float[] zooms = Zooms;
				foreach (float num in zooms)
				{
					if (num > zoom + 0.01f)
					{
						zoom2 = num;
						break;
					}
				}
			}
			else
			{
				for (int num2 = Zooms.Length - 1; num2 >= 0; num2--)
				{
					if (Zooms[num2] < zoom - 0.01f)
					{
						zoom2 = Zooms[num2];
						break;
					}
				}
			}
			_zoom = zoom2;
			LayoutCanvas();
		}

		private void LayoutCanvas()
		{
			if (_theme != null && _canvas != null && _canvasHost.ClientSize.Width >= 50)
			{
				float num = _zoom;
				if (num <= 0f)
				{
					float num2 = _canvasHost.ClientSize.Width - 64;
					float num3 = _canvasHost.ClientSize.Height - 64;
					num = Math.Max(0.2f, Math.Min(2f, Math.Min(num2 / (float)_theme.Width, num3 / (float)_theme.Height)));
				}
				_canvas.Zoom = num;
				_canvas.Size = new Size((int)((float)_theme.Width * num), (int)((float)_theme.Height * num));
				int num4 = Math.Max(32, (_canvasHost.ClientSize.Width - _canvas.Width) / 2);
				int num5 = Math.Max(32, (_canvasHost.ClientSize.Height - _canvas.Height) / 2);
				_canvas.Location = new Point(num4 - _canvasHost.HorizontalScroll.Value, num5 - _canvasHost.VerticalScroll.Value);
				_zoomLbl.Text = Math.Round(num * 100f) + "%";
				_canvas.Invalidate();
				_canvasHost.Invalidate();
			}
		}

		public void OnSelectionChanged()
		{
			_layers.Invalidate();
			_layers.EnsureVisible(_canvas.Selected);
			BuildProps();
			_canvas.Invalidate();
			UpdateHint();
		}

		private void UpdateHint()
		{
			string text = T("Sürükleyerek taşıyın, köşelerden boyutlandırın, yön tuşlarıyla 1 piksel kaydırın.");
			string text2 = ((_theme == null || !Renderer.IsAnimated(_theme)) ? text : (text + "  " + T("Hareketli tema: ekran en fazla ~24 kare/sn çizer; geniş renkli alanlar hızı düşürür, siyah alanlar düşürmez.")));
			if (_hint.Text != text2)
			{
				_hint.Text = text2;
			}
		}

		public void RefreshPositionFields()
		{
			foreach (Action posRefresher in _posRefreshers)
			{
				posRefresher();
			}
		}

		private void BuildProps()
		{
			_props.SuspendLayout();
			foreach (Control item in _props.Controls.Cast<Control>().ToList())
			{
				item.Dispose();
			}
			_props.Controls.Clear();
			foreach (Control item2 in _propsFooter.Controls.Cast<Control>().ToList())
			{
				item2.Dispose();
			}
			_propsFooter.Controls.Clear();
			_posRefreshers.Clear();
			_props.AutoScrollPosition = Point.Empty;
			PropBuilder propBuilder = new PropBuilder(this, _props);
			Widget selected = _canvas.Selected;
			if (selected == null)
			{
				BuildThemeProps(propBuilder);
			}
			else
			{
				BuildWidgetProps(propBuilder, selected);
				KButton kButton = Ui.Put(_propsFooter, new KButton(T("Çoğalt")), 20, 16, 150, 40);
				kButton.Click += delegate
				{
					Duplicate();
				};
				KButton kButton2 = Ui.Put(_propsFooter, new KButton(T("Öğeyi sil"), "danger"), 180, 16, 160, 40);
				kButton2.Click += delegate
				{
					DeleteSelected();
				};
			}
			_propsFooter.Visible = selected != null;
			propBuilder.Finish();
			UiStyle.Apply(_props);
			UiStyle.Apply(_propsFooter);
			Panel props = _props;
			Color surface = UiStyle.Surface;
			_propsFooter.BackColor = surface;
			props.BackColor = surface;
			_props.ResumeLayout();
			int height = _right.ClientSize.Height;
			_props.SetBounds(0, 0, _right.ClientSize.Width, height - (_propsFooter.Visible ? 72 : 0));
		}

		private void BuildThemeProps(PropBuilder p)
		{
			p.Title(T("Tema"), T("Bir öğeyi düzenlemek için tuvalde ya da soldaki listede üzerine tıklayın."));
			p.Section(T("Genel"));
			p.Text(T("Ad"), () => _theme.Name, delegate(string v)
			{
				_theme.Name = v;
				UpdateTitle();
			});
			p.Segment(T("Yön"), new string[2]
			{
				T("Yatay"),
				T("Dikey")
			}, () => (_theme.Height > _theme.Width) ? 1 : 0, delegate(int i)
			{
				bool flag = i == 1;
				if (flag != _theme.Height > _theme.Width)
				{
					int width = _theme.Width;
					_theme.Width = _theme.Height;
					_theme.Height = width;
					BeginInvoke((Action)delegate
					{
						LayoutCanvas();
						UpdateTitle();
					});
				}
			});
			p.Font(T("Yazı tipi"), () => _theme.Font, delegate(string v)
			{
				_theme.Font = v;
			});
			p.Section(T("Arka plan"));
			p.Color(T("Renk"), () => _theme.Background, delegate(string v)
			{
				_theme.Background = v;
			});
			p.File(T("Resim"), () => _theme.BackgroundImage, delegate(string v)
			{
				_theme.BackgroundImage = v;
			}, T("Resimler") + "|*.png;*.jpg;*.jpeg;*.bmp");
			p.File(T("Video"), () => _theme.BackgroundVideo, delegate(string v)
			{
				_theme.BackgroundVideo = v;
				RefreshVideo();
			}, T("Videolar") + "|*.mp4;*.m4v;*.mov;*.wmv;*.avi;*.mkv;*.gif");
			p.Choice(T("Videoyu döndür"), new string[5]
			{
				T("Otomatik"),
				"0°",
				"90°",
				"180°",
				"270°"
			}, () => _theme.VideoRotate.HasValue ? (1 + VideoSources.NormRotate(_theme.VideoRotate.Value) / 90) : 0, delegate(int i)
			{
				_theme.VideoRotate = ((i != 0) ? new int?((i - 1) * 90) : null);
				RefreshVideo();
			});
			p.Stepper(T("Video kare hızı (en fazla)"), () => _theme.VideoFps, delegate(double v)
			{
				_theme.VideoFps = (int)v;
			}, 1.0, 30.0, 1.0, string.Empty);
			if (_theme.Source == "ithal")
			{
				p.Note(T("Bu tema bir .turtheme dosyasından aktarıldı."));
			}
		}

		private void BuildWidgetProps(PropBuilder p, Widget w)
		{
			string t = w.Type ?? string.Empty;
			TypeHelp.TryGetValue(t, out var value);
			p.Title(TypeName(w), (value == null) ? null : T(value));
			bool flag = t == "text" || t == "value";
			bool anchored = flag && (w.Anchor == "top" || w.W <= 0);
			if (t == "value" || t == "bar" || t == "ring" || t == "chart")
			{
				p.Section(T("Veri"));
				p.Sensor(T("Sensör"), () => w.Key, delegate(string v)
				{
					w.Key = v;
				});
				if (t == "chart")
				{
					p.Sensor(T("İkinci sensör"), () => w.Key2, delegate(string v)
					{
						w.Key2 = v;
					}, optional: true);
				}
			}
			if (t == "text")
			{
				p.Section(T("Metin"));
				p.Text(T("Yazı"), () => w.Text, delegate(string v)
				{
					w.Text = v;
				}, structure: true);
			}
			if (t == "value")
			{
				p.Text(T("Önek"), () => w.Text, delegate(string v)
				{
					w.Text = ((!string.IsNullOrEmpty(v)) ? v : null);
				});
				p.Text(T("Sonek"), () => w.Suffix, delegate(string v)
				{
					w.Suffix = ((!string.IsNullOrEmpty(v)) ? v : null);
				});
				p.Bool(T("Birimi göster"), () => !w.NoUnit, delegate(bool v)
				{
					w.NoUnit = !v;
				});
				p.Text(T("Biçim (isteğe bağlı)"), () => w.Format, delegate(string v)
				{
					w.Format = ((!string.IsNullOrEmpty(v)) ? v : null);
				});
				p.Note(T("Biçim örnekleri: {0:0} → 63   {0:0.0} GB → 14,2 GB   boş bırakılırsa otomatik."));
			}
			if (flag)
			{
				p.Section(T("Görünüm"));
				p.Font(T("Yazı tipi"), () => w.Font, delegate(string v)
				{
					w.Font = v;
				});
				p.Stepper(T("Boyut"), () => w.Size, delegate(double v)
				{
					w.Size = (float)v;
				}, 4.0, 400.0, 1.0, " px");
				p.Bool(T("Kalın"), () => w.Bold, delegate(bool v)
				{
					w.Bold = v;
				});
				p.Color(T("Renk"), () => w.Color, delegate(string v)
				{
					w.Color = v;
				});
				p.Segment(T("Hizalama"), new string[3]
				{
					T("Sola"),
					T("Ortaya"),
					T("Sağa")
				}, () => (w.Align == "center") ? 1 : ((w.Align == "right") ? 2 : 0), delegate(int i)
				{
					RectangleF before = _canvas.WidgetBounds(w);
					string oldAlign = w.Align ?? "left";
					Widget widget = w;
					object align;
					switch (i)
					{
					case 1:
						align = "center";
						break;
					case 2:
						align = "right";
						break;
					default:
						align = "left";
						break;
					}
					widget.Align = (string)align;
					if (anchored)
					{
						KeepVisualPosition(w, oldAlign, before);
					}
				});
			}
			if (t == "bar" || t == "ring" || t == "chart")
			{
				p.Section(T("Ölçek"));
				p.Number(T("En az"), () => w.Min, delegate(double v)
				{
					w.Min = v;
				});
				p.Number(T("En çok"), () => w.Max, delegate(double v)
				{
					w.Max = v;
				});
				if (t == "chart")
				{
					p.Bool(T("Ölçeği otomatik ayarla"), () => w.AutoMax, delegate(bool v)
					{
						w.AutoMax = v;
					});
					p.Stepper(T("Gösterilen nokta"), () => w.Points, delegate(double v)
					{
						w.Points = (int)v;
					}, 2.0, 120.0, 5.0, string.Empty);
				}
			}
			if (t == "bar" || t == "ring")
			{
				p.Section(T("Görünüm"));
				p.Color(T("Dolgu rengi"), () => w.Color, delegate(string v)
				{
					w.Color = v;
				});
				p.Color(T("Geçiş rengi"), () => w.Color2, delegate(string v)
				{
					w.Color2 = v;
				}, allowEmpty: true);
				p.Color(T("Arka plan"), () => w.Back, delegate(string v)
				{
					w.Back = v;
				}, allowEmpty: true);
				if (t == "bar")
				{
					p.Choice(T("Dolma yönü"), new string[4]
					{
						T("Soldan sağa"),
						T("Sağdan sola"),
						T("Yukarıdan aşağı"),
						T("Aşağıdan yukarı")
					}, () => Math.Max(0, Math.Min(3, w.Direction)), delegate(int i)
					{
						w.Direction = i;
					});
					p.Stepper(T("Köşe yuvarlaklığı"), () => w.Radius, delegate(double v)
					{
						w.Radius = (int)v;
					}, 0.0, 200.0, 1.0, " px");
					p.Bool(T("Düz uçlar"), () => w.Flat, delegate(bool v)
					{
						w.Flat = v;
					});
				}
				else
				{
					p.Stepper(T("Kalınlık"), () => w.Thickness, delegate(double v)
					{
						w.Thickness = (int)v;
					}, 1.0, 200.0, 1.0, " px");
					p.Stepper(T("Başlangıç açısı"), () => w.Start, delegate(double v)
					{
						w.Start = (float)v;
					}, -360.0, 360.0, 5.0, "°");
					p.Stepper(T("Yay açısı"), () => w.Sweep, delegate(double v)
					{
						w.Sweep = (float)v;
					}, 10.0, 360.0, 5.0, "°");
					p.Bool(T("Ortada değer gösterme, uçlar düz"), () => w.Flat, delegate(bool v)
					{
						w.Flat = v;
					});
					p.Stepper(T("Ortadaki yazı boyutu"), () => w.Size, delegate(double v)
					{
						w.Size = (float)v;
					}, 4.0, 300.0, 1.0, " px");
				}
			}
			if (t == "value" || t == "bar" || t == "ring")
			{
				p.Section(T("Uyarı renkleri"));
				p.OptNumber(T("Uyarı eşiği"), () => w.Warn, delegate(double? v)
				{
					w.Warn = v;
				});
				p.Color(T("Uyarı rengi"), () => w.WarnColor, delegate(string v)
				{
					w.WarnColor = v;
				});
				p.OptNumber(T("Kritik eşik"), () => w.Crit, delegate(double? v)
				{
					w.Crit = v;
				});
				p.Color(T("Kritik rengi"), () => w.CritColor, delegate(string v)
				{
					w.CritColor = v;
				});
			}
			if (t == "chart")
			{
				p.Section(T("Görünüm"));
				p.Color(T("Çizgi rengi"), () => w.Color, delegate(string v)
				{
					w.Color = v;
				});
				p.Color(T("İkinci çizgi rengi"), () => w.Color2, delegate(string v)
				{
					w.Color2 = v;
				}, allowEmpty: true);
				p.Color(T("Arka plan"), () => w.Back, delegate(string v)
				{
					w.Back = v;
				}, allowEmpty: true);
				p.Color(T("Kenarlık"), () => w.Border, delegate(string v)
				{
					w.Border = v;
				}, allowEmpty: true);
				p.Stepper(T("Köşe yuvarlaklığı"), () => w.Radius, delegate(double v)
				{
					w.Radius = (int)v;
				}, 0.0, 200.0, 1.0, " px");
			}
			if (t == "spectrum")
			{
				p.Section(T("Görünüm"));
				p.Stepper(T("Çubuk sayısı"), () => (w.Points > 0) ? w.Points : 24, delegate(double v)
				{
					w.Points = (int)v;
				}, 4.0, 64.0, 1.0, string.Empty);
				p.Stepper(T("Bölme sayısı"), () => w.Segments, delegate(double v)
				{
					w.Segments = (int)v;
				}, 0.0, 40.0, 1.0, string.Empty);
				p.Stepper(T("Çubuk aralığı"), () => Math.Round(w.Gap * 100.0), delegate(double v)
				{
					w.Gap = v / 100.0;
				}, 0.0, 80.0, 5.0, " %");
				p.Note(T("Bölme 0 ise düz çubuk. Bölmeli, ince ve alçak çubuklar ekranda daha akıcı güncellenir."));
				p.Color(T("Alt renk"), () => w.Color, delegate(string v)
				{
					w.Color = v;
				});
				p.Color(T("Üst renk"), () => w.Color2, delegate(string v)
				{
					w.Color2 = v;
				}, allowEmpty: true);
				p.Color(T("Arka plan"), () => w.Back, delegate(string v)
				{
					w.Back = v;
				}, allowEmpty: true);
				p.Stepper(T("Köşe yuvarlaklığı"), () => w.Radius, delegate(double v)
				{
					w.Radius = (int)v;
				}, 0.0, 20.0, 1.0, " px");
			}
			if (t == "rect")
			{
				p.Section(T("Görünüm"));
				p.Color(T("Dolgu"), () => w.Back ?? w.Color, delegate(string v)
				{
					w.Back = v;
				});
				p.Color(T("Geçiş rengi (alta doğru)"), () => w.Color2, delegate(string v)
				{
					w.Color2 = v;
				}, allowEmpty: true);
				p.Color(T("Kenarlık"), () => w.Border, delegate(string v)
				{
					w.Border = v;
				}, allowEmpty: true);
				p.Stepper(T("Kenarlık kalınlığı"), () => w.Thickness, delegate(double v)
				{
					w.Thickness = (int)v;
				}, 1.0, 20.0, 1.0, " px");
				p.Stepper(T("Köşe yuvarlaklığı"), () => w.Radius, delegate(double v)
				{
					w.Radius = (int)v;
				}, 0.0, 400.0, 1.0, " px");
			}
			if (t == "line")
			{
				p.Section(T("Görünüm"));
				p.Color(T("Renk"), () => w.Color, delegate(string v)
				{
					w.Color = v;
				});
				p.Stepper(T("Kalınlık"), () => w.Thickness, delegate(double v)
				{
					w.Thickness = (int)v;
				}, 1.0, 50.0, 1.0, " px");
			}
			if (t == "image")
			{
				p.Section(T("Resim"));
				p.File(T("Dosya"), () => w.Image, delegate(string v)
				{
					w.Image = v;
				}, T("Resimler") + "|*.png;*.jpg;*.jpeg;*.bmp;*.gif");
				p.Button(T("Gerçek boyuta getir"), delegate
				{
					try
					{
						string filename = ThemeStore.Resolve(w.Image);
						using (Image image = Image.FromFile(filename))
						{
							w.W = image.Width;
							w.H = image.Height;
						}
						RefreshPositionFields();
					}
					catch
					{
					}
				});
			}
			p.Section(T("Konum ve boyut"));
			if (!anchored && t != "line")
			{
				_posRefreshers.Add(p.Position(() => w.X, delegate(int v)
				{
					w.X = v;
				}, () => w.Y, delegate(int v)
				{
					w.Y = v;
				}, () => w.W, delegate(int v)
				{
					w.W = v;
					if (t == "ring")
					{
						w.H = v;
					}
				}, () => w.H, delegate(int v)
				{
					w.H = v;
					if (t == "ring")
					{
						w.W = v;
					}
				}));
			}
			else
			{
				_posRefreshers.Add(p.Position(() => w.X, delegate(int v)
				{
					w.X = v;
				}, () => w.Y, delegate(int v)
				{
					w.Y = v;
				}, null, null, null, null));
			}
			p.Text(T("Listedeki adı"), () => w.Name, delegate(string v)
			{
				w.Name = ((!string.IsNullOrEmpty(v)) ? v : null);
			}, structure: false, full: true);
			p.Bool(T("Gizli"), () => w.Hidden, delegate(bool v)
			{
				w.Hidden = v;
			}, structure: true);
		}

		private void KeepVisualPosition(Widget w, string oldAlign, RectangleF before)
		{
			float x = before.X;
			float width = before.Width;
			w.X = (int)Math.Round((w.Align == "right") ? (x + width) : ((!(w.Align == "center")) ? x : (x + width / 2f)));
			RefreshPositionFields();
		}

		private string PickFile(string title, string filter)
		{
			OpenFileDialog openFileDialog = new OpenFileDialog();
			openFileDialog.Title = title;
			openFileDialog.Filter = filter + "|" + T("Tüm dosyalar") + "|*.*";
			using (OpenFileDialog openFileDialog2 = openFileDialog)
			{
				return (openFileDialog2.ShowDialog(this) != DialogResult.OK) ? null : openFileDialog2.FileName;
			}
		}

		public string CopyAsset(string file)
		{
			try
			{
				string text = Theme.SafeName(_name ?? _theme.Name ?? "tema");
				string text2 = text + ".files";
				string text3 = ThemeStore.AssetDir(text, (!string.IsNullOrEmpty(_theme.Builtin)) ? "builtin" : ((!(_theme.Source == "ithal")) ? null : "ithal"));
				Directory.CreateDirectory(text3);
				string text4 = ThemeStore.MakeRelative(file);
				if (text4 != null)
				{
					return text4;
				}
				string fileName = Path.GetFileName(file);
				string text5 = Path.Combine(text3, fileName);
				int num = 1;
				while (File.Exists(text5) && new FileInfo(text5).Length != new FileInfo(file).Length)
				{
					text5 = Path.Combine(text3, Path.GetFileNameWithoutExtension(fileName) + "_" + num++ + Path.GetExtension(fileName));
				}
				if (!File.Exists(text5))
				{
					File.Copy(file, text5);
				}
				return text2 + "/" + Path.GetFileName(text5);
			}
			catch (Exception ex)
			{
				Dialogs.Info(this, T("Dosya kopyalanamadı"), ex.Message);
				return null;
			}
		}

		public string PickAsset(string filter)
		{
			string text = PickFile(T("Dosya seç"), filter);
			return (text != null) ? CopyAsset(text) : null;
		}

		public IEnumerable<string> FontNames()
		{
			SortedSet<string> sortedSet = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (string item in Renderer.PrivateFontNames())
			{
				sortedSet.Add(item);
			}
			try
			{
				FontFamily[] families = new InstalledFontCollection().Families;
				foreach (FontFamily fontFamily in families)
				{
					sortedSet.Add(fontFamily.Name);
				}
				return sortedSet;
			}
			catch
			{
				return sortedSet;
			}
		}
	}
}
