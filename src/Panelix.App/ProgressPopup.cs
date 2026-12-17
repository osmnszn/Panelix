using System;
using System.Drawing;
using System.Windows.Forms;

namespace Panelix.App
{
	public sealed class ProgressPopup : PanelDialog
	{
		public sealed class State
		{
			public string Text;

			public double Progress = -1.0;

			public bool Done;

			public string Error;

			public static State Busy(string t, double p = -1.0)
			{
				State state = new State();
				state.Text = t;
				state.Progress = p;
				return state;
			}

			public static State Ok(string t)
			{
				State state = new State();
				state.Text = t;
				state.Done = true;
				state.Progress = 1.0;
				return state;
			}

			public static State Fail(string t)
			{
				State state = new State();
				state.Error = t;
				state.Done = true;
				return state;
			}
		}

		private readonly Func<State> _poll;

		private readonly Label _text;

		private readonly KProgress _bar;

		private readonly KButton _hide;

		private readonly KButton _cancelBtn;

		private readonly Action _onCancel;

		private readonly string _cancellingText;

		private readonly string _cancelledText;

		private DateTime? _cancelledAt;

		private readonly Timer _timer = new Timer
		{
			Interval = 200
		};

		private bool _errorShown;

		private readonly DateTime _start = DateTime.Now;

		private readonly int _timeoutSec;

		private DateTime? _doneAt;

		private ProgressPopup(string title, Func<State> poll, int timeoutSec, Action onCancel, string cancellingText, string cancelledText)
			: base(title, null, 480)
		{
			_poll = poll;
			_timeoutSec = timeoutSec;
			_onCancel = onCancel;
			_cancellingText = cancellingText ?? T("İptal ediliyor… (yükleme sürüyorsa ekran kısa süre yeniden başlatılır)");
			_cancelledText = cancelledText ?? T("İptal edildi. Önceki seçime dönüldü.");
			int bodyWidth = base.BodyWidth;
			_text = Ui.Put(Body, Ui.Lbl(T("Başlıyor…"), UiStyle.F(15f), null, (!Lang.Rtl) ? ContentAlignment.TopLeft : ContentAlignment.TopRight), 0, 0, bodyWidth, 44);
			_text.AutoEllipsis = false;
			_bar = Ui.Put(Body, new KProgress
			{
				Value = -1.0
			}, 0, 54, bodyWidth, 6);
			_hide = AddButton(T("Arka planda devam et"), "secondary", delegate
			{
				Close();
			});
			_cancelBtn = AddButton(T("İptal"), "danger", delegate
			{
				if (_cancelledAt.HasValue)
				{
					return;
				}
				_cancelledAt = DateTime.Now;
				_cancelBtn.Enabled = false;
				_hide.Enabled = false;
				_text.ForeColor = UiStyle.Bad;
				_text.Text = _cancellingText;
				_bar.Value = -1.0;
				try
				{
					_onCancel();
				}
				catch (Exception ex)
				{
					_text.Text = T("İptal edilemedi:") + " " + ex.Message;
				}
			});
			_cancelBtn.Visible = onCancel != null;
			CancelAction = delegate
			{
				Close();
			};
			Finish(60);
			_timer.Tick += delegate
			{
				Tick();
			};
			base.Shown += delegate
			{
				Tick();
				_timer.Start();
			};
		}

		private static string T(string s)
		{
			return Lang.T(s);
		}

		private void Tick()
		{
			if (_cancelledAt.HasValue)
			{
				double totalSeconds = (DateTime.Now - _cancelledAt.Value).TotalSeconds;
				if (totalSeconds > 1.5)
				{
					_text.Text = _cancelledText;
				}
				if (totalSeconds > 3.0)
				{
					Close();
				}
				return;
			}
			State state;
			try
			{
				state = _poll() ?? State.Busy("…");
			}
			catch (Exception ex)
			{
				state = State.Fail(ex.Message);
			}
			if (_doneAt.HasValue)
			{
				if ((DateTime.Now - _doneAt.Value).TotalMilliseconds > 1500.0)
				{
					Close();
				}
			}
			else if (_errorShown)
			{
				if (state.Error == null && state.Done)
				{
					_errorShown = false;
					_bar.Value = 1.0;
					_bar.FillColor = UiStyle.Ok;
					_text.ForeColor = UiStyle.Ok;
					_text.Text = "✓ " + (state.Text ?? T("Tamam."));
					_doneAt = DateTime.Now.AddSeconds(1.5);
				}
				else if ((DateTime.Now - _start).TotalSeconds > (double)(_timeoutSec + 300))
				{
					_timer.Stop();
				}
			}
			else if (state.Error != null)
			{
				_errorShown = true;
				_bar.Value = 0.0;
				_bar.FillColor = UiStyle.Bad;
				_text.ForeColor = UiStyle.Bad;
				_text.Text = state.Error;
				_cancelBtn.Visible = false;
				_hide.Text = T("Kapat");
				_hide.Enabled = true;
			}
			else if (state.Done)
			{
				_bar.Value = 1.0;
				_bar.FillColor = UiStyle.Ok;
				_cancelBtn.Visible = false;
				_text.ForeColor = UiStyle.Ok;
				_text.Text = "✓ " + (state.Text ?? T("Tamam."));
				_doneAt = DateTime.Now;
			}
			else
			{
				_text.Text = state.Text ?? string.Empty;
				_bar.Value = ((!(state.Progress >= 0.0)) ? (-1.0) : Math.Min(1.0, state.Progress));
				if ((DateTime.Now - _start).TotalSeconds > (double)_timeoutSec)
				{
					_timer.Stop();
					_text.Text = (state.Text ?? string.Empty) + "\n" + T("Beklenenden uzun sürüyor; işlem arka planda devam ediyor.");
					_hide.Text = T("Kapat");
				}
			}
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				_timer.Dispose();
			}
			base.Dispose(disposing);
		}

		public static void Run(IWin32Window owner, string title, Func<State> poll, int timeoutSec = 180, Action onCancel = null, string cancellingText = null, string cancelledText = null)
		{
			ProgressPopup progressPopup = new ProgressPopup(title, poll, timeoutSec, onCancel, cancellingText, cancelledText);
			Form form = owner as Form;
			if (form == null && owner is Control)
			{
				form = ((Control)owner).FindForm();
			}
			if (form != null && form.Visible && form.WindowState != FormWindowState.Minimized)
			{
				progressPopup.StartPosition = FormStartPosition.Manual;
				progressPopup.Show(form);
			}
			else
			{
				progressPopup.StartPosition = FormStartPosition.CenterScreen;
				progressPopup.Show();
			}
		}
	}
}
