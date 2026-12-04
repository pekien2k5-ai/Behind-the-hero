using System;
using UnityEngine;

namespace BTH.Game
{
    /// <summary>Hoa văn đồng cổ cho menu, dựng một lần rồi dùng lại dưới dạng texture.</summary>
    internal static class MenuFrameArt
    {
        public static Color32[] ButtonPixels(int width, int height, bool primary, bool highlighted, bool pressed, bool compact)
        {
            var canvas = new Canvas(width, height);
            int cut = compact ? 5 : 10;
            int bottom = height - 3;
            var bronze = highlighted ? Ink(211, 182, 113, 244) : primary ? Ink(164, 134, 78, 235) : Ink(111, 103, 76, 216);
            var light = highlighted ? Ink(242, 218, 158, 220) : primary ? Ink(209, 181, 116, 174) : Ink(168, 151, 106, 120);
            var shadow = Ink(5, 10, 10, 215);

            for (int y = 2; y < height; y++)
            {
                for (int x = 1; x < width - 1; x++)
                {
                    if (InsideCut(x, y - 2, width, bottom + 1, cut)) canvas.Put(x, y, Ink(0, 0, 0, 95));
                }
            }
            for (int y = 1; y <= bottom; y++)
            {
                for (int x = 1; x < width - 1; x++)
                {
                    if (!InsideCut(x, y, width, bottom + 1, cut)) continue;
                    uint hash = unchecked((uint)x * 374761393u + (uint)y * 668265263u);
                    hash = unchecked((hash ^ (hash >> 13)) * 1274126177u);
                    int grain = (int)(hash & 3u) - 1;
                    int warmth = highlighted ? 7 : primary ? 3 : 0;
                    int bevel = pressed ? 0 : (height - y) * 5 / height;
                    canvas.Put(x, y, Ink(15 + warmth + grain + bevel, 23 + warmth + grain + bevel,
                        23 + grain + bevel, highlighted ? 240 : 220));
                }
            }

            canvas.CutOutline(1, 1, width - 2, bottom, cut, bronze);
            canvas.CutOutline(3, 3, width - 4, bottom - 2, cut - 1, shadow);
            canvas.Line(cut + 2, 4, width - cut - 3, 4, pressed ? shadow : light);
            canvas.Line(cut + 2, bottom - 3, width - cut - 3, bottom - 3, Ink(91, 78, 48, 128));
            canvas.Line(3, cut + 1, 3, bottom - cut, light);

            if (compact)
            {
                canvas.Line(8, height / 2 - 2, 8, height / 2 + 2, light);
                canvas.Line(width - 9, height / 2 - 2, width - 9, height / 2 + 2, light);
            }
            else
            {
                int cy = (bottom + 1) / 2;
                canvas.Diamond(21, cy, 5, 7, light);
                canvas.Line(11, cy, 13, cy, bronze);
                canvas.Line(29, cy, 31, cy, bronze);
                if (primary || highlighted) canvas.Diamond(21, cy, 2, 3, bronze);
                canvas.Line(35, 11, 35, bottom - 10, Ink(103, 93, 64, 110));
                canvas.Diamond(width - 19, cy, 3, 4, bronze);
                canvas.Line(width - 28, cy, width - 25, cy, light);
                canvas.Line(width - 13, cy, width - 10, cy, light);
                // Các nấc nhỏ ở đầu viền tạo cảm giác một tấm kim loại được ghép thủ công.
                canvas.Line(cut + 4, 1, cut + 10, 1, light);
                canvas.Line(width - cut - 11, 1, width - cut - 5, 1, light);
            }
            return canvas.Pixels;
        }

        public static Color32[] TitlePixels(int width, int height)
        {
            var canvas = new Canvas(width, height);
            var bronze = Ink(157, 135, 85, 176);
            var light = Ink(218, 194, 130, 204);
            var faint = Ink(116, 115, 85, 105);
            int cx = width / 2;
            int top = 20;
            int bottom = height - 20;

            canvas.Line(30, top, cx - 26, top, bronze);
            canvas.Line(cx + 26, top, width - 31, top, bronze);
            canvas.Line(35, top + 4, cx - 39, top + 4, faint);
            canvas.Line(cx + 39, top + 4, width - 36, top + 4, faint);
            canvas.Line(30, bottom, cx - 12, bottom, bronze);
            canvas.Line(cx + 12, bottom, width - 31, bottom, bronze);
            canvas.Line(41, bottom + 4, cx - 27, bottom + 4, faint);
            canvas.Line(cx + 27, bottom + 4, width - 42, bottom + 4, faint);
            canvas.Diamond(cx, bottom, 5, 4, light);
            canvas.Line(cx, bottom + 7, cx, bottom + 11, bronze);

            foreach (int side in new[] { 0, 1 })
            {
                int x = side == 0 ? 6 : width - 7;
                int direction = side == 0 ? 1 : -1;
                canvas.Line(x + direction * 24, top, x, top + 24, bronze);
                canvas.Line(x, top + 24, x, bottom - 24, bronze);
                canvas.Line(x, bottom - 24, x + direction * 24, bottom, bronze);
                canvas.Line(x + direction * 5, top + 31, x + direction * 5, top + 59, faint);
                canvas.Line(x + direction * 5, bottom - 31, x + direction * 5, bottom - 59, faint);
                canvas.Diamond(x, height / 2, 3, 8, light);
                foreach (int edge in new[] { top, bottom })
                {
                    int dy = edge == top ? 1 : -1;
                    int anchor = x + direction * 24;
                    canvas.Diamond(anchor, edge, 4, 4, light);
                    canvas.Line(anchor + direction * 9, edge - dy * 5, anchor + direction * 26, edge - dy * 5, faint);
                    canvas.Line(x - direction * 3, edge + dy * 33, x - direction * 3, edge + dy * 45, faint);
                }
            }

            // Đồng hồ cát nhỏ gợi lại chủ đề vòng lặp thời gian.
            canvas.Circle(cx, top, 18, faint);
            canvas.Line(cx - 7, top - 10, cx + 7, top - 10, light);
            canvas.Line(cx - 7, top + 10, cx + 7, top + 10, light);
            canvas.Line(cx - 6, top - 7, cx + 6, top + 7, bronze);
            canvas.Line(cx + 6, top - 7, cx - 6, top + 7, bronze);
            canvas.Diamond(cx, top, 2, 3, light);
            canvas.Line(cx - 24, top, cx - 21, top, light);
            canvas.Line(cx + 21, top, cx + 24, top, light);
            return canvas.Pixels;
        }

        public static Color32[] PanelPixels(int width, int height, bool card)
            => BuildPanelPixels(width, height, card, true);

        public static Color32[] HudPanelPixels(int width, int height)
            => BuildPanelPixels(width, height, false, false);

        private static Color32[] BuildPanelPixels(int width, int height, bool card, bool ornaments)
        {
            var canvas = new Canvas(width, height);
            int cut = card ? 8 : 18;
            var edge = card ? Ink(98, 99, 77, 155) : Ink(158, 135, 83, 230);
            var light = card ? Ink(145, 137, 100, 100) : Ink(211, 185, 122, 165);
            for (int y = 1; y < height - 1; y++)
            {
                for (int x = 1; x < width - 1; x++)
                {
                    if (!InsideCut(x, y, width, height, cut + 1)) continue;
                    int shade = (height - y) * 5 / height;
                    canvas.Put(x, y, card ? Ink(24 + shade, 32 + shade, 31 + shade, 247)
                        : Ink(15 + shade, 23 + shade, 24 + shade, 252));
                }
            }
            canvas.CutOutline(2, 2, width - 3, height - 3, cut, edge);
            canvas.CutOutline(5, 5, width - 6, height - 6, cut - 2, Ink(73, 77, 59, 115));
            canvas.Line(cut + 4, 3, width - cut - 5, 3, light);
            if (!card && ornaments)
            {
                foreach (int x in new[] { 21, width - 22 })
                    foreach (int y in new[] { 21, height - 22 })
                        canvas.Diamond(x, y, 4, 4, light);
            }
            return canvas.Pixels;
        }

        public static Color32[] CrestPixels(int size)
        {
            var canvas = new Canvas(size, size);
            int cx = size / 2, cy = size / 2;
            var bronze = Ink(165, 143, 91, 210);
            var light = Ink(223, 201, 143, 235);
            canvas.Circle(cx, cy, 16, Ink(114, 116, 86, 150));
            canvas.Line(cx - 7, cy - 10, cx + 7, cy - 10, light);
            canvas.Line(cx - 7, cy + 10, cx + 7, cy + 10, light);
            canvas.Line(cx - 6, cy - 7, cx + 6, cy + 7, bronze);
            canvas.Line(cx + 6, cy - 7, cx - 6, cy + 7, bronze);
            canvas.Diamond(cx, cy, 2, 3, light);
            return canvas.Pixels;
        }

        public static Color32[] CheckPixels(bool value)
        {
            var canvas = new Canvas(28, 28);
            var color = value ? Ink(222, 195, 127, 255) : Ink(117, 123, 98, 210);
            canvas.CutOutline(3, 3, 24, 24, 4, color);
            if (value)
            {
                canvas.Line(8, 13, 12, 18, color);
                canvas.Line(12, 18, 20, 9, color);
            }
            return canvas.Pixels;
        }

        private static bool InsideCut(int x, int y, int width, int height, int cut)
        {
            int edge = Math.Min(Math.Min(x, width - 1 - x), Math.Min(y, height - 1 - y));
            return edge >= 1 && x + y >= cut + 1 && (width - 1 - x) + y >= cut + 1 &&
                x + (height - 1 - y) >= cut + 1 && (width - 1 - x) + (height - 1 - y) >= cut + 1;
        }

        private static Color32 Ink(int r, int g, int b, int a) => new Color32((byte)r, (byte)g, (byte)b, (byte)a);

        private sealed class Canvas
        {
            private readonly int _width;
            private readonly int _height;
            public readonly Color32[] Pixels;

            public Canvas(int width, int height)
            {
                _width = width;
                _height = height;
                Pixels = new Color32[width * height];
            }

            public void Put(int x, int y, Color32 color)
            {
                if (x >= 0 && x < _width && y >= 0 && y < _height)
                    Pixels[(_height - 1 - y) * _width + x] = color;
            }

            public void Line(int x0, int y0, int x1, int y1, Color32 color)
            {
                int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
                int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
                int error = dx + dy;
                while (true)
                {
                    Put(x0, y0, color);
                    if (x0 == x1 && y0 == y1) break;
                    int twiceError = 2 * error;
                    if (twiceError >= dy) { error += dy; x0 += sx; }
                    if (twiceError <= dx) { error += dx; y0 += sy; }
                }
            }

            public void Diamond(int cx, int cy, int rx, int ry, Color32 color)
            {
                Line(cx, cy - ry, cx + rx, cy, color);
                Line(cx + rx, cy, cx, cy + ry, color);
                Line(cx, cy + ry, cx - rx, cy, color);
                Line(cx - rx, cy, cx, cy - ry, color);
            }

            public void CutOutline(int left, int top, int right, int bottom, int cut, Color32 color)
            {
                Line(left + cut, top, right - cut, top, color);
                Line(right - cut, top, right, top + cut, color);
                Line(right, top + cut, right, bottom - cut, color);
                Line(right, bottom - cut, right - cut, bottom, color);
                Line(right - cut, bottom, left + cut, bottom, color);
                Line(left + cut, bottom, left, bottom - cut, color);
                Line(left, bottom - cut, left, top + cut, color);
                Line(left, top + cut, left + cut, top, color);
            }

            public void Circle(int cx, int cy, int radius, Color32 color)
            {
                int x = radius, y = 0, error = 1 - radius;
                while (x >= y)
                {
                    Put(cx + x, cy + y, color); Put(cx + y, cy + x, color);
                    Put(cx - y, cy + x, color); Put(cx - x, cy + y, color);
                    Put(cx - x, cy - y, color); Put(cx - y, cy - x, color);
                    Put(cx + y, cy - x, color); Put(cx + x, cy - y, color);
                    y++;
                    if (error < 0) error += 2 * y + 1;
                    else { x--; error += 2 * (y - x) + 1; }
                }
            }
        }
    }
}
