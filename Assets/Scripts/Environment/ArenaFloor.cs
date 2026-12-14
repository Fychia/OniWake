using UnityEngine;

namespace OniWake
{
    // One background sprite. All measurements below are in blockout pixels.
    public sealed class ArenaFloor : MonoBehaviour
    {
        [SerializeField] private Camera arenaCamera = null;
        private const int Height = 480;
        private int width;
        private Rect frame;
        private SpriteRenderer floor;
        private Texture2D texture;
        private Color32[] pixels;

        private static readonly Color32 Edge = new Color32(19, 31, 48, 255);
        private static readonly Color32 Inlay = new Color32(75, 111, 121, 255);
        private static readonly Color32 Brass = new Color32(163, 134, 91, 255);
        private static readonly Color32 Seal = new Color32(59, 95, 108, 255);

        private void Awake()
        {
            floor = gameObject.AddComponent<SpriteRenderer>();
            floor.sortingOrder = -100;
            FitCamera(SafeFrame());
        }

        private void LateUpdate()
        {
            Rect next = SafeFrame();
            if (next != frame) FitCamera(next);
        }

        // Keep the orthographic projection and all combat coordinates unchanged.
        private Rect SafeFrame()
        {
            Rect safe = Screen.safeArea;
            if (safe.width <= 0 || safe.height <= 0) safe = arenaCamera.pixelRect;
            Vector2 min = arenaCamera.ScreenToWorldPoint(safe.min);
            Vector2 max = arenaCamera.ScreenToWorldPoint(safe.max);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void FitCamera(Rect bounds)
        {
            frame = bounds;
            Release();
            width = Mathf.Max(96, Mathf.RoundToInt(Height * bounds.width / bounds.height));
            pixels = new Color32[width * Height];
            DrawStones();
            DrawSeal();
            DrawBorder();

            texture = new Texture2D(width, Height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            pixels = null;
            float units = bounds.height;
            floor.sprite = Sprite.Create(texture, new Rect(0, 0, width, Height),
                Vector2.one * 0.5f, Height / units, 0, SpriteMeshType.FullRect);
            transform.position = new Vector3(bounds.center.x, bounds.center.y, transform.position.z);
            transform.localScale = new Vector3(Height * bounds.width / (width * units), 1, 1);
        }

        private void DrawStones()
        {
            var random = new System.Random(17);
            for (int y = 0; y < Height; y += 40)
            {
                int shift = y % 80 == 0 ? 0 : 36;
                for (int x = -shift; x < width; x += 72)
                {
                    int tone = random.Next(0, 7);
                    RectFill(x, y, 72, 40, new Color32(30, 48, 66, 255));
                    RectFill(x + 1, y + 1, 71, 39, new Color32((byte)(35 + tone),
                        (byte)(55 + tone), (byte)(73 + tone), 255));
                    RectFill(x + 2, y + 39, 69, 1, new Color32(46, 70, 86, 255));
                    for (int i = 0; i < 6; i++)
                        RectFill(x + random.Next(3, 64), y + random.Next(3, 37),
                            random.Next(1, 6), 1, new Color32(33, 53, 71, 255));
                }
            }
        }

        private void DrawSeal()
        {
            int cx = width / 2, cy = Height / 2;
            float scale = Mathf.Min(1f, (width - 44) / 208f);
            int radius = Mathf.CeilToInt(104 * scale);
            for (int y = -radius; y <= radius; y++)
            for (int x = -radius; x <= radius; x++)
            {
                float u = Mathf.Abs(x) / scale;
                float v = y / scale;
                float r = Mathf.Sqrt(u * u + v * v);
                if (r > 103) continue;

                // Concentric stone rings, a curved lintel and two tapered posts.
                Color32 ink = new Color32(33, 53, 71, 255);
                if (r > 100 || (r > 88 && r < 90)) ink = Seal;
                if (r > 93 && r < 97 && (u < 10 || Mathf.Abs(v) < 10)) ink = Brass;
                float roof = 40 + u * u * 0.003f;
                if ((u < 65 && v > roof && v < roof + 8) ||
                    (u < 56 && v > roof - 5 && v <= roof) ||
                    (v > -45 && v < 40 && Mathf.Abs(u - (35 - v * 0.07f)) < 5) ||
                    (u < 54 && v > 15 && v < 22) ||
                    (u < 5 && v >= 22 && v < 38) ||
                    (u > 30 && u < 46 && v > -49 && v < -41))
                    ink = Seal;
                if ((u < 54 && v > -56 && v < -53) ||
                    (u < 38 && v > -63 && v < -61)) ink = Seal;
                pixels[(cy + y) * width + cx + x] = ink;
            }
        }

        private void DrawBorder()
        {
            for (int i = 0; i < 2; i++)
            {
                int x = i == 0 ? 0 : width - 10;
                int y = i == 0 ? 0 : Height - 10;
                RectFill(0, y, width, 10, Edge);
                RectFill(x, 0, 10, Height, Edge);
            }
            for (int i = 0; i < 4; i++)
            {
                int sx = i % 2 == 0 ? 1 : -1;
                int sy = i < 2 ? 1 : -1;
                for (int a = 0; a <= 44; a++)
                for (int b = 0; b <= 44; b++)
                {
                    int x = sx > 0 ? a : width - 1 - a;
                    int y = sy > 0 ? b : Height - 1 - b;
                    int diamond = Mathf.Abs(a - 19) + Mathf.Abs(b - 19);
                    if (diamond <= 9 || (a < 16 && b < 16))
                        pixels[y * width + x] = Edge;
                    if (diamond == 7 || diamond <= 3 ||
                        (a == 6 && b >= 6) || (b == 6 && a >= 6))
                        pixels[y * width + x] = Brass;
                }
            }
            RectFill(30, 10, width - 60, 2, Inlay);
            RectFill(30, Height - 12, width - 60, 2, Inlay);
            RectFill(10, 30, 2, Height - 60, Inlay);
            RectFill(width - 12, 30, 2, Height - 60, Inlay);
        }

        private void RectFill(int x, int y, int w, int h, Color32 color)
        {
            int end = Mathf.Min(width, x + w);
            for (int row = y; row < y + h; row++)
            for (int col = Mathf.Max(0, x); col < end; col++)
                pixels[row * width + col] = color;
        }

        private void Release()
        {
            if (floor && floor.sprite) Destroy(floor.sprite);
            if (texture) Destroy(texture);
        }

        private void OnDestroy() => Release();
    }
}
