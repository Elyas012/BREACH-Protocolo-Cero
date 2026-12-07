using UnityEngine;

internal static class LaunchFrame
{
    internal static Texture2D Create()
    {
        const int width = 460, height = 122;
        var pixels = new Color32[width * height];
        var core = new Color(.15f, .52f, .67f, .9f);
        var edge = new Color(.02f, .11f, .22f, .93f);
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float dx = Mathf.Min(x, width - 1 - x), dy = Mathf.Min(y, height - 1 - y);
            float inset = Mathf.Min(Mathf.Min(dx, dy), (dx + dy - 33) * .7071f);
            if (inset < 0) continue;

            float fade = Mathf.Abs(x - width * .5f) / (width * .5f);
            Color color;
            if (inset < 8)
                color = new Color(.21f, .93f, 1f, Mathf.Lerp(.05f, .49f, inset / 8f));
            else if (inset < 11)
                color = new Color(.68f, 1f, 1f, 1f);
            else if (inset < 16)
                color = edge;
            else if (inset < 17.5f)
                color = new Color(.27f, .78f, 1f, .89f);
            else
            {
                float falloff = Mathf.Clamp01(fade * .53f + Mathf.Abs(y - height * .5f) / height * .52f);
                color = Color.Lerp(core, edge, falloff);
                if (x % 23 == 0 || y % 14 == 0)
                    color = Color.Lerp(color, new Color(.31f, .72f, .86f, 1), .12f);
            }

            pixels[y * width + x] = color;
        }

        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }
}
