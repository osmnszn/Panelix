using System.Windows.Forms;
using Panelix.Sensors;

namespace Panelix.App
{
	public sealed class SensorPicker : PanelDialog
	{
		private readonly KField _search;

		private readonly SensorTreeView _tree;

		private readonly Snapshot _snap;

		public string Result { get; private set; }

		public SensorPicker(Snapshot snap, string current, bool optional)
			: base(Lang.T("Sensör seç"), Lang.T("Aramak için yazın; bir sensöre çift tıklayın ya da seçip Seç'e basın."), 720)
		{
			SensorPicker sensorPicker = this;
			_snap = snap;
			int bodyWidth = base.BodyWidth;
			_search = Ui.Put(Body, new KField
			{
				Placeholder = Lang.T("Ara: sıcaklık, fan, ağ…")
			}, 0, 0, bodyWidth, 38);
			_tree = Ui.Put(Body, new SensorTreeView
			{
				PickMode = true
			}, 0, 50, bodyWidth, 440);
			_tree.Picked += delegate(string k)
			{
				sensorPicker.Result = k;
				sensorPicker.DialogResult = DialogResult.OK;
				sensorPicker.Close();
			};
			_search.TextChanged += delegate
			{
				sensorPicker._tree.Filter = (sensorPicker._search.Text ?? string.Empty).Trim();
				sensorPicker._tree.SetData(sensorPicker._snap);
			};
			_search.Committed += delegate
			{
			};
			AddButton(Lang.T("Seç"), "primary", Pick);
			if (optional)
			{
				AddButton(Lang.T("Sensör yok"), "secondary", delegate
				{
					sensorPicker.Result = null;
					sensorPicker.DialogResult = DialogResult.OK;
					sensorPicker.Close();
				});
			}
			AddButton(Lang.T("Vazgeç"), "secondary", delegate
			{
				sensorPicker.Close();
			});
			Finish(490);
			_tree.SetData(_snap);
			if (!string.IsNullOrEmpty(current))
			{
				base.Shown += delegate
				{
					sensorPicker._tree.Select(current);
				};
			}
			base.Shown += delegate
			{
				sensorPicker._search.Focus();
			};
		}

		private void Pick()
		{
			string selectedPickKey = _tree.SelectedPickKey;
			if (!string.IsNullOrEmpty(selectedPickKey))
			{
				Result = selectedPickKey;
				base.DialogResult = DialogResult.OK;
				Close();
			}
		}
	}
}
