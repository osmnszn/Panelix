namespace Panelix.Display
{
	public sealed class DeviceVideoPrep
	{
		public string Key;

		public string LocalPath;

		public string RemotePath;

		public string Error;

		public volatile bool Ready;

		public double Progress;

		/// <summary>Kullanici iptal etti (R06): donusturme durur, yarim .tmp dosyasi silinir.</summary>
		public volatile bool Cancel;
	}
}
