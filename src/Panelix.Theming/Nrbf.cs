using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;

namespace Panelix.Theming
{
	public static class Nrbf
	{
		private sealed class Ref
		{
			public int Id;

			public Ref(int id)
			{
				Id = id;
			}
		}

		private sealed class NullRun
		{
			public int Count;

			public NullRun(int c)
			{
				Count = c;
			}
		}

		private sealed class ClassInfo
		{
			public string Name;

			public string[] Names;

			public byte[] Types;

			public object[] Extra;
		}

		private sealed class Reader
		{
			private readonly BinaryReader _r;

			public readonly Dictionary<int, object> Objects = new Dictionary<int, object>();

			private readonly Dictionary<int, ClassInfo> _classes = new Dictionary<int, ClassInfo>();

			public int RootId;

			public bool End;

			public Reader(Stream s)
			{
				_r = new BinaryReader(s, Encoding.UTF8);
			}

			private int VarLen()
			{
				int num = 0;
				int num2 = 0;
				do
				{
					byte b = _r.ReadByte();
					num |= (b & 0x7F) << num2;
					num2 += 7;
					if ((b & 0x80) == 0)
					{
						return num;
					}
				}
				while (num2 <= 35);
				throw new InvalidDataException("Bozuk uzunluk");
			}

			/// <summary>
			/// R07: dosyadan okunan her uzunluk/adet denetlenir. Kalan bayttan buyuk ya da negatif sayi bozuk ya da kotu
			/// niyetli dosya demektir; bellek tasmasiyla cokmek yerine okunamadi hatasi verilir.
			/// </summary>
			private int Count(int n, int perItem = 1)
			{
				long remaining = _r.BaseStream.Length - _r.BaseStream.Position;
				if (n < 0 || (long)n * (long)perItem > Math.Max(remaining, 100000L))
				{
					throw new InvalidDataException("Bozuk uzunluk " + n);
				}
				return n;
			}

			private int _depth;

			private string Str()
			{
				int count = Count(VarLen());
				return Encoding.UTF8.GetString(_r.ReadBytes(count));
			}

			private object Prim(int t)
			{
				switch (t)
				{
				case 1:
					return _r.ReadBoolean();
				case 2:
					return _r.ReadByte();
				case 3:
					return (char)_r.ReadByte();
				case 5:
					return Str();
				case 6:
					return _r.ReadDouble();
				case 7:
					return _r.ReadInt16();
				case 8:
					return _r.ReadInt32();
				case 9:
					return _r.ReadInt64();
				case 10:
					return _r.ReadSByte();
				case 11:
					return _r.ReadSingle();
				case 12:
					return _r.ReadInt64();
				case 13:
					return _r.ReadInt64();
				case 14:
					return _r.ReadUInt16();
				case 15:
					return _r.ReadUInt32();
				case 16:
					return _r.ReadUInt64();
				case 18:
					return Str();
				default:
					throw new InvalidDataException("Bilinmeyen ilkel tur " + t);
				}
			}

			private void TypeInfo(int n, out byte[] types, out object[] extra)
			{
				n = Count(n);
				types = new byte[n];
				extra = new object[n];
				for (int i = 0; i < n; i++)
				{
					types[i] = _r.ReadByte();
				}
				for (int j = 0; j < n; j++)
				{
					switch (types[j])
					{
					case 0:
					case 7:
						extra[j] = (int)_r.ReadByte();
						break;
					case 3:
						extra[j] = Str();
						break;
					case 4:
						Str();
						_r.ReadInt32();
						break;
					}
				}
			}

			private NObj Values(ClassInfo c)
			{
				NObj nObj = new NObj();
				nObj.Class = c.Name;
				NObj nObj2 = nObj;
				for (int i = 0; i < c.Names.Length; i++)
				{
					object value = ((c.Types[i] != 0) ? Record() : Prim((int)c.Extra[i]));
					nObj2.Fields[c.Names[i]] = value;
				}
				return nObj2;
			}

			public object Record()
			{
				// Ic ice kayitlarda yigin tasmasi (yakalanamaz cokme) olmasin
				if (++_depth > 2000)
				{
					throw new InvalidDataException("Cok derin ic ice kayit");
				}
				try
				{
					return RecordCore();
				}
				finally
				{
					_depth--;
				}
			}

			private object RecordCore()
			{
				byte b = _r.ReadByte();
				switch (b)
				{
				case 0:
					RootId = _r.ReadInt32();
					_r.ReadInt32();
					_r.ReadInt32();
					_r.ReadInt32();
					return null;
				case 12:
					_r.ReadInt32();
					Str();
					return null;
				case 2:
				case 3:
				case 4:
				case 5:
				{
					int key4 = _r.ReadInt32();
					ClassInfo classInfo2 = new ClassInfo();
					classInfo2.Name = Str();
					ClassInfo classInfo3 = classInfo2;
					int num5 = Count(_r.ReadInt32());
					classInfo3.Names = new string[num5];
					for (int k = 0; k < num5; k++)
					{
						classInfo3.Names[k] = Str();
					}
					if (b == 4 || b == 5)
					{
						TypeInfo(num5, out classInfo3.Types, out classInfo3.Extra);
					}
					else
					{
						classInfo3.Types = new byte[num5];
						classInfo3.Extra = new object[num5];
						for (int l = 0; l < num5; l++)
						{
							classInfo3.Types[l] = 2;
						}
					}
					if (b == 3 || b == 5)
					{
						_r.ReadInt32();
					}
					_classes[key4] = classInfo3;
					NObj nObj2 = Values(classInfo3);
					Objects[key4] = nObj2;
					return nObj2;
				}
				case 1:
				{
					int key2 = _r.ReadInt32();
					int key3 = _r.ReadInt32();
					ClassInfo classInfo = _classes[key3];
					_classes[key2] = classInfo;
					NObj nObj = Values(classInfo);
					Objects[key2] = nObj;
					return nObj;
				}
				case 6:
				{
					int key5 = _r.ReadInt32();
					string text = Str();
					Objects[key5] = text;
					return text;
				}
				case 8:
				{
					int t = _r.ReadByte();
					return Prim(t);
				}
				case 9:
					return new Ref(_r.ReadInt32());
				case 10:
					return null;
				case 13:
					return new NullRun(_r.ReadByte());
				case 14:
				{
					int num9 = _r.ReadInt32();
					if (num9 < 0)
					{
						throw new InvalidDataException("Bozuk bos dizi sayisi");
					}
					return new NullRun(num9);
				}
				case 15:
				{
					int key7 = _r.ReadInt32();
					int num7 = Count(_r.ReadInt32());
					int num8 = _r.ReadByte();
					object obj;
					if (num8 == 2)
					{
						obj = _r.ReadBytes(num7);
					}
					else
					{
						object[] array3 = new object[num7];
						for (int m = 0; m < num7; m++)
						{
							array3[m] = Prim(num8);
						}
						obj = array3;
					}
					Objects[key7] = obj;
					return obj;
				}
				case 16:
				case 17:
				{
					int key6 = _r.ReadInt32();
					int num6 = Count(_r.ReadInt32());
					object[] array2 = new object[num6];
					Objects[key6] = array2;
					FillArray(array2, -1, null);
					return array2;
				}
				case 7:
				{
					int key = _r.ReadInt32();
					int num = _r.ReadByte();
					int num2 = _r.ReadInt32();
					if (num2 < 1 || num2 > 32)
					{
						throw new InvalidDataException("Bozuk dizi boyutu");
					}
					long num3 = 1L;
					for (int i = 0; i < num2; i++)
					{
						num3 *= Count(_r.ReadInt32());
						if (num3 > 50000000)
						{
							throw new InvalidDataException("Dizi cok buyuk");
						}
					}
					Count((int)num3);
					if (num == 3 || num == 4 || num == 5)
					{
						for (int j = 0; j < num2; j++)
						{
							_r.ReadInt32();
						}
					}
					int num4 = _r.ReadByte();
					object ex = null;
					switch (num4)
					{
					case 0:
					case 7:
						ex = (int)_r.ReadByte();
						break;
					case 3:
						ex = Str();
						break;
					case 4:
						Str();
						_r.ReadInt32();
						break;
					}
					if (num3 > 50000000)
					{
						throw new InvalidDataException("Dizi cok buyuk");
					}
					object[] array = new object[num3];
					Objects[key] = array;
					FillArray(array, num4, ex);
					return array;
				}
				case 11:
					End = true;
					return null;
				default:
					throw new InvalidDataException("Bilinmeyen kayit turu " + b + " (konum " + (_r.BaseStream.Position - 1) + ")");
				}
			}

			private void FillArray(object[] a, int bt, object ex)
			{
				int num = 0;
				while (num < a.Length)
				{
					if (bt == 0)
					{
						a[num++] = Prim((int)ex);
						continue;
					}
					object obj = Record();
					if (obj is NullRun nullRun)
					{
						num += nullRun.Count;
					}
					else
					{
						a[num++] = obj;
					}
				}
			}
		}

		private sealed class ReferenceEqualityComparer : IEqualityComparer<object>
		{
			public static readonly ReferenceEqualityComparer Instance = new ReferenceEqualityComparer();

			public new bool Equals(object a, object b)
			{
				return object.ReferenceEquals(a, b);
			}

			public int GetHashCode(object o)
			{
				return RuntimeHelpers.GetHashCode(o);
			}
		}

		public static object Read(Stream s)
		{
			if (s.CanSeek && s.Length > 67108864)
			{
				throw new InvalidDataException("Tema dosyasi cok buyuk (64 MB ustu)");
			}
			Reader reader = new Reader(s);
			int num = 0;
			while (!reader.End && s.Position < s.Length && num++ < 10000000)
			{
				reader.Record();
			}
			HashSet<object> seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
			foreach (object value2 in reader.Objects.Values)
			{
				Resolve(value2, reader.Objects, seen);
			}
			reader.Objects.TryGetValue(reader.RootId, out var value);
			return value;
		}

		private static object Deref(object v, Dictionary<int, object> objs)
		{
			if (!(v is Ref @ref))
			{
				return v;
			}
			objs.TryGetValue(@ref.Id, out var value);
			return value;
		}

		// Kimlikli her kayit Objects'te oldugu icin Read tek tek hepsini cozer; ozyineleme gerekmez (derin zincirde yigin tasmasi olmasin)
		private static void Resolve(object o, Dictionary<int, object> objs, HashSet<object> seen)
		{
			if (o == null || o is string || o is byte[] || !seen.Add(o))
			{
				return;
			}
			if (o is NObj nObj)
			{
				List<string> list = new List<string>(nObj.Fields.Keys);
				{
					foreach (string item in list)
					{
						object obj = Deref(nObj.Fields[item], objs);
						nObj.Fields[item] = obj;
					}
					return;
				}
			}
			if (o is object[] array)
			{
				for (int i = 0; i < array.Length; i++)
				{
					array[i] = Deref(array[i], objs);
				}
			}
		}

		public static List<object> Items(object list)
		{
			List<object> list2 = new List<object>();
			NObj nObj = list as NObj;
			if (nObj == null)
			{
				return list2;
			}
			NObj nObj2 = (nObj.Get("items") as NObj) ?? (nObj.Get("Collection`1+items") as NObj);
			if (nObj2 != null)
			{
				nObj = nObj2;
			}
			object[] array = nObj.Get("_items") as object[];
			int val = nObj.Int("_size", (array != null) ? array.Length : 0);
			if (array != null)
			{
				for (int i = 0; i < Math.Min(val, array.Length); i++)
				{
					list2.Add(array[i]);
				}
			}
			return list2;
		}
	}
}
