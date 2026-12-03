using UnityEngine;

namespace BTH.Game
{
    /// <summary>Décor ngoài lưới và hiệu ứng không khí của từng địa điểm chiến đấu.</summary>
    public sealed class StageEnvironmentView : MonoBehaviour
    {
        private const int MoteCount = 20;
        private readonly SpriteRenderer[] _motes = new SpriteRenderer[MoteCount];
        private Vector2 _center;
        private Vector2 _boardSize;
        private Color _moteColor;
        private float _driftSpeed;
        private Texture2D _moteTexture;
        private Sprite _moteSprite;

        public bool HasBackdrop { get; private set; }

        public Color BackdropColor { get; private set; }

        public void Initialize(string stageId, int width, int height)
        {
            _center = new Vector2((width - 1) * 0.5f, (height - 1) * 0.5f);
            _boardSize = new Vector2(width, height);
            var backdrop = ArtCatalog.GetEnvironmentSprite(stageId);
            HasBackdrop = backdrop != null;
            if (!HasBackdrop) return;

            var background = new GameObject("EnvironmentBackdrop");
            background.transform.SetParent(transform, false);
            background.transform.position = new Vector3(_center.x, _center.y, 0.5f);
            var renderer = background.AddComponent<SpriteRenderer>();
            renderer.sprite = backdrop;
            renderer.sortingOrder = -20;
            // Atlas dành 56% trung tâm cho bàn cờ, phần còn lại là cây, kiến trúc và vực.
            background.transform.localScale = new Vector3(width / 0.56f, height / 0.56f, 1f);

            SetAtmosphere(stageId);
            CreateMotes();
        }

        private void SetAtmosphere(string stageId)
        {
            _driftSpeed = 0.18f;
            switch (stageId)
            {
                case "stage-2":
                    BackdropColor = new Color(0.035f, 0.065f, 0.045f);
                    _moteColor = new Color(0.55f, 0.85f, 0.35f, 0.35f);
                    break;
                case "stage-3":
                    BackdropColor = new Color(0.035f, 0.025f, 0.075f);
                    _moteColor = new Color(0.60f, 0.48f, 1f, 0.55f);
                    break;
                case "stage-4":
                    BackdropColor = new Color(0.10f, 0.035f, 0.018f);
                    _moteColor = new Color(1f, 0.42f, 0.12f, 0.8f);
                    _driftSpeed = 0.42f;
                    break;
                case "stage-5":
                    BackdropColor = new Color(0.075f, 0.065f, 0.065f);
                    _moteColor = new Color(1f, 0.88f, 0.56f, 0.35f);
                    break;
                default:
                    BackdropColor = new Color(0.045f, 0.065f, 0.035f);
                    _moteColor = new Color(0.95f, 0.87f, 0.51f, 0.48f);
                    break;
            }
        }

        private void CreateMotes()
        {
            const int size = 16;
            _moteTexture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), new Vector2(7.5f, 7.5f)) / 8f;
                    float alpha = Mathf.Clamp01(1f - distance);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha * alpha);
                }
            }
            _moteTexture.SetPixels(pixels);
            _moteTexture.Apply();
            _moteSprite = Sprite.Create(_moteTexture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);

            for (int i = 0; i < MoteCount; i++)
            {
                var mote = new GameObject("AmbientMote_" + i);
                mote.transform.SetParent(transform, false);
                mote.transform.localScale = Vector3.one * (0.06f + (i % 3) * 0.025f);
                var renderer = mote.AddComponent<SpriteRenderer>();
                renderer.sprite = _moteSprite;
                renderer.sortingOrder = 2;
                _motes[i] = renderer;
            }
        }

        private void Update()
        {
            if (!HasBackdrop) return;
            float time = Time.time;
            for (int i = 0; i < MoteCount; i++)
            {
                float side = (i % 2 == 0) ? -1f : 1f;
                float x = _center.x + side * (_boardSize.x * 0.5f + 0.3f + (i % 4) * 0.35f);
                x += Mathf.Sin(time * 0.4f + i) * 0.15f;
                float y = _center.y - _boardSize.y * 0.5f - 1.5f;
                y += Mathf.Repeat(time * _driftSpeed + i * 0.63f, _boardSize.y + 3f);
                _motes[i].transform.position = new Vector3(x, y, 0f);
                var color = _moteColor;
                color.a *= 0.5f + 0.5f * Mathf.Sin(time * 1.4f + i);
                _motes[i].color = color;
            }
        }

        private void OnDestroy()
        {
            if (_moteSprite != null) Destroy(_moteSprite);
            if (_moteTexture != null) Destroy(_moteTexture);
        }
    }
}
