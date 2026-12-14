using UnityEngine;

namespace OniWake
{
    // A single pixel-art inlay behind the actors, aligned to the three stopping points.
    public sealed class DefenseLine : MonoBehaviour
    {
        private SpriteRenderer visual;
        private Texture2D texture;

        private void Awake()
        {
            visual = gameObject.AddComponent<SpriteRenderer>();
            visual.sortingOrder = -10;
        }

        public void Fit(Rect field, float y, float spacing)
        {
            transform.position = new Vector3(field.center.x, y, 0f);
            int width = Mathf.Max(1, Mathf.RoundToInt((field.width - 0.24f) * 48f));
            int offset = Mathf.RoundToInt(spacing * 48f);
            const int height = 13;
            var pixels = new Color32[width * height];
            var ink = new Color32(36, 27, 44, 255);
            var gold = new Color32(255, 178, 56, 255);
            var light = new Color32(255, 244, 183, 255);
            for (int x = 0; x < width; x++)
            {
                int dx = Mathf.Abs(x - width / 2);
                int marker = Mathf.Min(dx, Mathf.Abs(dx - offset));
                for (int row = 0; row < height; row++)
                {
                    int dy = Mathf.Abs(row - height / 2);
                    int diamond = marker + dy;
                    int index = row * width + x;
                    if (dy <= 2) pixels[index] = ink;
                    if (dy <= 1) pixels[index] = row == 7 ? light : gold;
                    if (diamond <= 6) pixels[index] = ink;
                    if (diamond <= 5) pixels[index] = gold;
                    if (diamond <= 3) pixels[index] = ink;
                    if (diamond <= 1) pixels[index] = light;
                }
            }

            Release();
            texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            visual.sprite = Sprite.Create(texture, new Rect(0, 0, width, height),
                Vector2.one * 0.5f, 48f, 0, SpriteMeshType.FullRect);
        }

        private void Release()
        {
            if (visual && visual.sprite) Destroy(visual.sprite);
            if (texture) Destroy(texture);
        }

        private void OnDestroy() => Release();
    }
}
