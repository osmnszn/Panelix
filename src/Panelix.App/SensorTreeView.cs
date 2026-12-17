using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Panelix.Sensors;

namespace Panelix.App
{
	public sealed class SensorTreeView : Control, IThemed
	{
		public sealed class Row
		{
			public int Kind;

			public string Id;

			public string Title;

			public string Key;

			public string Badge;

			public string Icon;

			public string Unit;

			public Reading R;

			public List<string> Keys;

			public bool Collapsed;

			public int Count;
		}

		private sealed class RowCache
		{
			public Bitmap Bmp;

			public string Sig;

			public int Used;
		}

		private static readonly string[] KindOrder = new string[12]
		{
			"cpu", "mb", "superio", "memory", "gpu", "storage", "network", "battery", "psu", "cooler",
			"ec", "other"
		};

		private static readonly string[] TypeOrder = new string[20]
		{
			"Temperature", "Load", "Clock", "Power", "Voltage", "Current", "Fan", "Control", "Flow", "Level",
			"Factor", "Frequency", "SmallData", "Data", "Throughput", "TimeSpan", "Energy", "Noise", "Conductivity", "Humidity"
		};

		private static readonly string[] GroupOrder = new string[18]
		{
			"Oyun", "Sistem", "İşlemci", "Ekran kartı", "Bellek", "Soğutma", "Disk", "Disk 1", "Disk 2", "Disk 3",
			"Disk 4", "Sürücüler", "Ağ", "Ses", "Müzik", "Saat", "Tarih ve saat", "Hava durumu"
		};

		private static readonly HashSet<string> HiddenInList = new HashSet<string> { "Hava durumu", "Müzik", "Saat", "Tarih ve saat" };

		private static readonly Regex NumRx = new Regex("#\\d+");

		public HashSet<string> State = new HashSet<string>();

		public SensorStats Stats;

		public bool PickMode;

		public bool Fahrenheit;

		public string Filter = string.Empty;

		public string SelectedKey;

		private readonly List<Row> _rows = new List<Row>();

		private Snapshot _snap;

		private int _scroll;

		private int _hover = -1;

		private bool _dragBar;

		private int _dragStartY;

		private int _dragStartScroll;

		private const int HeadH = 32;

		private const int RowH = 30;

		private const int HdrH = 36;

		private static readonly string[] WifiWords = new string[5] { "wi-fi", "wifi", "wireless", "wlan", "802.11" };

		private int _layVer;

		private int _cacheVer = -1;

		private int _cachePanes = -1;

		private int _totalH;

		private int _contentH;

		private int[] _st;

		private int _panes = 1;

		private const int PaneGap = 14;

		private int _statCols = 4;

		public string SelectedPickKey;

		private readonly Dictionary<string, RowCache> _rowCache = new Dictionary<string, RowCache>();

		private int _paintNo;

		private int _pCw;

		private int _pRight;

		private int _pNameW;

		private int _paintCols = 1;

		private int _paintPW = 1;

		private static readonly Color Red = Color.FromArgb(232, 72, 72);

		private static readonly Color Yellow = Color.FromArgb(240, 190, 40);

		private static readonly Color Blue = Color.FromArgb(90, 160, 240);

		private int ListTop => 32;

		private int Inner => base.Height - 32;

		private int TotalH
		{
			get
			{
				EnsureLayout();
				return _totalH;
			}
		}

		private int MaxScroll => Math.Max(0, ContentH - Inner);

		public int Panes
		{
			get
			{
				return _panes;
			}
			set
			{
				_panes = Math.Max(1, Math.Min(4, value));
				_scroll = Math.Max(0, Math.Min(_scroll, MaxScroll));
				Invalidate();
			}
		}

		private int PaneCount => PickMode ? 1 : _panes;

		private int BarW => HasBar ? 12 : 0;

		private int PW
		{
			get
			{
				int paneCount = PaneCount;
				return Math.Max(120, (base.Width - BarW - (paneCount - 1) * 14) / paneCount);
			}
		}

		private int ContentH
		{
			get
			{
				EnsureLayout();
				return _contentH;
			}
		}

		private bool HasBar => MaxScroll > 0;

		public int StatColumns
		{
			get
			{
				return _statCols;
			}
			set
			{
				_statCols = Math.Max(1, Math.Min(4, value));
				Invalidate();
			}
		}

		private int ColW => (!PickMode) ? Math.Max(86, Math.Min(116, (PW - 360) / Cols)) : 120;

		private int Cols => PickMode ? 1 : Math.Min(_statCols, Math.Max(1, (PW - 230) / 86));

		public event Action<string> Picked;

		public event Action StateChanged;

		public event Action<string, string, Point> RowMenu;

		/// <summary>Satir RivaTuner'a tek tek secilerek paylasiliyor mu (anahtar, rozet). Isaret yalnizca secimli paylasimda cizilir.</summary>
		public static Func<string, string, bool> IsShared;

		private static bool SharedMark(Row r)
		{
			try
			{
				return r.Kind != 0 && r.Key != null && IsShared != null && IsShared(r.Key, r.Badge);
			}
			catch
			{
				return false;
			}
		}

		public SensorTreeView()
		{
			SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable | ControlStyles.UserPaint, value: true);
			base.TabStop = true;
			Font = UiStyle.F(13f);
		}

		public void Restyle()
		{
			Invalidate();
		}

		private static string T(string s)
		{
			return Lang.T(s);
		}

		public void SetData(Snapshot snap)
		{
			_snap = snap;
			Build();
			Invalidate();
		}

		private static int Idx(string[] arr, string v)
		{
			int num = Array.IndexOf(arr, v);
			return (num >= 0) ? num : arr.Length;
		}

		private static string KindLabel(string k)
		{
			switch (k)
			{
			case "cpu":
				return "CPU";
			case "mb":
			case "superio":
				return T("Anakart");
			case "memory":
				return T("Bellek");
			case "gpu":
				return "GPU";
			case "storage":
				return T("Disk");
			case "network":
				return T("Ağ");
			case "battery":
				return T("Pil");
			case "psu":
				return T("Güç kaynağı");
			case "cooler":
				return T("Soğutucu");
			case "ec":
				return T("Gömülü denetleyici");
			default:
				return null;
			}
		}

		private static string HwIcon(Reading r)
		{
			string text = ((!(r.HwKind == "superio")) ? r.HwKind : "mb");
			if (text == "network")
			{
				string i = (r.Hw ?? string.Empty).ToLowerInvariant();
				return (!WifiWords.Any((string w) => i.Contains(w))) ? "hw:ethernet" : "hw:wifi";
			}
			return "hw:" + text;
		}

		private static string GroupIcon(string g)
		{
			switch (g)
			{
			case "Sistem":
				return "hw:system";
			case "İşlemci":
				return "hw:cpu";
			case "Ekran kartı":
				return "hw:gpu";
			case "Bellek":
				return "hw:memory";
			case "Soğutma":
				return "hw:cooler";
			case "Ağ":
				return "hw:ethernet";
			case "Ses":
				return "hw:audio";
			case "Müzik":
				return "hw:music";
			case "Hava durumu":
				return "hw:weather";
			case "Saat":
			case "Tarih ve saat":
				return "hw:clock";
			case "Oyun":
				return "hw:game";
			case "Sürücüler":
				return "hw:storage";
			default:
				if (g.StartsWith("Disk"))
				{
					return "hw:storage";
				}
				return "hw:panelix";
			}
		}

		private static string IconOf(string sType, string unit, bool text)
		{
			switch (sType)
			{
			case "Temperature":
				return "temp";
			case "Voltage":
			case "Power":
			case "Current":
			case "Energy":
				return "bolt";
			case "Fan":
			case "Control":
			case "Flow":
				return "fan";
			case "Data":
			case "SmallData":
			case "Throughput":
				return "data";
			default:
				return "gauge";
			case null:
				if (text)
				{
					return "text";
				}
				switch (unit)
				{
				case "°C":
				case "°F":
					return "temp";
				case "W":
				case "V":
				case "A":
					return "bolt";
				case "RPM":
					return "fan";
				case "B/s":
				case "GB":
				case "MB":
				case "MB/s":
					return "data";
				default:
					return "gauge";
				}
			}
		}

		private bool Match(params string[] parts)
		{
			if (string.IsNullOrEmpty(Filter))
			{
				return true;
			}
			string value = Filter.ToLowerInvariant();
			foreach (string text in parts)
			{
				if (!string.IsNullOrEmpty(text) && text.ToLowerInvariant().Contains(value))
				{
					return true;
				}
			}
			return false;
		}

		private void Build()
		{
			_rows.Clear();
			_layVer++;
			if (_snap == null)
			{
				return;
			}
			List<Reading> list = _snap.Readings.Values.ToList();
			List<Reading> list2 = list.Where((Reading r) => r.Key.StartsWith("lhm:") && r.Hw != null).ToList();
			Dictionary<string, List<string>> bySource = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
			HashSet<string> hashSet = new HashSet<string>(list2.Select((Reading r) => r.Source ?? string.Empty), StringComparer.OrdinalIgnoreCase);
			HashSet<string> hashSet2 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			foreach (Reading item in list)
			{
				if (!item.Key.StartsWith("lhm:") && !string.IsNullOrEmpty(item.Source) && hashSet.Contains(item.Source))
				{
					if (!bySource.TryGetValue(item.Source, out var value))
					{
						value = (bySource[item.Source] = new List<string>());
					}
					value.Add(item.Key);
					hashSet2.Add(item.Key);
				}
			}
			bool flag = !string.IsNullOrEmpty(Filter);
			Func<Reading, string> func = (Reading r) => (!(r.HwKind == "memory")) ? r.HwId : "memory";
			Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			foreach (Reading item2 in list2)
			{
				if (item2.HwId != null)
				{
					dictionary[item2.HwId] = func(item2);
				}
			}
			List<IGrouping<string, Reading>> hwByKind = (from g in list2.GroupBy(func)
				orderby Idx(KindOrder, g.First().HwKind)
				select g).ThenBy((IGrouping<string, Reading> g) => g.Key, StringComparer.OrdinalIgnoreCase).ToList();
			Func<string[], string> func2 = delegate(string[] kinds)
			{
				foreach (string i in kinds)
				{
					IGrouping<string, Reading> grouping = hwByKind.FirstOrDefault((IGrouping<string, Reading> x) => x.First().HwKind == i);
					if (grouping != null)
					{
						return grouping.Key;
					}
				}
				return null;
			};
			Dictionary<string, List<Reading>> dictionary2 = new Dictionary<string, List<Reading>>(StringComparer.OrdinalIgnoreCase);
			List<Reading> list4 = new List<Reading>();
			foreach (Reading item3 in list)
			{
				if (item3.Key.StartsWith("lhm:") || hashSet2.Contains(item3.Key) || (!PickMode && HiddenInList.Contains(item3.Group ?? string.Empty)))
				{
					continue;
				}
				string value2 = null;
				if (item3.Attach != null)
				{
					dictionary.TryGetValue(item3.Attach, out value2);
				}
				if (value2 == null)
				{
					switch (item3.Group)
					{
					case "İşlemci":
						value2 = func2(new string[1] { "cpu" });
						break;
					case "Ekran kartı":
						value2 = func2(new string[1] { "gpu" });
						break;
					case "Bellek":
						value2 = func2(new string[1] { "memory" });
						break;
					case "Soğutma":
						value2 = func2(new string[4] { "superio", "mb", "ec", "cooler" });
						break;
					case "Ağ":
					{
						List<IGrouping<string, Reading>> list6 = hwByKind.Where((IGrouping<string, Reading> x) => x.First().HwKind == "network").ToList();
						if (list6.Count == 1)
						{
							value2 = list6[0].Key;
						}
						break;
					}
					case "Disk":
					case "Disk 1":
					case "Disk 2":
					case "Disk 3":
					case "Disk 4":
					{
						int num = ((item3.Group == "Disk") ? 1 : (item3.Group[5] - 48));
						List<IGrouping<string, Reading>> list5 = hwByKind.Where((IGrouping<string, Reading> x) => x.First().HwKind == "storage").ToList();
						if (num >= 1 && num <= list5.Count)
						{
							value2 = list5[num - 1].Key;
						}
						break;
					}
					case "Sistem":
						if (item3.Key == "mb.model" || item3.Key == "mb.temp")
						{
							value2 = func2(new string[2] { "superio", "mb" });
						}
						break;
					}
				}
				if (value2 == null)
				{
					list4.Add(item3);
					continue;
				}
				if (!dictionary2.TryGetValue(value2, out var value3))
				{
					value3 = (dictionary2[value2] = new List<Reading>());
				}
				value3.Add(item3);
			}
			foreach (IGrouping<string, Reading> item4 in hwByKind)
			{
				Reading reading = item4.First();
				string text = KindLabel(reading.HwKind);
				string title = ((reading.HwKind == "memory") ? T("Bellek") : ((text == null) ? reading.Hw : (text + ": " + reading.Hw)));
				string text2 = "h:" + item4.Key;
				List<Reading> list8 = (from r in item4
					orderby Idx(TypeOrder, r.SType), r.SIndex
					select r).ToList();
				Dictionary<Reading, string> pat = new Dictionary<Reading, string>();
				foreach (Reading item5 in list8)
				{
					if (item5.Name != null && NumRx.IsMatch(item5.Name))
					{
						pat[item5] = item5.SType + "|" + NumRx.Replace(item5.Name, "#*", 1);
					}
				}
				Dictionary<string, int> dictionary3 = (from p in pat.Values
					group p by p).ToDictionary((IGrouping<string, string> g) => g.Key, Enumerable.Count);
				List<Row> list9 = new List<Row>();
				int num2 = 0;
				if (dictionary2.TryGetValue(item4.Key, out var value4))
				{
					HashSet<string> hashSet3 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
					foreach (Reading item6 in value4.OrderBy((Reading x) => (x.Text == null) ? 1 : 0).ThenBy((Reading x) => x.Key, StringComparer.OrdinalIgnoreCase))
					{
						string text3 = Lang.SensorText(item6.Label);
						if (hashSet3.Add(text3))
						{
							num2++;
							if (Match(text3, item6.Key, item6.Label, title))
							{
								list9.Add(new Row
								{
									Kind = 1,
									Key = item6.Key,
									Title = text3,
									Badge = item6.Key,
									Icon = IconOf(null, item6.Unit, item6.Text != null),
									Unit = item6.Unit,
									R = item6
								});
							}
						}
					}
				}
				HashSet<string> hashSet4 = new HashSet<string>();
				foreach (Reading item7 in list8)
				{
					string text4 = ((!bySource.ContainsKey(item7.Source ?? string.Empty)) ? null : string.Join(", ", bySource[item7.Source]));
					if (pat.TryGetValue(item7, out var p2) && dictionary3[p2] >= 3)
					{
						if (hashSet4.Contains(p2))
						{
							continue;
						}
						hashSet4.Add(p2);
						List<Reading> list10 = list8.Where((Reading x) => pat.ContainsKey(x) && pat[x] == p2).ToList();
						List<Reading> list11 = list10.Where((Reading x) => Match(x.Name, x.Key, x.Label, title, Lang.SensorText(x.Name), (!bySource.ContainsKey(x.Source ?? string.Empty)) ? null : string.Join(" ", bySource[x.Source]))).ToList();
						if (list11.Count == 0)
						{
							continue;
						}
						List<string> source = list10.Select((Reading x) => NumRx.Match(x.Name).Value.Substring(1)).ToList();
						string title2 = NumRx.Replace(item7.Name, "#" + source.First() + "–" + source.Last(), 1);
						string text5 = "g:" + item4.Key + "|" + p2;
						bool flag2 = State.Contains(text5) || flag;
						list9.Add(new Row
						{
							Kind = 2,
							Id = text5,
							Title = title2,
							Keys = list10.Select((Reading x) => x.Key).ToList(),
							Icon = IconOf(item7.SType, item7.Unit, text: false),
							Unit = item7.Unit,
							R = item7,
							Collapsed = !flag2,
							Count = list10.Count
						});
						if (!flag2)
						{
							continue;
						}
						foreach (Reading item8 in list11)
						{
							string badge = ((!bySource.ContainsKey(item8.Source ?? string.Empty)) ? null : string.Join(", ", bySource[item8.Source]));
							list9.Add(new Row
							{
								Kind = 3,
								Key = item8.Key,
								Title = item8.Name,
								Badge = badge,
								Icon = IconOf(item8.SType, item8.Unit, text: false),
								Unit = item8.Unit,
								R = item8
							});
						}
					}
					else if (Match(item7.Name, item7.Key, item7.Label, title, Lang.SensorText(item7.Name), text4))
					{
						string title3 = ((!(item7.Hw != reading.Hw) || (item7.Hw ?? string.Empty).IndexOf("Virtual", StringComparison.OrdinalIgnoreCase) < 0) ? item7.Name : ("Virtual " + item7.Name));
						list9.Add(new Row
						{
							Kind = 1,
							Key = item7.Key,
							Title = title3,
							Badge = text4,
							Icon = IconOf(item7.SType, item7.Unit, text: false),
							Unit = item7.Unit,
							R = item7
						});
					}
				}
				if (list9.Count != 0)
				{
					bool flag3 = State.Contains(text2) && !flag;
					_rows.Add(new Row
					{
						Kind = 0,
						Id = text2,
						Title = title,
						Icon = HwIcon(reading),
						Collapsed = flag3,
						Count = list8.Count + num2
					});
					if (!flag3)
					{
						_rows.AddRange(list9);
					}
				}
			}
			foreach (IGrouping<string, Reading> item9 in (from r in list4
				group r by r.Group ?? string.Empty into g
				orderby Idx(GroupOrder, g.Key)
				select g).ThenBy((IGrouping<string, Reading> g) => g.Key, StringComparer.CurrentCultureIgnoreCase))
			{
				string text6 = Lang.SensorText(item9.Key);
				if (string.IsNullOrEmpty(text6))
				{
					text6 = T("Diğer");
				}
				List<Row> list12 = new List<Row>();
				foreach (Reading item10 in item9)
				{
					string text7 = Lang.SensorText(item10.Label);
					if (Match(text7, item10.Key, item10.Label, text6))
					{
						list12.Add(new Row
						{
							Kind = 1,
							Key = item10.Key,
							Title = text7,
							Badge = item10.Key,
							Icon = IconOf(null, item10.Unit, item10.Text != null),
							Unit = item10.Unit,
							R = item10
						});
					}
				}
				if (list12.Count != 0)
				{
					string text8 = "h:panelix:" + item9.Key;
					bool flag4 = (State.Contains(text8) ^ (item9.Key == "Hava durumu")) && !flag;
					_rows.Add(new Row
					{
						Kind = 0,
						Id = text8,
						Title = text6,
						Icon = GroupIcon(item9.Key),
						Collapsed = flag4,
						Count = item9.Count()
					});
					if (!flag4)
					{
						_rows.AddRange(list12);
					}
				}
			}
			_scroll = Math.Max(0, Math.Min(_scroll, MaxScroll));
		}

		public void SetAll(bool open)
		{
			State.RemoveWhere((string s) => s.StartsWith("h:"));
			if (!open)
			{
				foreach (Row item in _rows.Where((Row x) => x.Kind == 0 && x.Id != "h:panelix:Hava durumu"))
				{
					State.Add(item.Id);
				}
			}
			if (open)
			{
				State.Add("h:panelix:Hava durumu");
			}
			Build();
			Invalidate();
			this.StateChanged?.Invoke();
		}

		private void Toggle(Row r)
		{
			if (string.IsNullOrEmpty(Filter))
			{
				if (State.Contains(r.Id))
				{
					State.Remove(r.Id);
				}
				else
				{
					State.Add(r.Id);
				}
				Build();
				Invalidate();
				this.StateChanged?.Invoke();
			}
		}

		private double Conv(double v, ref string unit)
		{
			if (Fahrenheit && unit == "°C")
			{
				unit = "°F";
				return v * 9.0 / 5.0 + 32.0;
			}
			return v;
		}

		private string Fmt(double v, string unit)
		{
			v = Conv(v, ref unit);
			return Reading.Auto(v, unit);
		}

		private string Now(Row r)
		{
			if (r.Kind == 2)
			{
				double? num = null;
				foreach (string key in r.Keys)
				{
					if (_snap.Readings.TryGetValue(key, out var value) && value.Value.HasValue)
					{
						num = ((!num.HasValue) ? value.Value.Value : Math.Max(num.Value, value.Value.Value));
					}
				}
				return (!num.HasValue) ? "-" : Fmt(num.Value, r.Unit);
			}
			if (!_snap.Readings.TryGetValue(r.Key, out var value2))
			{
				value2 = r.R;
			}
			if (value2.Text != null)
			{
				return (!value2.Key.StartsWith("music.")) ? T(value2.Display()) : value2.Display();
			}
			if (!value2.Value.HasValue)
			{
				return "-";
			}
			return Fmt(value2.Value.Value, value2.Unit);
		}

		private bool StatOf(Row r, out double min, out double max, out double avg)
		{
			min = (max = (avg = 0.0));
			if (Stats == null || (r.R != null && r.R.Text != null))
			{
				return false;
			}
			SensorStats.Stat s;
			if (r.Kind != 2)
			{
				if (!Stats.TryGet(r.Key, out s))
				{
					return false;
				}
				min = s.Min;
				max = s.Max;
				avg = s.Avg;
				return true;
			}
			bool flag = false;
			double num = 0.0;
			int num2 = 0;
			foreach (string key in r.Keys)
			{
				if (Stats.TryGet(key, out s))
				{
					if (!flag)
					{
						min = s.Min;
						max = s.Max;
						flag = true;
					}
					else
					{
						min = Math.Min(min, s.Min);
						max = Math.Max(max, s.Max);
					}
					num += s.Avg;
					num2++;
				}
			}
			if (num2 > 0)
			{
				avg = num / (double)num2;
			}
			return flag;
		}

		private int RowHeightOf(Row r)
		{
			return (r.Kind != 0) ? 30 : 36;
		}

		private void EnsureLayout()
		{
			int paneCount = PaneCount;
			if (_st != null && _cacheVer == _layVer && _cachePanes == paneCount)
			{
				return;
			}
			_cacheVer = _layVer;
			_cachePanes = paneCount;
			_totalH = 0;
			foreach (Row row in _rows)
			{
				_totalH += RowHeightOf(row);
			}
			_st = ComputePaneStarts(paneCount);
			_contentH = 0;
			for (int i = 0; i < _st.Length - 1; i++)
			{
				int num = 0;
				for (int j = _st[i]; j < _st[i + 1]; j++)
				{
					num += RowHeightOf(_rows[j]);
				}
				_contentH = Math.Max(_contentH, num);
			}
		}

		private int PaneX(int p)
		{
			int paneCount = PaneCount;
			return (!Lang.Rtl) ? (p * (PW + 14)) : (BarW + (paneCount - 1 - p) * (PW + 14));
		}

		private int[] PaneStarts()
		{
			EnsureLayout();
			return _st;
		}

		private int[] ComputePaneStarts(int n)
		{
			int[] array = new int[n + 1];
			array[n] = _rows.Count;
			if (n == 1)
			{
				return array;
			}
			int num = (_totalH + n - 1) / n;
			int num2 = 0;
			int i = 1;
			for (int j = 0; j < _rows.Count; j++)
			{
				if (i >= n)
				{
					break;
				}
				int num3 = RowHeightOf(_rows[j]);
				if ((num2 + num3 > num * i || (_rows[j].Kind == 0 && num2 + num3 + 30 > num * i)) && j > array[i - 1])
				{
					array[i++] = j;
				}
				num2 += num3;
			}
			for (; i < n; i++)
			{
				array[i] = _rows.Count;
			}
			return array;
		}

		private void ScrollTo(int v)
		{
			_scroll = Math.Max(0, Math.Min(MaxScroll, v));
			Invalidate();
		}

		private int At(Point p)
		{
			if (p.Y < ListTop)
			{
				return -1;
			}
			int[] array = PaneStarts();
			int num = -1;
			for (int i = 0; i < array.Length - 1; i++)
			{
				if (p.X >= PaneX(i) && p.X < PaneX(i) + PW)
				{
					num = i;
				}
			}
			if (num < 0)
			{
				return -1;
			}
			int num2 = ListTop - _scroll;
			for (int j = array[num]; j < array[num + 1]; j++)
			{
				int num3 = RowHeightOf(_rows[j]);
				if (p.Y >= num2 && p.Y < num2 + num3)
				{
					return j;
				}
				num2 += num3;
			}
			return -1;
		}

		private RectangleF BarRect()
		{
			float num = Math.Max(1, ContentH);
			float num2 = Math.Max(28f, (float)(Inner * Inner) / num);
			float y = (float)ListTop + ((float)Inner - num2) * ((float)_scroll / (float)Math.Max(1, MaxScroll));
			return new RectangleF((!Lang.Rtl) ? (base.Width - 8) : 2, y, 5f, num2);
		}

		protected override void OnMouseWheel(MouseEventArgs e)
		{
			ScrollTo(_scroll - Math.Sign(e.Delta) * 30 * 3);
			_hover = At(e.Location);
			UpdateTip(_hover);
			base.OnMouseWheel(e);
		}

		protected override void OnMouseMove(MouseEventArgs e)
		{
			if (_dragBar)
			{
				ScrollTo(_dragStartScroll + (int)((float)(e.Y - _dragStartY) * (float)ContentH / (float)Math.Max(1, Inner)));
				return;
			}
			int num = At(e.Location);
			_mouse = e.Location;
			if (num != _hover)
			{
				_hover = num;
				Invalidate();
				UpdateTip(num);
			}
			Cursor = ((num < 0 || (_rows[num].Kind != 0 && _rows[num].Kind != 2 && !PickMode)) ? Cursors.Default : Cursors.Hand);
			base.OnMouseMove(e);
		}

		private string _tipText;

		private int _tipRow = -1;

		private bool _tipShow;

		private Point _mouse;

		private Timer _tipTimer;

		/// <summary>
		/// Satirin ustune gelince ne gosterdigini anlatan kisa aciklama (HWiNFO'daki gibi). Uygulamanin renkleriyle
		/// listenin icine cizilir; 0,5 sn bekleyince cikar, fare baska satira gecince kaybolur.
		/// </summary>
		private void UpdateTip(int row)
		{
			string text = null;
			try
			{
				if (row >= 0 && row < _rows.Count && _rows[row].Kind != 0)
				{
					Row r = _rows[row];
					text = SensorHelp.For(r.Key, r.Badge, r.R);
				}
			}
			catch
			{
				text = null;
			}
			bool wasShown = _tipShow && _tipText != null;
			_tipText = text;
			_tipRow = row;
			_tipShow = false;
			if (_tipTimer == null)
			{
				_tipTimer = new Timer
				{
					Interval = 500
				};
				_tipTimer.Tick += delegate
				{
					_tipTimer.Stop();
					if (_tipText != null && _tipRow == _hover)
					{
						_tipShow = true;
						Invalidate();
					}
				};
			}
			_tipTimer.Stop();
			if (text != null)
			{
				_tipTimer.Start();
			}
			if (wasShown)
			{
				Invalidate();
			}
		}

		private void DrawTip(Graphics g)
		{
			if (!_tipShow || _tipText == null || _tipRow != _hover || _hover < 0)
			{
				return;
			}
			Font font = UiStyle.F(12f);
			{
				int num = 380;
				SizeF sizeF = g.MeasureString(_tipText, font, num);
				float w = Math.Min(num, sizeF.Width) + 20f;
				float h = sizeF.Height + 14f;
				float x = Math.Max(4f, Math.Min((float)_mouse.X + 14f, (float)base.Width - w - 12f));
				float y = (float)_mouse.Y + 20f;
				if (y + h > (float)base.Height - 4f)
				{
					y = (float)_mouse.Y - h - 8f;
				}
				RectangleF rect = new RectangleF(x, y, w, h);
				using (GraphicsPath path = Ui.Round(rect, 6f))
				{
					using (SolidBrush brush = new SolidBrush(UiStyle.Raised))
					{
						g.FillPath(brush, path);
					}
					using (Pen pen = new Pen(UiStyle.Border))
					{
						g.DrawPath(pen, path);
					}
				}
				using (SolidBrush brush2 = new SolidBrush(UiStyle.Fore))
				{
					g.DrawString(_tipText, font, brush2, new RectangleF(x + 10f, y + 7f, w - 20f, h - 14f));
				}
			}
		}

		protected override void OnMouseLeave(EventArgs e)
		{
			UpdateTip(-1);
			_hover = -1;
			Invalidate();
			base.OnMouseLeave(e);
		}

		protected override void OnMouseDown(MouseEventArgs e)
		{
			Focus();
			if (HasBar && RectangleF.Inflate(BarRect(), 6f, 0f).Contains(e.Location))
			{
				_dragBar = true;
				_dragStartY = e.Y;
				_dragStartScroll = _scroll;
				base.Capture = true;
			}
			else
			{
				base.OnMouseDown(e);
			}
		}

		protected override void OnMouseUp(MouseEventArgs e)
		{
			if (_dragBar)
			{
				_dragBar = false;
				base.Capture = false;
				return;
			}
			int num = At(e.Location);
			if (num >= 0)
			{
				Row row = _rows[num];
				if (e.Button == MouseButtons.Left)
				{
					if (row.Kind == 0 || row.Kind == 2)
					{
						Toggle(row);
					}
					else
					{
						SelectedKey = row.Key;
						SelectedPickKey = PickKey(row);
						Invalidate();
					}
				}
				else if (e.Button == MouseButtons.Right && (row.Kind == 1 || row.Kind == 3))
				{
					SelectedKey = row.Key;
					SelectedPickKey = PickKey(row);
					Invalidate();
					this.RowMenu?.Invoke(row.Key, row.Badge, PointToScreen(e.Location));
				}
			}
			base.OnMouseUp(e);
		}

		protected override void OnMouseDoubleClick(MouseEventArgs e)
		{
			int num = At(e.Location);
			if (num >= 0 && (_rows[num].Kind == 1 || _rows[num].Kind == 3))
			{
				this.Picked?.Invoke(PickKey(_rows[num]));
			}
			base.OnMouseDoubleClick(e);
		}

		private static string PickKey(Row r)
		{
			if (!string.IsNullOrEmpty(r.Badge))
			{
				return r.Badge.Split(',')[0].Trim();
			}
			return r.Key;
		}

		public void Select(string key)
		{
			if (string.IsNullOrEmpty(key) || _snap == null)
			{
				return;
			}
			Func<Row, bool> predicate = (Row r) => r.Key == key || (r.Badge != null && r.Badge.Split(',').Any((string b) => b.Trim() == key));
			Row row = _rows.FirstOrDefault(predicate);
			if (row == null)
			{
				State.RemoveWhere((string s) => s.StartsWith("h:"));
				foreach (Row item in _rows.Where((Row x) => x.Kind == 2))
				{
					State.Add(item.Id);
				}
				Build();
				row = _rows.FirstOrDefault(predicate);
				if (row == null)
				{
					foreach (Row item2 in _rows.Where((Row x) => x.Kind == 2))
					{
						State.Add(item2.Id);
					}
					Build();
					row = _rows.FirstOrDefault(predicate);
				}
			}
			if (row != null)
			{
				SelectedKey = row.Key;
				SelectedPickKey = key;
				ScrollToKey(row.Key);
			}
		}

		public void ScrollToKey(string key)
		{
			int[] array = PaneStarts();
			for (int i = 0; i < array.Length - 1; i++)
			{
				int num = 0;
				for (int j = array[i]; j < array[i + 1]; j++)
				{
					if (_rows[j].Key == key)
					{
						ScrollTo(num - Inner / 2);
						return;
					}
					num += RowHeightOf(_rows[j]);
				}
			}
		}

		private void ClearRowCache()
		{
			foreach (RowCache value in _rowCache.Values)
			{
				if (value.Bmp != null)
				{
					value.Bmp.Dispose();
				}
			}
			_rowCache.Clear();
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				ClearRowCache();
			}
			base.Dispose(disposing);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			Graphics graphics = e.Graphics;
			graphics.Clear(UiStyle.Surface);
			Ui.Smooth(graphics);
			int colW = ColW;
			int cols = Cols;
			int pW = PW;
			_paintCols = cols;
			_paintPW = pW;
			int num = pW - 8;
			int num2 = num - cols * colW - 8;
			_pCw = colW;
			_pRight = num;
			_pNameW = num2;
			Font f = UiStyle.F(13f, 2);
			string[] array = (PickMode ? new string[1] { T("Şu an") } : new string[4]
			{
				T("Şu an"),
				T("En düşük"),
				T("En yüksek"),
				T("Ortalama")
			});
			_paintNo++;
			string text = UiStyle.Surface.ToArgb() + "," + UiStyle.Surface2.ToArgb() + "," + UiStyle.Hover.ToArgb() + "," + UiStyle.Accent.ToArgb() + "," + UiStyle.Fore.ToArgb() + "," + UiStyle.Sub.ToArgb() + "," + Lang.Rtl + "," + PickMode + "," + cols + "," + colW + "," + pW;
			int[] array2 = PaneStarts();
			string[] array3 = new string[3];
			for (int i = 0; i < array2.Length - 1; i++)
			{
				int num3 = PaneX(i);
				if (i > 0)
				{
					using (SolidBrush brush = new SolidBrush(UiStyle.CardLine))
					{
						graphics.FillRectangle(brush, (!Lang.Rtl) ? (num3 - 7 - 1) : (num3 + pW + 7), 6, 1, base.Height - 12);
					}
				}
				graphics.SetClip(new Rectangle(num3, ListTop, pW, Inner));
				int num4 = ListTop - _scroll;
				for (int j = array2[i]; j < array2[i + 1]; j++)
				{
					Row row = _rows[j];
					int num5 = RowHeightOf(row);
					if (num4 + num5 < ListTop)
					{
						num4 += num5;
						continue;
					}
					if (num4 > base.Height)
					{
						break;
					}
					bool flag = row.Key != null && row.Key == SelectedKey;
					bool flag2 = j == _hover;
					string text2 = null;
					array3[0] = (array3[1] = (array3[2] = null));
					if (row.Kind != 0)
					{
						text2 = Now(row);
						if (!PickMode && cols > 1 && StatOf(row, out var min, out var max, out var avg))
						{
							array3[0] = Fmt(min, row.Unit);
							if (cols > 2)
							{
								array3[1] = Fmt(max, row.Unit);
							}
							if (cols > 3)
							{
								array3[2] = Fmt(avg, row.Unit);
							}
						}
					}
					string key = row.Kind + ":" + (row.Key ?? row.Id) + ":" + row.Title;
					string text3 = text + "|" + flag2 + flag + row.Collapsed + row.Count + "|" + row.Badge + "|" + row.Icon + "|" + text2 + "|" + array3[0] + "|" + array3[1] + "|" + array3[2] + "|" + SharedMark(row);
					if (!_rowCache.TryGetValue(key, out var value))
					{
						value = new RowCache();
						_rowCache[key] = value;
					}
					if (value.Bmp == null || value.Bmp.Width != pW || value.Bmp.Height != num5)
					{
						if (value.Bmp != null)
						{
							value.Bmp.Dispose();
						}
						value.Bmp = new Bitmap(Math.Max(1, pW), num5, PixelFormat.Format32bppPArgb);
						value.Sig = null;
					}
					if (value.Sig != text3)
					{
						using (Graphics graphics2 = Graphics.FromImage(value.Bmp))
						{
							graphics2.Clear(UiStyle.Surface);
							Ui.Smooth(graphics2);
							DrawRow(graphics2, row, flag2, flag, num5, text2, array3);
						}
						value.Sig = text3;
					}
					value.Used = _paintNo;
					graphics.DrawImageUnscaled(value.Bmp, num3, num4);
					num4 += num5;
				}
				graphics.ResetClip();
				Ui.Text(graphics, T("Sensör"), f, UiStyle.Sub, new Rectangle(num3 + ((!Lang.Rtl) ? 12 : (num - num2)), 0, num2, 32));
				for (int k = 0; k < cols; k++)
				{
					Rectangle r = ColRect(k, 0, 32, num, colW);
					r.X += num3;
					Ui.Text(graphics, array[k], f, UiStyle.Sub, r, center: false, vcenter: true, wrap: false, alignEnd: true);
				}
			}
			using (SolidBrush brush2 = new SolidBrush(UiStyle.CardLine))
			{
				graphics.FillRectangle(brush2, 0, 31, base.Width, 1);
			}
			if (_snap == null || _rows.Count == 0)
			{
				Ui.Text(graphics, (!string.IsNullOrEmpty(Filter)) ? T("Aramaya uyan sensör yok.") : T("Sensörler okunuyor…"), UiStyle.F(14f), UiStyle.Sub, new Rectangle(0, ListTop + 20, base.Width, 40), center: true);
			}
			if (HasBar)
			{
				Ui.Fill(graphics, Color.FromArgb((!_dragBar) ? 110 : 170, UiStyle.Sub), BarRect(), 2.5f);
			}
			DrawTip(graphics);
			if (_rowCache.Count <= 300)
			{
				return;
			}
			List<string> list = (from kv in _rowCache
				where kv.Value.Used < _paintNo - 100
				select kv.Key).ToList();
			foreach (string item in list)
			{
				RowCache rowCache = _rowCache[item];
				if (rowCache.Bmp != null)
				{
					rowCache.Bmp.Dispose();
				}
				_rowCache.Remove(item);
			}
		}

		private void DrawRow(Graphics g, Row r, bool hover, bool sel, int h, string now, string[] stats)
		{
			int pCw = _pCw;
			int pRight = _pRight;
			int pNameW = _pNameW;
			int paintCols = _paintCols;
			if (r.Kind == 0)
			{
				Ui.Fill(r: new RectangleF(4f, 3f, pRight - 4, h - 4), g: g, c: (!hover) ? UiStyle.Surface2 : UiStyle.Hover, rad: 6f);
				float cx = ((!Lang.Rtl) ? 16 : (pRight - 18));
				Chevron(g, cx, (float)h / 2f, !r.Collapsed, UiStyle.Sub);
				float x = ((!Lang.Rtl) ? 30 : (pRight - 42));
				Icon(g, r.Icon, new RectangleF(x, (float)h / 2f - 8f, 16f, 16f));
				string s = r.Title + ((!r.Collapsed) ? string.Empty : ("  (" + r.Count + ")"));
				Ui.Text(g, s, UiStyle.F(14f, 2), UiStyle.Fore, new Rectangle((!Lang.Rtl) ? 54 : 8, 0, pRight - 64, h));
				return;
			}
			Font f = UiStyle.F(14f);
			Font f2 = UiStyle.F(11f);
			if (sel)
			{
				Ui.Fill(g, Color.FromArgb(60, UiStyle.Accent), new RectangleF(4f, 1f, pRight - 4, h - 2), 4f);
			}
			else if (hover)
			{
				Ui.Fill(g, UiStyle.Hover, new RectangleF(4f, 1f, pRight - 4, h - 2), 4f);
			}
			int num = ((r.Kind != 3) ? 26 : 46);
			if (r.Kind == 2)
			{
				Chevron(g, (!Lang.Rtl) ? 16 : (pRight - 16), (float)h / 2f, !r.Collapsed, UiStyle.Sub);
			}
			float x2 = ((!Lang.Rtl) ? num : (pRight - num - 16));
			Icon(g, r.Icon, new RectangleF(x2, (float)h / 2f - 7f, 14f, 14f));
			if (SharedMark(r))
			{
				// RivaTuner'a paylasilan sensor: simgenin solunda kucuk vurgu noktasi
				float mx = ((!Lang.Rtl) ? (x2 - 9f) : (x2 + 19f));
				using (SolidBrush brush = new SolidBrush(UiStyle.Accent))
				{
					g.FillEllipse(brush, mx - 3f, (float)h / 2f - 3f, 6f, 6f);
				}
			}
			int num2 = num + 22;
			string title = r.Title;
			int width = Ui.Measure(title, f).Width;
			int num3 = pNameW - num2;
			Ui.Text(g, title, f, UiStyle.Fore, new Rectangle((!Lang.Rtl) ? num2 : (pRight - num2 - num3), 0, num3, h));
			int num4 = 0;
			// Anahtar rozetleri (cpu.temp gibi) yalnizca tema duzenleyicinin sensor seciminde; Sensorler sayfasinda sag tik menusunde
			if (PickMode && !string.IsNullOrEmpty(r.Badge))
			{
				num4 = Ui.Measure(r.Badge, f2).Width;
				int num5 = num4 + 10;
				int num6 = num2 + Math.Min(width, num3) + 8;
				if (num6 + num5 < pNameW)
				{
					RectangleF rectangleF = new RectangleF((!Lang.Rtl) ? num6 : (pRight - num6 - num5), (float)(h - 16) / 2f, num5, 16f);
					Ui.Fill(g, Color.FromArgb(40, UiStyle.Accent), rectangleF, 3f);
					Ui.Text(g, r.Badge, f2, UiStyle.Sub, Rectangle.Round(rectangleF), center: true);
				}
			}
			Rectangle rectangle = ColRect(0, 0, h, pRight, pCw);
			if (r.R != null && r.R.Text != null && !PickMode)
			{
				Rectangle b = ColRect(paintCols - 1, 0, h, pRight, pCw);
				rectangle = Rectangle.Union(rectangle, b);
				int num7 = pNameW - (num2 + Math.Min(width, num3) + 8);
				if (num4 > 0)
				{
					num7 -= num4 + 18;
				}
				if (num7 > 0)
				{
					if (Lang.Rtl)
					{
						rectangle.Width += num7;
					}
					else
					{
						rectangle.X -= num7;
						rectangle.Width += num7;
					}
				}
			}
			Ui.Text(g, now, f, UiStyle.Fore, rectangle, center: false, vcenter: true, wrap: false, alignEnd: true);
			for (int i = 0; i < 3; i++)
			{
				if (stats[i] != null)
				{
					Ui.Text(g, stats[i], f, UiStyle.Sub, ColRect(i + 1, 0, h, pRight, pCw), center: false, vcenter: true, wrap: false, alignEnd: true);
				}
			}
		}

		private Rectangle ColRect(int c, int y, int h, int right, int cw)
		{
			int num = right - (_paintCols - c) * cw;
			if (Lang.Rtl)
			{
				num = _paintPW - num - cw;
			}
			return new Rectangle(num, y, cw - 8, h);
		}

		private static void Chevron(Graphics g, float cx, float cy, bool open, Color c)
		{
			Pen pen = new Pen(c, 1.6f);
			pen.StartCap = LineCap.Round;
			pen.EndCap = LineCap.Round;
			pen.LineJoin = LineJoin.Round;
			using (Pen pen2 = pen)
			{
				if (open)
				{
					g.DrawLines(pen2, new PointF[3]
					{
						new PointF(cx - 4f, cy - 2f),
						new PointF(cx, cy + 2f),
						new PointF(cx + 4f, cy - 2f)
					});
				}
				else if (Lang.Rtl)
				{
					g.DrawLines(pen2, new PointF[3]
					{
						new PointF(cx + 2f, cy - 4f),
						new PointF(cx - 2f, cy),
						new PointF(cx + 2f, cy + 4f)
					});
				}
				else
				{
					g.DrawLines(pen2, new PointF[3]
					{
						new PointF(cx - 2f, cy - 4f),
						new PointF(cx + 2f, cy),
						new PointF(cx - 2f, cy + 4f)
					});
				}
			}
		}

		private static void Icon(Graphics g, string kind, RectangleF r)
		{
			float x = r.X;
			float y = r.Y;
			float w = r.Width;
			float h = r.Height;
			Func<float, float, PointF> func = (float a, float b) => new PointF(x + a * w / 16f, y + b * h / 16f);
			if (kind != null && kind.StartsWith("hw:"))
			{
				HwGlyph(g, kind.Substring(3), r);
				return;
			}
			switch (kind)
			{
			case "temp":
			{
				Pen pen = new Pen(Red, 1.5f);
				pen.StartCap = LineCap.Round;
				pen.EndCap = LineCap.Round;
				using (Pen pen5 = pen)
				{
					using (SolidBrush brush3 = new SolidBrush(Red))
					{
						g.DrawLine(pen5, func(8f, 2f), func(8f, 10f));
						g.FillEllipse(brush3, x + w * 0.31f, y + h * 0.6f, w * 0.38f, h * 0.38f);
						break;
					}
				}
			}
			case "bolt":
			{
				using (SolidBrush brush2 = new SolidBrush(Yellow))
				{
					g.FillPolygon(brush2, new PointF[6]
					{
						func(9.5f, 1f),
						func(3.5f, 9f),
						func(7.5f, 9f),
						func(6f, 15f),
						func(12.5f, 6.5f),
						func(8.5f, 6.5f)
					});
					break;
				}
			}
			case "fan":
			{
				using (SolidBrush brush = new SolidBrush(UiStyle.Sub))
				{
					GraphicsState gstate = g.Save();
					g.TranslateTransform(x + w / 2f, y + h / 2f);
					for (int i = 0; i < 4; i++)
					{
						g.FillEllipse(brush, (0f - w) * 0.12f, (0f - h) * 0.48f, w * 0.26f, h * 0.42f);
						g.RotateTransform(90f);
					}
					g.Restore(gstate);
					break;
				}
			}
			case "data":
			{
				Pen pen = new Pen(Blue, 1.4f);
				pen.StartCap = LineCap.Round;
				pen.EndCap = LineCap.Round;
				pen.LineJoin = LineJoin.Round;
				using (Pen pen4 = pen)
				{
					g.DrawLines(pen4, new PointF[3]
					{
						func(5f, 2f),
						func(5f, 13f),
						func(2.5f, 10.5f)
					});
					g.DrawLines(pen4, new PointF[3]
					{
						func(11f, 14f),
						func(11f, 3f),
						func(13.5f, 5.5f)
					});
					break;
				}
			}
			case "text":
			{
				Pen pen = new Pen(UiStyle.Sub, 1.3f);
				pen.StartCap = LineCap.Round;
				pen.EndCap = LineCap.Round;
				using (Pen pen3 = pen)
				{
					g.DrawLine(pen3, func(3f, 4f), func(13f, 4f));
					g.DrawLine(pen3, func(3f, 8f), func(13f, 8f));
					g.DrawLine(pen3, func(3f, 12f), func(9f, 12f));
					break;
				}
			}
			default:
			{
				Pen pen = new Pen(UiStyle.Sub, 1.4f);
				pen.StartCap = LineCap.Round;
				pen.EndCap = LineCap.Round;
				using (Pen pen2 = pen)
				{
					g.DrawArc(pen2, x + w * 0.1f, y + h * 0.15f, w * 0.8f, h * 0.8f, 150f, 240f);
					g.DrawLine(pen2, func(8f, 9.5f), func(11.5f, 5f));
					break;
				}
			}
			}
		}

		private static void HwGlyph(Graphics g, string k, RectangleF r)
		{
			float x = r.X;
			float y = r.Y;
			float w = r.Width;
			float h = r.Height;
			Func<float, float, PointF> func = (float a, float b) => new PointF(x + a * w / 16f, y + b * h / 16f);
			Func<float, float, float, float, RectangleF> func2 = (float a, float b, float c, float d) => new RectangleF(x + a * w / 16f, y + b * h / 16f, c * w / 16f, d * h / 16f);
			Color sub = UiStyle.Sub;
			Pen pen = new Pen(sub, 1.3f);
			pen.StartCap = LineCap.Round;
			pen.EndCap = LineCap.Round;
			pen.LineJoin = LineJoin.Round;
			using (Pen pen2 = pen)
			{
				using (SolidBrush brush2 = new SolidBrush(sub))
				{
					using (SolidBrush brush4 = new SolidBrush(UiStyle.Accent))
					{
						switch (k)
						{
						case "cpu":
						case "ec":
						case "panelix":
						{
							g.DrawRectangle(pen2, x + w * 0.22f, y + h * 0.22f, w * 0.56f, h * 0.56f);
							for (int m = 0; m < 3; m++)
							{
								float num = 0.34f + (float)m * 0.16f;
								g.DrawLine(pen2, x + w * num, y + h * 0.05f, x + w * num, y + h * 0.22f);
								g.DrawLine(pen2, x + w * num, y + h * 0.78f, x + w * num, y + h * 0.95f);
								g.DrawLine(pen2, x + w * 0.05f, y + h * num, x + w * 0.22f, y + h * num);
								g.DrawLine(pen2, x + w * 0.78f, y + h * num, x + w * 0.95f, y + h * num);
							}
							if (k == "panelix")
							{
								g.FillRectangle(brush4, x + w * 0.38f, y + h * 0.38f, w * 0.24f, h * 0.24f);
							}
							else if (k == "cpu")
							{
								g.FillRectangle(brush2, x + w * 0.4f, y + h * 0.4f, w * 0.2f, h * 0.2f);
							}
							break;
						}
						case "mb":
							g.DrawRectangle(pen2, func2(1.5f, 1.5f, 13f, 13f).X, func2(1.5f, 1.5f, 13f, 13f).Y, 13f * w / 16f, 13f * h / 16f);
							g.DrawRectangle(pen2, x + 4f * w / 16f, y + 4f * h / 16f, 4f * w / 16f, 4f * h / 16f);
							g.DrawLine(pen2, func(10.5f, 3.5f), func(10.5f, 12.5f));
							g.DrawLine(pen2, func(12.5f, 3.5f), func(12.5f, 12.5f));
							g.DrawLine(pen2, func(3.5f, 11.5f), func(8f, 11.5f));
							break;
						case "memory":
						{
							g.DrawRectangle(pen2, x + 0.5f * w / 16f, y + 4f * h / 16f, 15f * w / 16f, 7f * h / 16f);
							for (int j = 0; j < 4; j++)
							{
								g.FillRectangle(brush2, func2(2f + (float)j * 3.2f, 5.5f, 2.2f, 3f));
							}
							g.DrawLine(pen2, func(2f, 11f), func(2f, 13f));
							g.DrawLine(pen2, func(6f, 11f), func(6f, 13f));
							g.DrawLine(pen2, func(10f, 11f), func(10f, 13f));
							g.DrawLine(pen2, func(14f, 11f), func(14f, 13f));
							break;
						}
						case "gpu":
							g.DrawRectangle(pen2, x + 1f * w / 16f, y + 3.5f * h / 16f, 14f * w / 16f, 8f * h / 16f);
							g.DrawEllipse(pen2, func2(3f, 4.5f, 6f, 6f));
							g.FillEllipse(brush2, func2(5.2f, 6.7f, 1.6f, 1.6f));
							g.DrawLine(pen2, func(11f, 6f), func(13f, 6f));
							g.DrawLine(pen2, func(11f, 9f), func(13f, 9f));
							g.DrawLine(pen2, func(4f, 11.5f), func(4f, 14f));
							g.DrawLine(pen2, func(4f, 14f), func(12f, 14f));
							break;
						case "storage":
							g.DrawRectangle(pen2, x + 1.5f * w / 16f, y + 3f * h / 16f, 13f * w / 16f, 10f * h / 16f);
							g.DrawLine(pen2, func(1.5f, 9.5f), func(14.5f, 9.5f));
							g.FillEllipse(brush4, func2(11f, 10.6f, 1.8f, 1.8f));
							g.DrawLine(pen2, func(3.5f, 11.5f), func(8f, 11.5f));
							break;
						case "wifi":
							g.DrawArc(pen2, func2(1f, 3f, 14f, 14f), 225f, 90f);
							g.DrawArc(pen2, func2(3.5f, 5.5f, 9f, 9f), 225f, 90f);
							g.DrawArc(pen2, func2(6f, 8f, 4f, 4f), 225f, 90f);
							g.FillEllipse(brush2, func2(7f, 11.5f, 2f, 2f));
							break;
						case "ethernet":
						{
							g.DrawPolygon(pen2, new PointF[8]
							{
								func(2f, 4f),
								func(14f, 4f),
								func(14f, 11f),
								func(11f, 11f),
								func(11f, 13.5f),
								func(5f, 13.5f),
								func(5f, 11f),
								func(2f, 11f)
							});
							for (int l = 0; l < 4; l++)
							{
								g.DrawLine(pen2, func(4.5f + (float)l * 2.3f, 4f), func(4.5f + (float)l * 2.3f, 6.5f));
							}
							break;
						}
						case "system":
							g.DrawRectangle(pen2, x + 1.5f * w / 16f, y + 2.5f * h / 16f, 13f * w / 16f, 8.5f * h / 16f);
							g.DrawLine(pen2, func(8f, 11f), func(8f, 13.5f));
							g.DrawLine(pen2, func(5f, 13.5f), func(11f, 13.5f));
							break;
						case "cooler":
						{
							GraphicsState gstate = g.Save();
							g.TranslateTransform(x + w / 2f, y + h / 2f);
							for (int i = 0; i < 4; i++)
							{
								g.FillEllipse(brush2, (0f - w) * 0.12f, (0f - h) * 0.48f, w * 0.26f, h * 0.42f);
								g.RotateTransform(90f);
							}
							g.Restore(gstate);
							break;
						}
						case "audio":
							g.FillPolygon(brush2, new PointF[6]
							{
								func(2f, 6f),
								func(5f, 6f),
								func(9f, 2.5f),
								func(9f, 13.5f),
								func(5f, 10f),
								func(2f, 10f)
							});
							g.DrawArc(pen2, func2(7f, 5f, 5f, 6f), -50f, 100f);
							g.DrawArc(pen2, func2(7f, 2.5f, 8f, 11f), -50f, 100f);
							break;
						case "music":
							g.FillEllipse(brush2, func2(2f, 10f, 5f, 4f));
							g.FillEllipse(brush2, func2(9f, 8.5f, 5f, 4f));
							g.DrawLine(pen2, func(6.6f, 12f), func(6.6f, 3f));
							g.DrawLine(pen2, func(13.6f, 10.5f), func(13.6f, 1.5f));
							g.DrawLine(pen2, func(6.6f, 3f), func(13.6f, 1.5f));
							g.DrawLine(pen2, func(6.6f, 5.2f), func(13.6f, 3.7f));
							break;
						case "weather":
						{
							using (SolidBrush brush3 = new SolidBrush(Yellow))
							{
								g.FillEllipse(brush3, func2(7.5f, 1.5f, 6.5f, 6.5f));
							}
							using (GraphicsPath graphicsPath = new GraphicsPath())
							{
								graphicsPath.AddEllipse(func2(1.5f, 7.5f, 6f, 6f));
								graphicsPath.AddEllipse(func2(4.5f, 5f, 7f, 7f));
								graphicsPath.AddEllipse(func2(8.5f, 7.5f, 6f, 6f));
								graphicsPath.AddRectangle(func2(4.5f, 10f, 7f, 3.5f));
								g.FillPath(brush2, graphicsPath);
								break;
							}
						}
						case "clock":
							g.DrawEllipse(pen2, func2(1.5f, 1.5f, 13f, 13f));
							g.DrawLine(pen2, func(8f, 8f), func(8f, 4f));
							g.DrawLine(pen2, func(8f, 8f), func(11f, 9.5f));
							break;
						case "game":
							g.DrawArc(pen2, func2(1f, 4.5f, 6f, 8f), 90f, 180f);
							g.DrawArc(pen2, func2(9f, 4.5f, 6f, 8f), 270f, 180f);
							g.DrawLine(pen2, func(4f, 4.5f), func(12f, 4.5f));
							g.DrawLine(pen2, func(4f, 12.5f), func(12f, 12.5f));
							g.DrawLine(pen2, func(3f, 8.5f), func(6f, 8.5f));
							g.DrawLine(pen2, func(4.5f, 7f), func(4.5f, 10f));
							g.FillEllipse(brush2, func2(10.5f, 7.5f, 2f, 2f));
							break;
						case "battery":
							g.DrawRectangle(pen2, x + 1.5f * w / 16f, y + 4.5f * h / 16f, 12f * w / 16f, 7f * h / 16f);
							g.FillRectangle(brush2, func2(13.5f, 6.5f, 1.5f, 3f));
							g.FillRectangle(brush2, func2(3f, 6f, 6f, 4f));
							break;
						case "psu":
						{
							g.DrawRectangle(pen2, x + 1.5f * w / 16f, y + 2.5f * h / 16f, 13f * w / 16f, 11f * h / 16f);
							using (SolidBrush brush = new SolidBrush(Yellow))
							{
								g.FillPolygon(brush, new PointF[6]
								{
									func(9f, 4f),
									func(5.5f, 8.5f),
									func(8f, 8.5f),
									func(7f, 12f),
									func(10.5f, 7.5f),
									func(8f, 7.5f)
								});
								break;
							}
						}
						default:
							g.DrawRectangle(pen2, x + w * 0.22f, y + h * 0.22f, w * 0.56f, h * 0.56f);
							break;
						}
					}
				}
			}
		}
	}
}
