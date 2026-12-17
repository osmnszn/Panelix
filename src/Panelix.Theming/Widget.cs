using System.Web.Script.Serialization;

namespace Panelix.Theming
{
	public class Widget
	{
		public string Type = "text";

		public int X;

		public int Y;

		public int W;

		public int H;

		public string Key;

		public string Text;

		public string Suffix;

		public string Format;

		public bool NoUnit;

		public float Size = 14f;

		public bool Bold;

		public string Font;

		public string Color = "#E6EDF3";

		public string Color2;

		public string Back;

		public string Border;

		public string Align = "left";

		public double Min;

		public double Max = 100.0;

		public double? Warn;

		public double? Crit;

		public string WarnColor = "#F2C14E";

		public string CritColor = "#FF5C5C";

		public double? Low;

		public string LowColor = "#FF9F0A";

		public int Radius;

		public int Thickness = 10;

		public int Points = 60;

		public bool AutoMax;

		public string Image;

		public string Key2;

		public int Segments;

		public double Gap;

		public double Scale = 1.0;

		public string Anchor;

		public float Start = 135f;

		public float Sweep = 270f;

		public bool Flat;

		public int Direction;

		public bool Hidden;

		public bool Fit;

		public string ShowIf;

		public bool Labels;

		public string Name;

		public string Anim;

		public string Style;

		/// <summary>Sayfali temada ogenin sayfasi (1..N). 0 = her sayfada gorunur.</summary>
		public int Page;

		public Widget Copy()
		{
			return (Widget)MemberwiseClone();
		}

		public Widget Clone()
		{
			JavaScriptSerializer javaScriptSerializer = new JavaScriptSerializer();
			return javaScriptSerializer.Deserialize<Widget>(javaScriptSerializer.Serialize(this));
		}
	}
}
