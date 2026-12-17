using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace Panelix.App
{
	public sealed class NumberStepper : Control, IThemed
	{
		public double Min;

		public double Max = 100.0;

		public double Step = 1.0;

		public double Value;

		public string Unit = string.Empty;

		private readonly KField _field = new KField();

		private readonly KButton _minus = new KButton("−", "icon");

		private readonly KButton _plus = new KButton("+", "icon");

		private bool _silent;

		public event Action ValueChanged;

		public NumberStepper()
		{
			base.Controls.Add(_field);
			base.Controls.Add(_minus);
			base.Controls.Add(_plus);
			KButton minus = _minus;
			Font font = UiStyle.F(18f);
			_plus.Font = font;
			minus.Font = font;
			_minus.Click += delegate
			{
				Set(Value - Step);
			};
			_plus.Click += delegate
			{
				Set(Value + Step);
			};
			_field.Committed += delegate
			{
				if (TryParse(_field.Text.Replace(Unit.Trim(), string.Empty), out var v))
				{
					Set(v);
				}
				else
				{
					ShowValue();
				}
			};
			base.HandleCreated += delegate
			{
				ShowValue();
			};
			base.Height = 34;
		}

		public static bool TryParse(string s, out double v)
		{
			s = (s ?? string.Empty).Trim().Replace("°", string.Empty).Replace("px", string.Empty)
				.Trim();
			return double.TryParse(s.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out v);
		}

		private void ShowValue()
		{
			_field.Text = Value.ToString((!(Step < 1.0)) ? "0.#" : "0.#", Lang.Culture) + Unit;
		}

		public void SetSilently(double v)
		{
			_silent = true;
			try
			{
				Value = v;
				if (!_field.Focused)
				{
					ShowValue();
				}
			}
			finally
			{
				_silent = false;
			}
		}

		private void Set(double v)
		{
			v = Math.Max(Min, Math.Min(Max, v));
			bool flag = Math.Abs(v - Value) > 1E-09;
			Value = v;
			ShowValue();
			if (flag && !_silent)
			{
				this.ValueChanged?.Invoke();
			}
		}

		protected override void OnLayout(LayoutEventArgs e)
		{
			int height = base.Height;
			_minus.SetBounds(base.Width - 2 * height - 4, 0, height, height);
			_plus.SetBounds(base.Width - height, 0, height, height);
			_field.SetBounds(0, 0, base.Width - 2 * height - 10, base.Height);
			base.OnLayout(e);
		}

		public void Restyle()
		{
			Invalidate(invalidateChildren: true);
		}

		protected override void OnPaint(PaintEventArgs e)
		{
			e.Graphics.Clear((base.Parent == null) ? UiStyle.Back : UiStyle.InheritBack(this));
		}
	}
}
