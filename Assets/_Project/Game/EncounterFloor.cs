using BTH.Content.Dialogues;
using UnityEngine;

namespace BTH.Game
{
    /// <summary>Sân đá theo phối cảnh ngang. Vẽ theo pixel khi đổi địa điểm, dùng lại suốt đoạn thoại.</summary>
    internal sealed class EncounterFloor
    {
        public const int Width = 960, Height = 154, Pivot = 104;
        private const int Rim = Pivot - 23;
        private readonly Color32[] _pixels = new Color32[Width * Height];
        private readonly System.Random _random;
        private readonly Color _stone, _light;
        private readonly DialogueAtmosphere _atmosphere;
        private static readonly Color Ink = new Color32(13, 14, 23, 255);

        public static void Paint(Texture2D target, DialogueAtmosphere atmosphere, string sheet)
        {
            var floor = new EncounterFloor(atmosphere, sheet);
            floor.Pave();
            floor.DressEdges();
            target.SetPixels32(floor._pixels);
            target.Apply(false);
        }

        private EncounterFloor(DialogueAtmosphere atmosphere, string sheet)
        {
            _random = new System.Random(731 + (int)atmosphere);
            _atmosphere = atmosphere;
            switch (atmosphere)
            {
                case DialogueAtmosphere.Ash: _stone = Rgb(0x553f40); _light = Rgb(0xff8e48); break;
                case DialogueAtmosphere.Poison: _stone = Rgb(0x334746); _light = Rgb(0xb5f971); break;
                case DialogueAtmosphere.Void: _stone = Rgb(0x373553); _light = Rgb(0xc591ff); break;
                case DialogueAtmosphere.Fire: _stone = Rgb(0x422b32); _light = Rgb(0xff6621); break;
                case DialogueAtmosphere.Holy: _stone = Rgb(0x847468); _light = Rgb(0xffdb87); break;
                case DialogueAtmosphere.Dawn: _stone = Rgb(0x454657); _light = Rgb(0xffb97b); break;
                default:
                    _stone = sheet == "Art/Cinematic/ashes" ? Rgb(0x50423d) : Rgb(0x303948);
                    _light = Rgb(0xf8bd64);
                    break;
            }
        }

        private static Color Rgb(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
        private int Rand(int a, int b) => _random.Next(a, b);

        private void Dot(int x, int y, Color color)
        {
            if ((uint)x < Width && (uint)y < Height)
                _pixels[(Height - y - 1) * Width + x] = color;
        }

        private void Stroke(int x, int y, int dx, int dy, Color color)
        {
            int count = Mathf.Max(1, Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)));
            for (int n = 0; n <= count; n++)
                Dot(x + dx * n / count, y + dy * n / count, color);
        }

        private void Pave()
        {
            // Các hàng đá rộng dần về phía người xem.
            int[] rows = { Rim, Rim + 4, Rim + 10, Rim + 18, Rim + 30, Rim + 47, Height };
            for (int r = 0; r < rows.Length - 1; r++)
            {
                int row = rows[r], h = rows[r + 1] - row;
                for (int start = -36; start < Width + 42;)
                {
                    int w = Rand(13, 29) + r * 8;
                    float shine = Mathf.Clamp01(1 - Mathf.Abs(start + w / 2 - Width / 2) / 420f);
                    float intensity = .025f + shine * Rand(4, 20) / 100f;
                    var baseColor = Color.Lerp(_stone, _light, intensity);
                    baseColor = Color.Lerp(baseColor, Ink, Rand(0, 24) / 100f + r * .08f);
                    Color bevel = Color.Lerp(baseColor, _light, .14f + shine * .19f);
                    int chip = Rand(0, 4);
                    for (int j = 0; j < h; j++)
                    {
                        float spread = j / 185f;
                        int x0 = start + Mathf.RoundToInt((start - Width / 2) * spread);
                        int x1 = start + w + Mathf.RoundToInt((start + w - Width / 2) * spread);
                        for (int x = x0; x < x1; x++)
                        {
                            bool border = j == h - 1 || x == x0 || x - x0 + j < chip;
                            Color c = border ? Ink : baseColor;
                            if (!border && (j == 0 || x == x0 + 1)) c = bevel;
                            if (j == h - 2 || x == x1 - 1) c = Color.Lerp(c, Ink, .43f);
                            if (r == 0 && j == 0) c = Color.Lerp(bevel, _light, .37f);
                            if (row + j > Pivot + 12)
                                c = Color.Lerp(c, Ink, Mathf.InverseLerp(Pivot + 12, Height - 1, row + j));
                            Dot(x, row + j, c);
                        }
                        if (j < h - 2 && row + j < Pivot + 20)
                            Stroke(x0 + Rand(2, w - 6), row + j, Rand(1, 6), 0, Color.Lerp(baseColor, j == 0 ? bevel : Ink, .23f));
                    }
                    if (r > 0 && r < 5 && Rand(0, 3) == 0)
                    {
                        int x = start + w / 2;
                        Color fissure = _atmosphere == DialogueAtmosphere.Fire && Rand(0, 2) == 1 ? _light : Ink;
                        Stroke(x, row, -4, h / 3, fissure);
                        Stroke(x - 4, row + h / 3, 2, 1, fissure);
                        Stroke(x - 2, row + h / 3 + 1, -5, h / 3, fissure);
                    }
                    start += w;
                }
            }
        }

        private void DressEdges()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                int edge = Width / 2 + side * 263;
                switch (_atmosphere)
                {
                    case DialogueAtmosphere.Void:
                        for (int i = 0; i < 4; i++) Crystal(edge + side * i * 10, Rim + 2, Rand(16, 55), side);
                        break;
                    case DialogueAtmosphere.Fire:
                    case DialogueAtmosphere.Ash:
                        Brazier(edge, _atmosphere == DialogueAtmosphere.Fire ? 44 : 25);
                        break;
                    case DialogueAtmosphere.Holy:
                    case DialogueAtmosphere.Shadow:
                        for (int i = 0; i < 7; i++) Candle(edge + side * i * 5, Rim + Rand(-2, 7), Rand(5, 22));
                        break;
                }
                for (int i = 0; i < 32; i++)
                {
                    int x = Width / 2 + side * Rand(215, Width / 2);
                    int y = Rim + Rand(0, 5);
                    int size = Rand(2, 7), w = Rand(3, 10);
                    Stroke(x - w, y, 2 * w + 2, 0, Ink);
                    for (int j = 1; j < size; j++)
                        Stroke(x - w + j, y - j, 2 * w - j, 0, Color.Lerp(Ink, _stone, j / (float)size));
                    Stroke(x - w + size, y - size, w / 2, 0, Color.Lerp(_stone, _light, .27f));
                    if (_atmosphere == DialogueAtmosphere.Poison || _atmosphere == DialogueAtmosphere.Dawn)
                        Grass(x, y, Rand(6, 22));
                }
            }
        }

        private void Grass(int x, int y, int height)
        {
            for (int i = 0; i < 6; i++)
            {
                int h = Rand(4, height + 1), bend = Rand(-10, 11);
                var tip = Color.Lerp(_stone, _light, Rand(1, 6) * .07f);
                for (int j = 0; j < h; j++)
                {
                    float t = j / (float)h;
                    int cx = x + Mathf.RoundToInt(bend * (.3f + t * t));
                    Stroke(cx - 1, y - j, j < h / 2 ? 2 : 1, 0, Color.Lerp(Ink, _stone, t));
                    Dot(cx, y - j, Color.Lerp(Ink, tip, t));
                }
            }
        }

        private void Crystal(int x, int y, int h, int side)
        {
            for (int j = 0; j < h; j++)
            {
                int cx = x + side * j / 4, w = Mathf.Min(6, (h - j) / 3);
                Stroke(cx - w, y - j, w * 2, 0, Ink);
                Stroke(cx, y - j, -side * w, 0, Color.Lerp(_stone, _light, .6f * j / h));
                Dot(cx - side * w, y - j, _light);
            }
        }

        private void Candle(int x, int y, int h)
        {
            for (int j = 0; j < h; j++)
                Stroke(x - 1, y - j, 2, 0, Color.Lerp(_stone, _light, .7f * j / h));
            Flame(x, y - h, 5);
        }

        private void Brazier(int x, int h)
        {
            for (int j = 0; j < h; j++)
            {
                int w = j < 4 ? 12 : j > h - 10 ? 7 + j - (h - 10) : 6;
                Stroke(x - w, Rim - j, w * 2, 0, Ink);
                Stroke(x - w + 2, Rim - j, w, 0, j % 10 == 0 ? _stone : Color.Lerp(Ink, _stone, .56f));
                Dot(x + w - 1, Rim - j, _stone);
            }
            for (int n = -2; n <= 2; n++) Flame(x + n * 5, Rim - h, Rand(10, 16) + 7 - 3 * Mathf.Abs(n));
            Stroke(x - 16, Rim - h, 32, 0, _light);
        }

        private void Flame(int x, int y, int height)
        {
            for (int j = 0; j < height; j++)
            {
                int w = (height - j) / 4;
                int cx = x + Mathf.RoundToInt(1.5f * Mathf.Sin(j * .43f));
                Stroke(cx - w, y - j, w * 2, 0, _light);
                if (j < height * .65f) Stroke(cx - w / 2, y - j, w, 0, Rgb(0xffeca1));
            }
        }
    }
}
