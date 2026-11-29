using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace Protobot.Builds {
    // V2 (build 100): a small PDF writer for the build instructions: pages (US Letter landscape) of JPEG pictures and
    // lines of text in Helvetica (one of the 14 fonts every PDF reader has, so nothing is embedded). Text is plain ASCII
    // (other characters become close ones or '?').
    public class PdfWriter {
        public const float Width = 792f, Height = 612f;   // points (11 x 8.5 in)

        private class Image {
            public byte[] jpeg;
            public int width, height;
        }

        private class PageData {
            public readonly StringBuilder content = new();
            public readonly List<Image> images = new();
        }

        private readonly List<PageData> pages = new();
        private PageData current;
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public void NewPage() {
            current = new PageData();
            pages.Add(current);
        }

        /// <summary>A JPEG drawn at (x, y) (bottom left, points) w x h.</summary>
        public void Picture(byte[] jpeg, int pixelsWide, int pixelsHigh, float x, float y, float w, float h) {
            if (current == null) NewPage();
            current.images.Add(new Image { jpeg = jpeg, width = pixelsWide, height = pixelsHigh });
            current.content.Append("q ").Append(N(w)).Append(" 0 0 ").Append(N(h)).Append(' ').Append(N(x)).Append(' ').Append(N(y))
                .Append(" cm /Im").Append(current.images.Count).Append(" Do Q\n");
        }

        /// <summary>A line of text with its baseline at (x, y); `gray` 0 black .. 1 white.</summary>
        public void Text(string text, float x, float y, float size, bool bold = false, float gray = 0f) {
            if (current == null) NewPage();
            current.content.Append(N(gray)).Append(" g BT /").Append(bold ? "F2" : "F1").Append(' ').Append(N(size)).Append(" Tf ")
                .Append(N(x)).Append(' ').Append(N(y)).Append(" Td (").Append(Escape(text)).Append(") Tj ET\n");
        }

        /// <summary>V2 (build 103): text turned a quarter turn (reading upward), its baseline starting at (x, y).</summary>
        public void TextUp(string text, float x, float y, float size, bool bold = false, float gray = 0f) {
            if (current == null) NewPage();
            current.content.Append(N(gray)).Append(" g BT /").Append(bold ? "F2" : "F1").Append(' ').Append(N(size)).Append(" Tf 0 1 -1 0 ")
                .Append(N(x)).Append(' ').Append(N(y)).Append(" Tm (").Append(Escape(text)).Append(") Tj ET\n");
        }

        /// <summary>V2 (build 103): about how wide Helvetica text is (digits and capitals are ~0.6 of the size, the rest less).</summary>
        public static float TextWidth(string text, float size) {
            var w = 0f;
            foreach (var c in text ?? "") w += char.IsDigit(c) ? 0.556f : char.IsUpper(c) ? 0.68f : c == ' ' ? 0.278f : c is '/' or '"' or '.' or '\'' ? 0.3f : 0.5f;
            return w * size;
        }

        /// <summary>V2 (build 103): a straight line (gray 0 black .. 1 white), dashed when <paramref name="dash"/> > 0.</summary>
        public void Line(float x1, float y1, float x2, float y2, float width, float gray = 0f, float dash = 0f) {
            if (current == null) NewPage();
            current.content.Append(N(gray)).Append(" G ").Append(N(width)).Append(" w ")
                .Append(dash > 0f ? "[" + N(dash) + " " + N(dash * 0.7f) + "] 0 d " : "[] 0 d ")
                .Append(N(x1)).Append(' ').Append(N(y1)).Append(" m ").Append(N(x2)).Append(' ').Append(N(y2)).Append(" l S\n");
        }

        /// <summary>V2 (build 103): a filled triangle (an arrowhead).</summary>
        public void Triangle(Vector2 a, Vector2 b, Vector2 c, float gray = 0f) {
            if (current == null) NewPage();
            current.content.Append(N(gray)).Append(" g ").Append(N(a.x)).Append(' ').Append(N(a.y)).Append(" m ").Append(N(b.x)).Append(' ').Append(N(b.y))
                .Append(" l ").Append(N(c.x)).Append(' ').Append(N(c.y)).Append(" l h f\n");
        }

        /// <summary>A filled rectangle (gray 0 black .. 1 white).</summary>
        public void Box(float x, float y, float w, float h, float gray) {
            if (current == null) NewPage();
            current.content.Append(N(gray)).Append(" g ").Append(N(x)).Append(' ').Append(N(y)).Append(' ').Append(N(w)).Append(' ').Append(N(h)).Append(" re f\n");
        }

        private static string N(float v) => v.ToString("0.###", Inv);

        private static string Escape(string s) {
            var sb = new StringBuilder();
            foreach (var c in s ?? "") {
                var ch = c switch { '×' => 'x', '–' or '—' => '-', '’' or '‘' => '\'', '“' or '”' => '"', '·' => '-', '°' => 'o', _ => c };
                if (ch == '(' || ch == ')' || ch == '\\') sb.Append('\\').Append(ch);
                else if (ch >= 32 && ch < 127) sb.Append(ch);
                else sb.Append('?');
            }
            return sb.ToString();
        }

        public void Save(string path) {
            using var stream = File.Create(path);
            var offsets = new List<long>();
            void Write(string s) {
                var bytes = Encoding.ASCII.GetBytes(s);
                stream.Write(bytes, 0, bytes.Length);
            }
            void Begin(int number) {
                while (offsets.Count < number) offsets.Add(0);
                offsets[number - 1] = stream.Position;
                Write(number + " 0 obj\n");
            }
            Write("%PDF-1.4\n");
            // 1 catalog, 2 pages, 3 Helvetica, 4 Helvetica-Bold, then per page: page, content, images.
            var next = 5;
            var pageObjects = new List<(int page, int content, List<int> images)>();
            foreach (var page in pages) {
                var p = next++;
                var c = next++;
                var imgs = new List<int>();
                foreach (var _ in page.images) imgs.Add(next++);
                pageObjects.Add((p, c, imgs));
            }
            Begin(1);
            Write("<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
            Begin(2);
            Write("<< /Type /Pages /Count " + pages.Count + " /Kids [" + string.Join(" ", pageObjects.ConvertAll(o => o.page + " 0 R")) + "] >>\nendobj\n");
            Begin(3);
            Write("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>\nendobj\n");
            Begin(4);
            Write("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>\nendobj\n");
            for (var i = 0; i < pages.Count; i++) {
                var (p, c, imgs) = pageObjects[i];
                var page = pages[i];
                var xobjects = new StringBuilder();
                for (var k = 0; k < imgs.Count; k++) xobjects.Append("/Im").Append(k + 1).Append(' ').Append(imgs[k]).Append(" 0 R ");
                Begin(p);
                Write("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " + N(Width) + " " + N(Height) + "] /Contents " + c + " 0 R /Resources << /Font << /F1 3 0 R /F2 4 0 R >> /XObject << " + xobjects + ">> >> >>\nendobj\n");
                var content = Encoding.ASCII.GetBytes(page.content.ToString());
                Begin(c);
                Write("<< /Length " + content.Length + " >>\nstream\n");
                stream.Write(content, 0, content.Length);
                Write("\nendstream\nendobj\n");
                for (var k = 0; k < imgs.Count; k++) {
                    var image = page.images[k];
                    Begin(imgs[k]);
                    Write("<< /Type /XObject /Subtype /Image /Width " + image.width + " /Height " + image.height + " /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length " + image.jpeg.Length + " >>\nstream\n");
                    stream.Write(image.jpeg, 0, image.jpeg.Length);
                    Write("\nendstream\nendobj\n");
                }
            }
            var xref = stream.Position;
            Write("xref\n0 " + (offsets.Count + 1) + "\n0000000000 65535 f \n");
            foreach (var offset in offsets) Write(offset.ToString("0000000000", Inv) + " 00000 n \n");
            Write("trailer\n<< /Size " + (offsets.Count + 1) + " /Root 1 0 R >>\nstartxref\n" + xref + "\n%%EOF\n");
        }
    }
}
