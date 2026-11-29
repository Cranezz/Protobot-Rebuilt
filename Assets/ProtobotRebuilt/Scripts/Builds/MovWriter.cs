using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Protobot.Builds {
    /// <summary>V2 (build 101): a video file being written, frame by frame (VideoFile.Open picks the kind).</summary>
    public interface IVideoFile : IDisposable {
        int Width { get; }
        int Height { get; }
        string Path { get; }
        /// <summary>One frame: an RGBA32 texture of the video's size, as read from a render.</summary>
        void Add(Texture2D frame);
        /// <summary>Finishes the file (without it the video can't be played).</summary>
        void Finish();
    }

    public static class VideoFile {
        /// <summary>For tests: the .mov writer on Windows too.</summary>
        public static bool ForceMov;

        /// <summary>Where a video of <paramref name="name"/> goes in <paramref name="folder"/>: .mp4 on Windows (its
        /// own H.264 encoder), .mov elsewhere (Motion JPEG, which QuickTime plays).</summary>
        public static string PathFor(string folder, string name) =>
            System.IO.Path.Combine(folder, name + (VideoWriter.Available && !ForceMov ? ".mp4" : ".mov"));

        public static IVideoFile Open(string path, int width, int height, int fps) =>
            path.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase) ? new VideoWriter(path, width, height, fps) : new MovWriter(path, width, height, fps);
    }

    // V2 (build 101): a QuickTime .mov of JPEG frames (Photo-JPEG), written in plain C# so videos work where Windows'
    // encoder isn't there (Macs: QuickTime Player plays it; so do VLC, Windows and YouTube). Bigger than H.264 (a frame
    // is a whole JPEG: ~3 MB a second at 720p). The frames go straight to the file inside one 64-bit 'mdat' atom; the
    // 'moov' atom with the sample table (sizes and offsets of every frame) is added by Finish.
    public sealed class MovWriter : IVideoFile {
        public int Width { get; }
        public int Height { get; }
        public string Path { get; }
        private readonly int fps, quality;
        private FileStream file;
        private readonly long mdatStart;
        private readonly List<long> offsets = new();
        private readonly List<int> sizes = new();

        public MovWriter(string path, int width, int height, int fps = 30, int quality = 85) {
            Path = path;
            Width = width & ~1;
            Height = height & ~1;
            this.fps = fps;
            this.quality = quality;
            file = File.Create(path);
            Atom(file, "ftyp", w => {
                w.Write(Tag("qt  "));
                w.Write(Be(0x00000200));
                w.Write(Tag("qt  "));
            });
            mdatStart = file.Position;
            var header = new BinaryWriter(file);
            header.Write(Be(1));             // size 1: a 64-bit size follows
            header.Write(Tag("mdat"));
            header.Write(Be64(0));           // filled in by Finish
            header.Flush();
        }

        public void Add(Texture2D frame) {
            if (file == null) throw new ObjectDisposedException(nameof(MovWriter));
            var jpeg = frame.EncodeToJPG(quality);
            offsets.Add(file.Position);
            sizes.Add(jpeg.Length);
            file.Write(jpeg, 0, jpeg.Length);
        }

        public void Finish() {
            if (file == null) return;
            var end = file.Position;
            file.Position = mdatStart + 8;
            file.Write(Be64(end - mdatStart), 0, 8);
            file.Position = end;
            var frames = sizes.Count;
            var movieScale = 1000;
            var movieDuration = (int)((long)frames * movieScale / fps);
            Atom(file, "moov", moov => {
                Atom(moov, "mvhd", w => {
                    w.Write(Be(0));                  // version, flags
                    w.Write(Be(0));                  // created
                    w.Write(Be(0));                  // modified
                    w.Write(Be(movieScale));
                    w.Write(Be(movieDuration));
                    w.Write(Be(0x00010000));         // rate 1.0
                    w.Write(Be16(0x0100));           // volume 1.0
                    w.Write(new byte[10]);
                    Matrix(w);
                    w.Write(new byte[24]);           // preview, poster, selection, current time
                    w.Write(Be(2));                  // next track id
                });
                Atom(moov, "trak", trak => {
                    Atom(trak, "tkhd", w => {
                        w.Write(Be(0x0000000F));     // enabled, in movie, preview, poster
                        w.Write(Be(0));
                        w.Write(Be(0));
                        w.Write(Be(1));              // track id
                        w.Write(Be(0));
                        w.Write(Be(movieDuration));
                        w.Write(new byte[8]);
                        w.Write(Be16(0));            // layer
                        w.Write(Be16(0));            // alternate group
                        w.Write(Be16(0));            // volume
                        w.Write(Be16(0));
                        Matrix(w);
                        w.Write(Be(Width << 16));
                        w.Write(Be(Height << 16));
                    });
                    Atom(trak, "mdia", mdia => {
                        Atom(mdia, "mdhd", w => {
                            w.Write(Be(0));
                            w.Write(Be(0));
                            w.Write(Be(0));
                            w.Write(Be(fps));        // a frame is one tick
                            w.Write(Be(frames));
                            w.Write(Be16(0));        // language
                            w.Write(Be16(0));        // quality
                        });
                        Handler(mdia, "mhlr", "vide", "VideoHandler");
                        Atom(mdia, "minf", minf => {
                            Atom(minf, "vmhd", w => {
                                w.Write(Be(0x00000001));
                                w.Write(Be16(0x0040));   // dither copy
                                w.Write(new byte[6]);
                            });
                            Handler(minf, "dhlr", "alis", "DataHandler");
                            Atom(minf, "dinf", dinf => Atom(dinf, "dref", w => {
                                w.Write(Be(0));
                                w.Write(Be(1));
                                w.Write(Be(12));
                                w.Write(Tag("alis"));
                                w.Write(Be(0x00000001));   // the data is in this file
                            }));
                            Atom(minf, "stbl", stbl => {
                                Atom(stbl, "stsd", w => {
                                    w.Write(Be(0));
                                    w.Write(Be(1));
                                    w.Write(Be(86));       // the sample description's size
                                    w.Write(Tag("jpeg"));
                                    w.Write(new byte[6]);
                                    w.Write(Be16(1));      // data reference
                                    w.Write(Be16(0));      // version
                                    w.Write(Be16(0));      // revision
                                    w.Write(Tag("appl"));
                                    w.Write(Be(0));        // temporal quality
                                    w.Write(Be(0x00000200));   // spatial quality: normal
                                    w.Write(Be16(Width));
                                    w.Write(Be16(Height));
                                    w.Write(Be(0x00480000));   // 72 dpi
                                    w.Write(Be(0x00480000));
                                    w.Write(Be(0));        // data size
                                    w.Write(Be16(1));      // frames per sample
                                    var name = new byte[32];
                                    var text = Encoding.ASCII.GetBytes("Photo - JPEG");
                                    name[0] = (byte)text.Length;
                                    Array.Copy(text, 0, name, 1, text.Length);
                                    w.Write(name);
                                    w.Write(Be16(24));     // depth
                                    w.Write(Be16(0xFFFF)); // no color table
                                });
                                Atom(stbl, "stts", w => {
                                    w.Write(Be(0));
                                    w.Write(Be(1));
                                    w.Write(Be(frames));
                                    w.Write(Be(1));
                                });
                                Atom(stbl, "stss", w => {   // every frame is a key frame
                                    w.Write(Be(0));
                                    w.Write(Be(frames));
                                    for (var i = 1; i <= frames; i++) w.Write(Be(i));
                                });
                                Atom(stbl, "stsc", w => {
                                    w.Write(Be(0));
                                    w.Write(Be(1));
                                    w.Write(Be(1));        // from chunk 1
                                    w.Write(Be(1));        // one sample a chunk
                                    w.Write(Be(1));
                                });
                                Atom(stbl, "stsz", w => {
                                    w.Write(Be(0));
                                    w.Write(Be(0));        // sizes differ
                                    w.Write(Be(frames));
                                    foreach (var size in sizes) w.Write(Be(size));
                                });
                                Atom(stbl, "co64", w => {
                                    w.Write(Be(0));
                                    w.Write(Be(frames));
                                    foreach (var offset in offsets) w.Write(Be64(offset));
                                });
                            });
                        });
                    });
                });
            });
            Dispose();
        }

        public void Dispose() {
            file?.Dispose();
            file = null;
        }

        // ------------------------------------------------------------------ atoms (big-endian)

        private static void Handler(BinaryWriter parent, string type, string subtype, string name) =>
            Atom(parent, "hdlr", w => {
                w.Write(Be(0));
                w.Write(Tag(type));
                w.Write(Tag(subtype));
                w.Write(Tag("appl"));
                w.Write(Be(0));
                w.Write(Be(0));
                var text = Encoding.ASCII.GetBytes(name);
                w.Write((byte)text.Length);
                w.Write(text);
            });

        private static void Matrix(BinaryWriter w) {
            foreach (var v in new[] { 0x00010000, 0, 0, 0, 0x00010000, 0, 0, 0, 0x40000000 }) w.Write(Be(v));
        }

        /// <summary>An atom: its body written by <paramref name="body"/> (to a buffer), then size, type and body.</summary>
        private static void Atom(Stream parent, string type, Action<BinaryWriter> body) {
            using var buffer = new MemoryStream();
            using (var w = new BinaryWriter(buffer, Encoding.ASCII, true)) body(w);
            var bytes = buffer.ToArray();
            parent.Write(Be(bytes.Length + 8), 0, 4);
            parent.Write(Tag(type), 0, 4);
            parent.Write(bytes, 0, bytes.Length);
        }

        private static void Atom(BinaryWriter parent, string type, Action<BinaryWriter> body) {
            parent.Flush();
            Atom(parent.BaseStream, type, body);
        }

        private static byte[] Tag(string four) => Encoding.ASCII.GetBytes(four);

        private static byte[] Be(int v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };

        private static byte[] Be16(int v) => new[] { (byte)(v >> 8), (byte)v };

        private static byte[] Be64(long v) {
            var b = new byte[8];
            for (var i = 0; i < 8; i++) b[i] = (byte)(v >> (56 - 8 * i));
            return b;
        }
    }
}
