using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace Protobot.Builds {
    // V2 (build 101): writes an H.264 MP4 through Windows' own Media Foundation (its sink writer and the H.264 encoder every
    // Windows 7+ has), so nothing has to be shipped or downloaded for videos (FFmpeg would be ~80 MB). Frames are RGBA
    // bytes as Unity reads them (bottom row first). Windows only: `Available` is false elsewhere.
    // The COM interfaces are called through their vtables (slot numbers from mfobjects.h / mfreadwrite.h), which works the
    // same in Mono and IL2CPP without COM interop.
    public sealed class VideoWriter : IVideoFile {
        public static bool Available => Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.WindowsEditor;

        public readonly int width, height, fps;
        public int Width => width;
        public int Height => height;
        public string Path { get; }
        private IntPtr writer;
        private uint stream;
        private long frame;
        private byte[] row;
        private bool started;

        private static readonly Guid MF_MT_MAJOR_TYPE = new("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
        private static readonly Guid MF_MT_SUBTYPE = new("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
        private static readonly Guid MF_MT_AVG_BITRATE = new("20332624-fb0d-4d9e-bd0d-cbf6786c102e");
        private static readonly Guid MF_MT_INTERLACE_MODE = new("e2724bb8-e676-4806-b4b2-a8d6efb44ccd");
        private static readonly Guid MF_MT_FRAME_SIZE = new("1652c33d-d6b2-4012-b834-72030849a37d");
        private static readonly Guid MF_MT_FRAME_RATE = new("c459a2e8-3d2c-4e44-b132-fee5156c7bb0");
        private static readonly Guid MF_MT_PIXEL_ASPECT_RATIO = new("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6");
        private static readonly Guid MF_MT_DEFAULT_STRIDE = new("644b4e48-1e02-4516-b0eb-c01ca9d49ac6");
        private static readonly Guid MF_READWRITE_ENABLE_HARDWARE_TRANSFORMS = new("a634a91c-822b-41b9-a494-4de4643612b0");
        private static readonly Guid MFMediaType_Video = new("73646976-0000-0010-8000-00AA00389B71");
        private static readonly Guid MFVideoFormat_H264 = new("34363248-0000-0010-8000-00AA00389B71");
        private static readonly Guid MFVideoFormat_RGB32 = new("00000016-0000-0010-8000-00AA00389B71");

        [DllImport("mfplat.dll")] private static extern int MFStartup(uint version, uint flags);
        [DllImport("mfplat.dll")] private static extern int MFShutdown();
        [DllImport("mfplat.dll")] private static extern int MFCreateMediaType(out IntPtr type);
        [DllImport("mfplat.dll")] private static extern int MFCreateAttributes(out IntPtr attributes, uint size);
        [DllImport("mfplat.dll")] private static extern int MFCreateSample(out IntPtr sample);
        [DllImport("mfplat.dll")] private static extern int MFCreateMemoryBuffer(uint length, out IntPtr buffer);
        [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode)]
        private static extern int MFCreateSinkWriterFromURL(string url, IntPtr byteStream, IntPtr attributes, out IntPtr writer);

        // vtable slots
        private const int Release = 2;
        private const int SetUINT32 = 21, SetUINT64 = 22, SetGUID = 24;                       // IMFAttributes
        private const int AddStream = 3, SetInputMediaType = 4, BeginWriting = 5, WriteSample = 6, FinalizeWriting = 11;   // IMFSinkWriter
        private const int Lock = 3, Unlock = 4, SetCurrentLength = 6;                         // IMFMediaBuffer
        private const int SetSampleTime = 36, SetSampleDuration = 38, AddBuffer = 42;         // IMFSample

        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnVoid(IntPtr self);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnU32(IntPtr self, ref Guid key, uint value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnU64(IntPtr self, ref Guid key, ulong value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnGuid(IntPtr self, ref Guid key, ref Guid value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnAddStream(IntPtr self, IntPtr type, out uint index);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnSetInput(IntPtr self, uint index, IntPtr type, IntPtr attributes);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnWriteSample(IntPtr self, uint index, IntPtr sample);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnLock(IntPtr self, out IntPtr data, out uint max, out uint current);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnU32Only(IntPtr self, uint value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnI64(IntPtr self, long value);
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate int FnPtr(IntPtr self, IntPtr other);

        private static T Slot<T>(IntPtr com, int slot) where T : Delegate {
            var vtable = Marshal.ReadIntPtr(com);
            return Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(vtable, slot * IntPtr.Size));
        }

        private static void Check(int hr, string what) {
            if (hr < 0) throw new Exception(what + " failed (0x" + hr.ToString("X8") + ")");
        }

        private static void Free(ref IntPtr com) {
            if (com == IntPtr.Zero) return;
            Slot<FnVoid>(com, Release)(com);
            com = IntPtr.Zero;
        }

        private static void Set(IntPtr attributes, Guid key, uint value) => Check(Slot<FnU32>(attributes, SetUINT32)(attributes, ref key, value), "SetUINT32");
        private static void Set(IntPtr attributes, Guid key, ulong value) => Check(Slot<FnU64>(attributes, SetUINT64)(attributes, ref key, value), "SetUINT64");
        private static void Set(IntPtr attributes, Guid key, Guid value) => Check(Slot<FnGuid>(attributes, SetGUID)(attributes, ref key, ref value), "SetGUID");

        private static ulong Pair(int high, int low) => ((ulong)(uint)high << 32) | (uint)low;

        /// <summary>Opens <paramref name="path"/> (.mp4) for a video of width x height (even numbers) at fps frames a second.</summary>
        public VideoWriter(string path, int width, int height, int fps = 30, int bitrate = 0) {
            if (!Available) throw new PlatformNotSupportedException("Videos are made with Windows' own encoder");
            Path = path;
            this.width = width & ~1;
            this.height = height & ~1;
            this.fps = fps;
            if (bitrate <= 0) bitrate = Mathf.Clamp(this.width * this.height * 3, 1_500_000, 16_000_000);   // ~6 Mbit/s at 1080p
            Check(MFStartup(0x00020070, 0), "MFStartup");
            started = true;
            IntPtr attributes = IntPtr.Zero, output = IntPtr.Zero, input = IntPtr.Zero;
            try {
                Check(MFCreateAttributes(out attributes, 1), "MFCreateAttributes");
                Set(attributes, MF_READWRITE_ENABLE_HARDWARE_TRANSFORMS, 1u);
                Check(MFCreateSinkWriterFromURL(path, IntPtr.Zero, attributes, out writer), "Creating the video file");

                Check(MFCreateMediaType(out output), "MFCreateMediaType");
                Set(output, MF_MT_MAJOR_TYPE, MFMediaType_Video);
                Set(output, MF_MT_SUBTYPE, MFVideoFormat_H264);
                Set(output, MF_MT_AVG_BITRATE, (uint)bitrate);
                Set(output, MF_MT_INTERLACE_MODE, 2u);   // progressive
                Set(output, MF_MT_FRAME_SIZE, Pair(this.width, this.height));
                Set(output, MF_MT_FRAME_RATE, Pair(fps, 1));
                Set(output, MF_MT_PIXEL_ASPECT_RATIO, Pair(1, 1));
                Check(Slot<FnAddStream>(writer, AddStream)(writer, output, out stream), "AddStream");

                Check(MFCreateMediaType(out input), "MFCreateMediaType");
                Set(input, MF_MT_MAJOR_TYPE, MFMediaType_Video);
                Set(input, MF_MT_SUBTYPE, MFVideoFormat_RGB32);
                Set(input, MF_MT_INTERLACE_MODE, 2u);
                Set(input, MF_MT_FRAME_SIZE, Pair(this.width, this.height));
                Set(input, MF_MT_FRAME_RATE, Pair(fps, 1));
                Set(input, MF_MT_PIXEL_ASPECT_RATIO, Pair(1, 1));
                Set(input, MF_MT_DEFAULT_STRIDE, (uint)(this.width * 4));   // top row first (rows are flipped on the way in)
                Check(Slot<FnSetInput>(writer, SetInputMediaType)(writer, stream, input, IntPtr.Zero), "SetInputMediaType");
                Check(Slot<FnVoid>(writer, BeginWriting)(writer), "BeginWriting");
            }
            catch {
                Dispose();
                throw;
            }
            finally {
                Free(ref attributes);
                Free(ref output);
                Free(ref input);
            }
            row = new byte[this.width * 4];
        }

        private byte[] pixels;

        /// <summary>One frame from an RGBA32 texture of the writer's size.</summary>
        public void Add(Texture2D frame) {
            pixels ??= new byte[width * height * 4];
            frame.GetRawTextureData<byte>().CopyTo(pixels);
            Add(pixels);
        }

        /// <summary>One frame: <paramref name="rgba"/> as Texture2D.GetRawTextureData of an RGBA32 texture of the
        /// writer's size (bottom row first).</summary>
        public void Add(byte[] rgba) {
            if (writer == IntPtr.Zero) throw new ObjectDisposedException(nameof(VideoWriter));
            var stride = width * 4;
            var length = (uint)(stride * height);
            IntPtr buffer = IntPtr.Zero, sample = IntPtr.Zero;
            try {
                Check(MFCreateMemoryBuffer(length, out buffer), "MFCreateMemoryBuffer");
                Check(Slot<FnLock>(buffer, Lock)(buffer, out var data, out _, out _), "Lock");
                try {
                    // RGBA bottom-up -> BGRX top-down.
                    for (var y = 0; y < height; y++) {
                        var from = (height - 1 - y) * stride;
                        for (var x = 0; x < stride; x += 4) {
                            row[x] = rgba[from + x + 2];
                            row[x + 1] = rgba[from + x + 1];
                            row[x + 2] = rgba[from + x];
                            row[x + 3] = 255;
                        }
                        Marshal.Copy(row, 0, data + y * stride, stride);
                    }
                }
                finally {
                    Slot<FnVoid>(buffer, Unlock)(buffer);
                }
                Check(Slot<FnU32Only>(buffer, SetCurrentLength)(buffer, length), "SetCurrentLength");
                Check(MFCreateSample(out sample), "MFCreateSample");
                Check(Slot<FnPtr>(sample, AddBuffer)(sample, buffer), "AddBuffer");
                var duration = 10_000_000L / fps;
                Check(Slot<FnI64>(sample, SetSampleTime)(sample, frame * duration), "SetSampleTime");
                Check(Slot<FnI64>(sample, SetSampleDuration)(sample, duration), "SetSampleDuration");
                Check(Slot<FnWriteSample>(writer, WriteSample)(writer, stream, sample), "WriteSample");
                frame++;
            }
            finally {
                Free(ref sample);
                Free(ref buffer);
            }
        }

        public long Frames => frame;

        /// <summary>Finishes the file (without it the MP4 can't be played).</summary>
        public void Finish() {
            if (writer == IntPtr.Zero) return;
            try {
                Check(Slot<FnVoid>(writer, FinalizeWriting)(writer), "Finalize");
            }
            finally {
                Dispose();
            }
        }

        public void Dispose() {
            Free(ref writer);
            if (started) {
                MFShutdown();
                started = false;
            }
        }
    }
}
