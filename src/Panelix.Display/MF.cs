using System;
using System.Runtime.InteropServices;

namespace Panelix.Display
{
	internal static class MF
	{
		[ComImport]
		[Guid("2cd2d921-c447-44a7-a13c-4adabfc247e3")]
		[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		public interface IMFAttributes
		{
			void _GetItem();

			void _GetItemType();

			void _CompareItem();

			void _Compare();

			[PreserveSig]
			int GetUINT32([In][MarshalAs(UnmanagedType.LPStruct)] Guid key, out int v);

			[PreserveSig]
			int GetUINT64([In][MarshalAs(UnmanagedType.LPStruct)] Guid key, out long v);

			void _GetDouble();

			void _GetGUID();

			void _GetStringLength();

			void _GetString();

			void _GetAllocatedString();

			void _GetBlobSize();

			void _GetBlob();

			void _GetAllocatedBlob();

			void _GetUnknown();

			void _SetItem();

			void _DeleteItem();

			void _DeleteAllItems();

			[PreserveSig]
			int SetUINT32([In][MarshalAs(UnmanagedType.LPStruct)] Guid key, int v);

			[PreserveSig]
			int SetUINT64([In][MarshalAs(UnmanagedType.LPStruct)] Guid key, long v);

			void _SetDouble();

			[PreserveSig]
			int SetGUID([In][MarshalAs(UnmanagedType.LPStruct)] Guid key, [In][MarshalAs(UnmanagedType.LPStruct)] Guid v);

			void _SetString();

			void _SetBlob();

			void _SetUnknown();

			void _LockStore();

			void _UnlockStore();

			void _GetCount();

			void _GetItemByIndex();

			void _CopyAllItems();
		}

		[ComImport]
		[Guid("44ae0fa8-ea31-4109-8d2e-4cae4997c555")]
		[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		public interface IMFMediaType
		{
			void _GetItem();

			void _GetItemType();

			void _CompareItem();

			void _Compare();

			[PreserveSig]
			int GetUINT32([In][MarshalAs(UnmanagedType.LPStruct)] Guid key, out int v);

			[PreserveSig]
			int GetUINT64([In][MarshalAs(UnmanagedType.LPStruct)] Guid key, out long v);

			void _GetDouble();

			void _GetGUID();

			void _GetStringLength();

			void _GetString();

			void _GetAllocatedString();

			void _GetBlobSize();

			void _GetBlob();

			void _GetAllocatedBlob();

			void _GetUnknown();

			void _SetItem();

			void _DeleteItem();

			void _DeleteAllItems();

			[PreserveSig]
			int SetUINT32([In][MarshalAs(UnmanagedType.LPStruct)] Guid key, int v);

			[PreserveSig]
			int SetUINT64([In][MarshalAs(UnmanagedType.LPStruct)] Guid key, long v);

			void _SetDouble();

			[PreserveSig]
			int SetGUID([In][MarshalAs(UnmanagedType.LPStruct)] Guid key, [In][MarshalAs(UnmanagedType.LPStruct)] Guid v);

			void _SetString();

			void _SetBlob();

			void _SetUnknown();

			void _LockStore();

			void _UnlockStore();

			void _GetCount();

			void _GetItemByIndex();

			void _CopyAllItems();

			void _GetMajorType();

			void _IsCompressedFormat();

			void _IsEqual();

			void _GetRepresentation();

			void _FreeRepresentation();
		}

		[ComImport]
		[Guid("c40a00f2-b93a-4d80-ae8c-5a1c634f58e4")]
		[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		public interface IMFSample
		{
			void _GetItem();

			void _GetItemType();

			void _CompareItem();

			void _Compare();

			void _GetUINT32();

			void _GetUINT64();

			void _GetDouble();

			void _GetGUID();

			void _GetStringLength();

			void _GetString();

			void _GetAllocatedString();

			void _GetBlobSize();

			void _GetBlob();

			void _GetAllocatedBlob();

			void _GetUnknown();

			void _SetItem();

			void _DeleteItem();

			void _DeleteAllItems();

			void _SetUINT32();

			void _SetUINT64();

			void _SetDouble();

			void _SetGUID();

			void _SetString();

			void _SetBlob();

			void _SetUnknown();

			void _LockStore();

			void _UnlockStore();

			void _GetCount();

			void _GetItemByIndex();

			void _CopyAllItems();

			void _GetSampleFlags();

			void _SetSampleFlags();

			void _GetSampleTime();

			[PreserveSig]
			int SetSampleTime(long t);

			[PreserveSig]
			int GetSampleDuration(out long d);

			[PreserveSig]
			int SetSampleDuration(long d);

			void _GetBufferCount();

			void _GetBufferByIndex();

			[PreserveSig]
			int ConvertToContiguousBuffer(out IMFMediaBuffer buf);

			[PreserveSig]
			int AddBuffer(IMFMediaBuffer buf);

			void _RemoveBufferByIndex();

			void _RemoveAllBuffers();

			void _GetTotalLength();

			void _CopyToBuffer();
		}

		[ComImport]
		[Guid("045FA593-8799-42b8-BC8D-8968C6453507")]
		[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		public interface IMFMediaBuffer
		{
			[PreserveSig]
			int Lock(out IntPtr p, out int max, out int cur);

			[PreserveSig]
			int Unlock();

			void _GetCurrentLength();

			[PreserveSig]
			int SetCurrentLength(int len);

			void _GetMaxLength();
		}

		[ComImport]
		[Guid("3137f1cd-fe5e-4805-a5d8-fb477448cb3d")]
		[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		public interface IMFSinkWriter
		{
			[PreserveSig]
			int AddStream(IMFMediaType target, out int index);

			[PreserveSig]
			int SetInputMediaType(int index, IMFMediaType input, IMFAttributes encodingParams);

			[PreserveSig]
			int BeginWriting();

			[PreserveSig]
			int WriteSample(int index, IMFSample sample);

			void _SendStreamTick();

			void _PlaceMarker();

			void _NotifyEndOfSegment();

			void _Flush();

			[PreserveSig]
			int Finalize_();

			void _GetServiceForStream();

			void _GetStatistics();
		}

		[ComImport]
		[Guid("70ae66f2-c809-4e4f-8915-bdcb406b7993")]
		[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
		public interface IMFSourceReader
		{
			[PreserveSig]
			int GetStreamSelection(int stream, out bool selected);

			[PreserveSig]
			int SetStreamSelection(int stream, bool selected);

			[PreserveSig]
			int GetNativeMediaType(int stream, int index, out IMFMediaType t);

			[PreserveSig]
			int GetCurrentMediaType(int stream, out IMFMediaType t);

			[PreserveSig]
			int SetCurrentMediaType(int stream, IntPtr reserved, IMFMediaType t);

			void _SetCurrentPosition();

			[PreserveSig]
			int ReadSample(int stream, int control, out int actualStream, out int flags, out long timestamp, out IMFSample sample);

			void _Flush();

			void _GetServiceForStream();

			void _GetPresentationAttribute();
		}

		public const int MF_VERSION = 131184;

		public const int FIRST_VIDEO_STREAM = -4;

		public const int ALL_STREAMS = -2;

		public const int ERROR = 1;

		public const int ENDOFSTREAM = 2;

		public const int CURRENTMEDIATYPECHANGED = 32;

		public static readonly Guid MF_MT_MAJOR_TYPE = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");

		public static readonly Guid MF_MT_SUBTYPE = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");

		public static readonly Guid MF_MT_FRAME_SIZE = new Guid("1652c33d-d6b2-4012-b834-72030849a37d");

		public static readonly Guid MF_MT_FRAME_RATE = new Guid("c459a2e8-3d2c-4e44-b132-fee5156c7bb0");

		public static readonly Guid MF_MT_DEFAULT_STRIDE = new Guid("644b4e48-1e02-4516-b0eb-c01ca9d49ac6");

		public static readonly Guid MFMediaType_Video = new Guid("73646976-0000-0010-8000-00AA00389B71");

		public static readonly Guid MFVideoFormat_RGB32 = new Guid("00000016-0000-0010-8000-00AA00389B71");

		public static readonly Guid MFVideoFormat_H264 = new Guid("34363248-0000-0010-8000-00AA00389B71");

		public static readonly Guid MFVideoFormat_NV12 = new Guid("3231564E-0000-0010-8000-00AA00389B71");

		public static readonly Guid MF_MT_AVG_BITRATE = new Guid("20332624-fb0d-4d9e-bd0d-cbf6786c102e");

		public static readonly Guid MF_MT_INTERLACE_MODE = new Guid("e2724bb8-e676-4806-b4b2-a8d6efb44ccd");

		public static readonly Guid MF_MT_PIXEL_ASPECT_RATIO = new Guid("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6");

		public static readonly Guid MF_MT_MPEG2_PROFILE = new Guid("ad76a80b-2d5c-4e0b-b375-64e520137036");

		public static readonly Guid MF_TRANSCODE_CONTAINERTYPE = new Guid("150ff23f-4abc-478b-ac4f-e1916fba1cca");

		public static readonly Guid MFTranscodeContainerType_MPEG4 = new Guid("dc6cd05d-b9d0-40ef-bd35-fa622c1ab28a");

		public static readonly Guid MF_SINK_WRITER_DISABLE_THROTTLING = new Guid("08b845d8-2b74-4afe-9d53-be16d2d5ae4f");

		public static readonly Guid MF_READWRITE_ENABLE_HARDWARE_TRANSFORMS = new Guid("a634a91c-822b-41b9-a494-4de4643612b0");

		public static readonly Guid MF_SOURCE_READER_ENABLE_ADVANCED_VIDEO_PROCESSING = new Guid("0f81da2c-b537-4672-a8b2-a681b17307a3");

		[DllImport("mfplat.dll")]
		public static extern int MFStartup(int version, int flags);

		[DllImport("mfplat.dll")]
		public static extern int MFCreateAttributes(out IMFAttributes attr, int size);

		[DllImport("mfplat.dll")]
		public static extern int MFCreateMediaType(out IMFMediaType t);

		[DllImport("mfplat.dll")]
		public static extern int MFCreateSample(out IMFSample s);

		[DllImport("mfplat.dll")]
		public static extern int MFCreateMemoryBuffer(int max, out IMFMediaBuffer b);

		[DllImport("mfreadwrite.dll")]
		public static extern int MFCreateSinkWriterFromURL([MarshalAs(UnmanagedType.LPWStr)] string url, IntPtr byteStream, IMFAttributes attr, out IMFSinkWriter writer);

		[DllImport("mfreadwrite.dll")]
		public static extern int MFCreateSourceReaderFromURL([MarshalAs(UnmanagedType.LPWStr)] string url, IMFAttributes attr, out IMFSourceReader reader);

		public static void Check(int hr, string what)
		{
			if (hr < 0)
			{
				throw new Exception(what + " (0x" + hr.ToString("X8") + ")");
			}
		}
	}
}
