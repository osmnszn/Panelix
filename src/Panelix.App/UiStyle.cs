using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Panelix.Theming;
using Microsoft.Win32;

namespace Panelix.App
{
	public static class UiStyle
	{
		private sealed class Pal
		{
			public string bg;

			public string nav;

			public string navText;

			public string navFore;

			public string navIcon;

			public string navActive;

			public string surface;

			public string raised;

			public string line;

			public string text;

			public string muted;

			public string ok;

			public string bad;

			public string warnBack;

			public string warnFore;

			public string accent;

			public string accentFore;

			public bool dark;
		}

		private sealed class DarkToolStripRenderer : ToolStripProfessionalRenderer
		{
			private sealed class Colors : ProfessionalColorTable
			{
				public override Color ToolStripDropDownBackground => Surface;

				public override Color MenuBorder => Border;

				public override Color MenuItemBorder => NavActive;

				public override Color MenuItemSelected => NavActive;

				public override Color ImageMarginGradientBegin => Surface;

				public override Color ImageMarginGradientMiddle => Surface;

				public override Color ImageMarginGradientEnd => Surface;

				public override Color SeparatorDark => Border;

				public override Color SeparatorLight => Surface;

				public override Color ToolStripGradientBegin => Surface;

				public override Color ToolStripGradientMiddle => Surface;

				public override Color ToolStripGradientEnd => Surface;

				public override Color ButtonSelectedHighlight => NavActive;

				public override Color ButtonSelectedGradientBegin => NavActive;

				public override Color ButtonSelectedGradientEnd => NavActive;

				public override Color ButtonSelectedBorder => Accent;

				public override Color ButtonPressedGradientBegin => Border;

				public override Color ButtonPressedGradientEnd => Border;

				public override Color ButtonCheckedGradientBegin => NavActive;

				public override Color ButtonCheckedGradientEnd => NavActive;
			}

			public DarkToolStripRenderer()
				: base(new Colors())
			{
				base.RoundedEdges = false;
			}

			protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
			{
				e.TextColor = ((!e.Item.Enabled) ? Sub : Fore);
				base.OnRenderItemText(e);
			}
		}

		public static Color Back;

		public static Color Surface;

		public static Color Surface2;

		public static Color Fore;

		public static Color Sub;

		public static Color Accent;

		public static Color AccentFore;

		public static Color Border;

		public static Color Input;

		public static Color Ok;

		public static Color Bad;

		public static Color WarnBack;

		public static Color WarnFore;

		public static Color Nav;

		public static Color NavText;

		public static Color NavActive;

		public static Color Raised;

		public static Color CardLine;

		public static Color Link;

		public static Color AccentLine;

		public static Color NavFore;

		public static Color NavIcon;

		public static Color NavCard;

		public static Color Hover;

		public static int Radius;

		public static int CardRadius;

		public static string AccentChoice;

		public static readonly string[][] Accents;

		private static readonly Dictionary<string, Pal> P;

		private static PrivateFontCollection _pfc;

		private static readonly Dictionary<string, FontFamily> _fam;

		private static readonly bool OnMono;

		private static readonly Dictionary<string, Font> _fonts;

		private static readonly Dictionary<string, bool> _installed;

		public static bool Dark { get; private set; }

		public static string Mode { get; private set; }

		public static event Action Changed;

		static UiStyle()
		{
			Radius = 8;
			CardRadius = 12;
			AccentChoice = "#FFD600";
			Accents = new string[6][]
			{
				new string[2] { "#FFD600", "#A16A00" },
				new string[2] { "#FF9230", "#C55300" },
				new string[2] { "#00DAC3", "#008575" },
				new string[2] { "#3CD3FE", "#007EAE" },
				new string[2] { "#6D7CFF", "#564ADE" },
				new string[2] { "#FF375F", "#E7124D" }
			};
			P = BuildPalettes();
			_fam = new Dictionary<string, FontFamily>();
			OnMono = Type.GetType("Mono.Runtime") != null;
			_fonts = new Dictionary<string, Font>();
			_installed = new Dictionary<string, bool>();
			Set("koyu");
		}

		public static bool SystemPrefersDark()
		{
			try
			{
				using (RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize"))
				{
					object obj = registryKey?.GetValue("AppsUseLightTheme");
					return obj is int && (int)obj == 0;
				}
			}
			catch
			{
				return true;
			}
		}

		private static Color H(string hex)
		{
			return ColorTranslator.FromHtml(hex);
		}

		private static Color Mix(Color a, Color b, double t)
		{
			return Color.FromArgb((int)((double)(int)a.R + (double)(b.R - a.R) * t), (int)((double)(int)a.G + (double)(b.G - a.G) * t), (int)((double)(int)a.B + (double)(b.B - a.B) * t));
		}

		private static Pal Dk(string bg, string nav, string surface, string raised, string text, string muted, string navText)
		{
			Pal pal = new Pal();
			pal.bg = bg;
			pal.nav = nav;
			pal.surface = surface;
			pal.raised = raised;
			pal.line = raised;
			pal.text = text;
			pal.muted = muted;
			pal.navText = navText;
			pal.ok = "#30D158";
			pal.bad = "#FF6961";
			pal.warnBack = "#3A3214";
			pal.warnFore = "#FFD60A";
			pal.dark = true;
			return pal;
		}

		private static Dictionary<string, Pal> BuildPalettes()
		{
			Dictionary<string, Pal> dictionary = new Dictionary<string, Pal>();
			dictionary["koyu"] = Dk("#1C1C1E", "#232326", "#2C2C2E", "#3A3A3C", "#F5F5F7", "#A1A1A6", "#D1D1D6");
			dictionary["lacivert"] = Dk("#121826", "#172033", "#1E2840", "#2A3654", "#EEF2F8", "#A3B1C7", "#C8D2E2");
			dictionary["oled"] = Dk("#000000", "#0B0B0C", "#141416", "#232326", "#F5F5F7", "#98989D", "#C7C7CC");
			dictionary["mor"] = Dk("#170E2E", "#1F1340", "#2A1A52", "#3A2770", "#F3EEFF", "#B9A9DE", "#CFC3EE");
			Pal pal = Dk("#071F1B", "#0A2A25", "#0F3730", "#174A41", "#ECFFFA", "#9CCFC3", "#BFE3DA");
			pal.ok = "#4AD968";
			dictionary["zumrut"] = pal;
			Pal pal2 = Dk("#230B14", "#2E0F1B", "#3D1426", "#561D35", "#FFF0F4", "#D7A6B6", "#E8C3CF");
			pal2.accent = "#FF9230";
			pal2.bad = "#FF8A8A";
			dictionary["bordo"] = pal2;
			Pal pal3 = Dk("#1C1C1E", "#FFD600", "#2C2C2E", "#3A3A3C", "#F5F5F7", "#A1A1A6", "#3D3200");
			pal3.navFore = "#1A1500";
			pal3.navIcon = "#1A1500";
			pal3.navActive = "#E3BE00";
			pal3.accent = "#FFD600";
			dictionary["sari-kenar"] = pal3;
			dictionary["acik"] = new Pal
			{
				bg = "#F2F2F7",
				nav = "#E9E9EE",
				surface = "#FFFFFF",
				raised = "#E5E5EA",
				line = "#D8D8DD",
				text = "#1C1C1E",
				muted = "#636366",
				navText = "#3A3A3C",
				ok = "#248A3D",
				bad = "#D70015",
				warnBack = "#FFF4CC",
				warnFore = "#6B4A00",
				dark = false
			};
			dictionary["gunes"] = new Pal
			{
				bg = "#FFF7D1",
				nav = "#FFE873",
				surface = "#FFFDF3",
				raised = "#FFF0B0",
				line = "#F0DC8A",
				text = "#2A2100",
				muted = "#6B5A1E",
				navText = "#4A3C00",
				navFore = "#2A2100",
				navIcon = "#2A2100",
				navActive = "#F5D94F",
				ok = "#1E7A34",
				bad = "#C4001A",
				warnBack = "#FFE9A8",
				warnFore = "#5C3D00",
				accent = "#C55300",
				accentFore = "#FFFFFF",
				dark = false
			};
			dictionary["gokyuzu"] = new Pal
			{
				bg = "#E8F6FF",
				nav = "#CDEBFF",
				surface = "#FFFFFF",
				raised = "#DDF0FF",
				line = "#C6E2F5",
				text = "#0B2233",
				muted = "#49657A",
				navText = "#1F3A4E",
				ok = "#1E7A34",
				bad = "#C4001A",
				warnBack = "#FFF4CC",
				warnFore = "#6B4A00",
				accent = "#007EAE",
				accentFore = "#FFFFFF",
				dark = false
			};
			return dictionary;
		}

		public static string MigrateMode(string m)
		{
			switch (m)
			{
			case "koyugri":
				return "koyu";
			case "gri":
				return "acik";
			default:
				return m;
			}
		}

		public static Color[] PreviewColors(string mode)
		{
			if (!P.TryGetValue(mode, out var value))
			{
				value = P["koyu"];
			}
			string hex = value.accent ?? AccentChoice;
			return new Color[7]
			{
				H(value.bg),
				H(value.nav),
				H(value.surface),
				H(value.muted),
				H(value.line),
				H(hex),
				H(value.navFore ?? value.navText)
			};
		}

		public static bool HasOwnAccent(string mode)
		{
			Pal value;
			return P.TryGetValue(mode, out value) && value.accent != null;
		}

		public static void Set(string mode)
		{
			mode = MigrateMode(mode);
			if (mode == "sistem" || mode == null || !P.ContainsKey(mode))
			{
				mode = ((!SystemPrefersDark()) ? "acik" : "koyu");
			}
			Mode = mode;
			Pal pal = P[mode];
			Dark = pal.dark;
			Back = H(pal.bg);
			Nav = H(pal.nav);
			NavText = H(pal.navText);
			Surface = H(pal.surface);
			Raised = H(pal.raised);
			Surface2 = Raised;
			CardLine = Surface;
			Border = H(pal.line);
			Fore = H(pal.text);
			Sub = H(pal.muted);
			string text = pal.accent ?? AccentChoice ?? "#FFD600";
			Accent = H(text);
			Renderer.Accent = text;
			AccentFore = H(pal.accentFore ?? "#141414");
			string hex = text;
			if (!pal.dark && pal.accent == null)
			{
				string[][] accents = Accents;
				foreach (string[] array in accents)
				{
					if (string.Equals(array[0], text, StringComparison.OrdinalIgnoreCase))
					{
						hex = array[1];
					}
				}
			}
			AccentLine = H(hex);
			Link = AccentLine;
			NavFore = H(pal.navFore ?? pal.text);
			NavIcon = ((pal.navIcon == null) ? AccentLine : H(pal.navIcon));
			NavActive = ((pal.navActive == null) ? Mix(Nav, Accent, (!pal.dark) ? 0.22 : 0.18) : H(pal.navActive));
			Ok = H(pal.ok);
			Bad = H(pal.bad);
			WarnBack = H(pal.warnBack);
			WarnFore = H(pal.warnFore);
			Input = ((!pal.dark) ? Color.White : Raised);
			Hover = Mix(Surface, Fore, (!pal.dark) ? 0.05 : 0.08);
			NavCard = ((pal.navFore == null) ? Surface : Mix(Nav, Color.Black, 0.08));
			Radius = 8;
			CardRadius = 12;
			UiStyle.Changed?.Invoke();
		}

		public static void SetAccent(string hex)
		{
			if (!string.IsNullOrEmpty(hex))
			{
				AccentChoice = hex;
				Set(Mode);
			}
		}

		[DllImport("gdi32.dll")]
		private static extern IntPtr AddFontMemResourceEx(IntPtr pbFont, uint cbFont, IntPtr pdv, ref uint pcFonts);

		private static void LoadFonts()
		{
			if (_pfc != null)
			{
				return;
			}
			_pfc = new PrivateFontCollection();
			try
			{
				Assembly assembly = typeof(UiStyle).Assembly;
				string[] manifestResourceNames = assembly.GetManifestResourceNames();
				foreach (string text in manifestResourceNames)
				{
					if (!text.StartsWith("Panelix.Fonts."))
					{
						continue;
					}
					using (Stream stream = assembly.GetManifestResourceStream(text))
					{
						using (MemoryStream memoryStream = new MemoryStream())
						{
							stream.CopyTo(memoryStream);
							byte[] array = memoryStream.ToArray();
							IntPtr intPtr = Marshal.AllocCoTaskMem(array.Length);
							Marshal.Copy(array, 0, intPtr, array.Length);
							_pfc.AddMemoryFont(intPtr, array.Length);
							uint pcFonts = 0u;
							try
							{
								AddFontMemResourceEx(intPtr, (uint)array.Length, IntPtr.Zero, ref pcFonts);
							}
							catch
							{
							}
						}
					}
				}
				FontFamily[] families = _pfc.Families;
				foreach (FontFamily fontFamily in families)
				{
					_fam[fontFamily.Name] = fontFamily;
				}
			}
			catch
			{
			}
		}

		private static FontFamily Fam(string name)
		{
			if (OnMono)
			{
				try
				{
					return new FontFamily(name);
				}
				catch
				{
					return null;
				}
			}
			LoadFonts();
			if (_fam.TryGetValue(name, out var value))
			{
				return value;
			}
			return null;
		}

		private static string ScriptFamily()
		{
			switch (Lang.Code)
			{
			case "zh":
				return "Microsoft YaHei UI";
			case "hi":
			case "bn":
				return "Nirmala UI";
			case "ar":
				return "Segoe UI";
			default:
				return null;
			}
		}

		public static Font F(float px, int weight = 0)
		{
			return Get("b", px, weight);
		}

		public static Font D(float px, int weight = 3)
		{
			return Get("d", px, weight);
		}

		private static bool Installed(string name)
		{
			if (_installed.TryGetValue(name, out var value))
			{
				return value;
			}
			try
			{
				using (FontFamily fontFamily = new FontFamily(name))
				{
					value = string.Equals(fontFamily.Name, name, StringComparison.OrdinalIgnoreCase);
				}
			}
			catch
			{
				value = false;
			}
			_installed[name] = value;
			return value;
		}

		private static Font Get(string kind, float px, int weight)
		{
			string key = kind + px + "/" + weight + "/" + Lang.Code;
			if (_fonts.TryGetValue(key, out var value))
			{
				return value;
			}
			string text = ScriptFamily();
			try
			{
				if (text != null)
				{
					value = new Font(text, px, (weight >= 2) ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
				}
				else
				{
					object obj;
					if (kind == "d")
					{
						obj = ((weight >= 3) ? new string[2] { "Segoe UI Variable Display", "Segoe UI" } : new string[3] { "Segoe UI Variable Display Semib", "Segoe UI Semibold", "Segoe UI" });
					}
					else
					{
						switch (weight)
						{
						case 0:
							obj = new string[2] { "Segoe UI Variable Text", "Segoe UI" };
							break;
						case 1:
							obj = new string[3] { "Segoe UI Variable Text Semiligh", "Segoe UI Variable Text", "Segoe UI" };
							break;
						case 2:
							obj = new string[3] { "Segoe UI Variable Text Semibold", "Segoe UI Semibold", "Segoe UI" };
							break;
						default:
							obj = new string[2] { "Segoe UI Variable Text", "Segoe UI" };
							break;
						}
					}
					string[] array = (string[])obj;
					string[] array2 = array;
					foreach (string text2 in array2)
					{
						if (Installed(text2))
						{
							bool flag = (kind == "d" && weight >= 3) || (kind != "d" && weight >= 3) || (weight == 2 && text2 == "Segoe UI");
							value = new Font(text2, px, flag ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
							break;
						}
					}
					if (value == null && OnMono)
					{
						FontFamily fontFamily = Fam((kind == "d") ? "Barlow Semi Condensed" : ((weight != 2) ? "Barlow" : "Barlow SemiBold"));
						if (fontFamily != null)
						{
							value = new Font(fontFamily, px, ((weight >= 3 || kind == "d") && fontFamily.IsStyleAvailable(FontStyle.Bold)) ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
						}
					}
				}
			}
			catch
			{
				value = null;
			}
			if (value == null)
			{
				try
				{
					value = new Font("Segoe UI", px, (weight >= 2) ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
				}
				catch
				{
					value = new Font(FontFamily.GenericSansSerif, px, (weight >= 2) ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
				}
			}
			_fonts[key] = value;
			return value;
		}

		[DllImport("dwmapi.dll")]
		private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

		[DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
		private static extern int SetWindowTheme(IntPtr hwnd, string app, string idList);

		public static void TitleBar(Form f)
		{
			try
			{
				if (f.IsHandleCreated)
				{
					int value = (Dark ? 1 : 0);
					if (DwmSetWindowAttribute(f.Handle, 20, ref value, 4) != 0)
					{
						DwmSetWindowAttribute(f.Handle, 19, ref value, 4);
					}
					int value2 = ColorTranslator.ToWin32(Nav);
					DwmSetWindowAttribute(f.Handle, 35, ref value2, 4);
				}
			}
			catch
			{
			}
		}

		public static void ScrollTheme(Control c)
		{
			try
			{
				if (c.IsHandleCreated)
				{
					SetWindowTheme(c.Handle, (!Dark) ? "Explorer" : "DarkMode_Explorer", null);
					return;
				}
				c.HandleCreated += delegate
				{
					try
					{
						SetWindowTheme(c.Handle, (!Dark) ? "Explorer" : "DarkMode_Explorer", null);
					}
					catch
					{
					}
				};
			}
			catch
			{
			}
		}

		public static void Apply(Control root)
		{
			if (root is Form form)
			{
				form.BackColor = Back;
				form.ForeColor = Fore;
				TitleBar(form);
				if (form.Font == null || form.Font.Name == "Microsoft Sans Serif")
				{
					form.Font = F(15f);
				}
			}
			Paint(root);
		}

		private static void Paint(Control c)
		{
			string text = c.Tag as string;
			if (c is IThemed)
			{
				((IThemed)c).Restyle();
			}
			else if (!(c is Button) || (!(text == "nav") && !(text == "keep")))
			{
				if (c is Button)
				{
					Button button = (Button)c;
					button.FlatStyle = FlatStyle.Flat;
					button.UseVisualStyleBackColor = false;
					bool flag = text == "accent";
					button.BackColor = ((!flag) ? Raised : Accent);
					button.ForeColor = ((!flag) ? Fore : AccentFore);
					button.FlatAppearance.BorderColor = ((!flag) ? Border : Accent);
					button.FlatAppearance.MouseOverBackColor = ((!flag) ? NavActive : ControlPaint.Light(Accent, 0.2f));
					button.FlatAppearance.MouseDownBackColor = ((!flag) ? Border : ControlPaint.Dark(Accent, 0.05f));
					button.Cursor = Cursors.Hand;
				}
				else if (c is TextBox || c is NumericUpDown || c is RichTextBox)
				{
					c.BackColor = Input;
					c.ForeColor = Fore;
					if (c is TextBox)
					{
						((TextBox)c).BorderStyle = BorderStyle.FixedSingle;
					}
					if (c is NumericUpDown)
					{
						((NumericUpDown)c).BorderStyle = BorderStyle.FixedSingle;
					}
				}
				else if (c is ComboBox)
				{
					ComboBox comboBox = (ComboBox)c;
					comboBox.FlatStyle = FlatStyle.Flat;
					comboBox.BackColor = Input;
					comboBox.ForeColor = Fore;
					ScrollTheme(comboBox);
				}
				else if (c is ListView)
				{
					ListView lv = (ListView)c;
					lv.BackColor = Surface;
					lv.ForeColor = Fore;
					lv.BorderStyle = BorderStyle.None;
					ScrollTheme(lv);
					if (lv.View == View.Details && (!(lv.Tag is string) || !((string)lv.Tag == "styled")))
					{
						lv.Tag = "styled";
						lv.OwnerDraw = true;
						lv.DrawColumnHeader += delegate(object s, DrawListViewColumnHeaderEventArgs e)
						{
							using (SolidBrush brush = new SolidBrush(Surface))
							{
								e.Graphics.FillRectangle(brush, e.Bounds);
							}
							using (Pen pen = new Pen(Border))
							{
								e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
							}
							TextFormatFlags textFormatFlags = TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | ((lv.RightToLeft == RightToLeft.Yes) ? (TextFormatFlags.Right | TextFormatFlags.RightToLeft) : TextFormatFlags.Default);
							if (e.Header.TextAlign == HorizontalAlignment.Right)
							{
								textFormatFlags = (textFormatFlags & (TextFormatFlags)(-1)) | TextFormatFlags.Right;
							}
							TextRenderer.DrawText(e.Graphics, e.Header.Text, F(14f), Rectangle.Inflate(e.Bounds, -8, 0), Sub, textFormatFlags);
						};
						Action fill = delegate
						{
							try
							{
								if (lv.Columns.Count > 0)
								{
									lv.Columns[lv.Columns.Count - 1].Width = -2;
								}
							}
							catch
							{
							}
						};
						lv.SizeChanged += delegate
						{
							fill();
						};
						lv.HandleCreated += delegate
						{
							fill();
						};
						fill();
						lv.DrawItem += delegate(object s, DrawListViewItemEventArgs e)
						{
							e.DrawDefault = true;
						};
						lv.DrawSubItem += delegate(object s, DrawListViewSubItemEventArgs e)
						{
							e.DrawDefault = true;
						};
					}
				}
				else if (c is ListBox || c is CheckedListBox)
				{
					c.BackColor = Surface;
					c.ForeColor = Fore;
					((ListBox)c).BorderStyle = BorderStyle.None;
					ScrollTheme(c);
				}
				else if (c is PropertyGrid)
				{
					PropertyGrid propertyGrid = (PropertyGrid)c;
					propertyGrid.BackColor = Surface;
					propertyGrid.ViewBackColor = Surface;
					propertyGrid.ViewForeColor = Fore;
					propertyGrid.LineColor = Raised;
					propertyGrid.CategoryForeColor = Fore;
					propertyGrid.HelpBackColor = Surface;
					propertyGrid.HelpForeColor = Sub;
					propertyGrid.CommandsBackColor = Surface;
				}
				else if (c is Label || c is CheckBox || c is RadioButton || c is GroupBox)
				{
					Color foreColor;
					switch (text)
					{
					case "sub":
						foreColor = Sub;
						break;
					case "warn":
						foreColor = WarnFore;
						break;
					case "link":
						foreColor = Link;
						break;
					case "ok":
						foreColor = Ok;
						break;
					case "bad":
						foreColor = Bad;
						break;
					case "navfore":
						foreColor = NavFore;
						break;
					case "navsub":
						foreColor = NavText;
						break;
					case "accent":
						foreColor = Accent;
						break;
					default:
						foreColor = Fore;
						break;
					}
					c.ForeColor = foreColor;
					if (text == "warn")
					{
						c.BackColor = WarnBack;
					}
					else if (c.Parent != null && !(c is GroupBox))
					{
						c.BackColor = InheritBack(c);
					}
					if (c is CheckBox)
					{
						((CheckBox)c).FlatStyle = FlatStyle.Standard;
					}
				}
				else if (c is TrackBar)
				{
					c.BackColor = InheritBack(c);
				}
				else if (!(c is PictureBox))
				{
					if (c is Panel || c is TableLayoutPanel || c is FlowLayoutPanel || c is SplitContainer || c is UserControl)
					{
						switch (text)
						{
						case "surface":
							c.BackColor = Surface;
							break;
						case "surface2":
							c.BackColor = Raised;
							break;
						case "nav":
							c.BackColor = Nav;
							break;
						case "warn":
							c.BackColor = WarnBack;
							c.ForeColor = WarnFore;
							break;
						default:
							if (text.StartsWith("keep"))
							{
								break;
							}
							goto case null;
						case null:
							c.BackColor = InheritBack(c);
							break;
						}
						if (text != "warn")
						{
							c.ForeColor = Fore;
						}
						if (c is ScrollableControl && ((ScrollableControl)c).AutoScroll)
						{
							ScrollTheme(c);
						}
					}
					else if (c is ToolStrip)
					{
						ToolStrip toolStrip = (ToolStrip)c;
						toolStrip.BackColor = Surface;
						toolStrip.ForeColor = Fore;
						toolStrip.Renderer = new DarkToolStripRenderer();
					}
				}
			}
			foreach (Control control in c.Controls)
			{
				Paint(control);
			}
		}

		public static Color InheritBack(Control c)
		{
			for (Control parent = c.Parent; parent != null; parent = parent.Parent)
			{
				if (parent is Card card)
				{
					return card.FillColor;
				}
				switch (parent.Tag as string)
				{
				case "surface":
					return Surface;
				case "surface2":
					return Raised;
				case "nav":
					return Nav;
				case "warn":
					return WarnBack;
				}
				if (parent is PanelDialog)
				{
					return Surface;
				}
				if (parent is Form)
				{
					return Back;
				}
			}
			return Back;
		}

		public static void Menu(ToolStrip m)
		{
			StyleMenu(m);
			ToolStripDropDown dd = m as ToolStripDropDown;
			if (dd != null && dd.Tag as string!= "kmenu")
			{
				dd.Tag = "kmenu";
				dd.Opening += delegate
				{
					StyleMenu(dd);
				};
				dd.Opened += delegate
				{
					PanelDialog.Round(dd.Handle, small: true);
				};
			}
		}

		private static void StyleMenu(ToolStrip m)
		{
			m.BackColor = Raised;
			m.ForeColor = Fore;
			m.Renderer = new KMenuRenderer();
			m.Font = F(14f);
			m.Padding = new Padding(4, 6, 4, 6);
			if (m is ToolStripDropDownMenu toolStripDropDownMenu && toolStripDropDownMenu.ShowImageMargin)
			{
				toolStripDropDownMenu.ShowImageMargin = false;
			}
			foreach (ToolStripItem item in m.Items)
			{
				item.ForeColor = Fore;
				item.BackColor = Raised;
				item.Font = F(14f);
				if (item is ToolStripMenuItem)
				{
					item.Padding = new Padding(6, 6, 12, 6);
					item.AutoSize = true;
				}
				if (item is ToolStripMenuItem toolStripMenuItem && toolStripMenuItem.HasDropDownItems)
				{
					Menu(toolStripMenuItem.DropDown);
				}
			}
		}
	}
}
