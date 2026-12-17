namespace Panelix.Display
{
	public class ComPortInfo
	{
		public string Port;

		public string DeviceId;

		public string Name;

		public bool IsAwakeScreen;

		public bool IsSleepingScreen;

		public override string ToString()
		{
			return Port + " - " + Name;
		}
	}
}
