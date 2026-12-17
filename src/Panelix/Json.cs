using System.Text;

namespace Panelix
{
	public static class Json
	{
		public static string Pretty(string json)
		{
			StringBuilder stringBuilder = new StringBuilder();
			int num = 0;
			bool flag = false;
			for (int i = 0; i < json.Length; i++)
			{
				char c = json[i];
				if (c == '"' && (i == 0 || json[i - 1] != '\\'))
				{
					flag = !flag;
				}
				if (flag)
				{
					stringBuilder.Append(c);
					continue;
				}
				switch (c)
				{
				case '[':
				case '{':
					stringBuilder.Append(c);
					stringBuilder.Append('\n');
					num++;
					stringBuilder.Append(new string(' ', num * 2));
					break;
				case ']':
				case '}':
					stringBuilder.Append('\n');
					num--;
					stringBuilder.Append(new string(' ', num * 2));
					stringBuilder.Append(c);
					break;
				case ',':
					stringBuilder.Append(c);
					stringBuilder.Append('\n');
					stringBuilder.Append(new string(' ', num * 2));
					break;
				case ':':
					stringBuilder.Append(": ");
					break;
				default:
					stringBuilder.Append(c);
					break;
				}
			}
			return stringBuilder.ToString();
		}
	}
}
