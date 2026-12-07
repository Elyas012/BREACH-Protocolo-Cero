using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed class OperatorPortrait : IDisposable
{
    // Orden de la lámina: perla, coral, oro, azul, rosa, lima, ámbar, cian, violeta.
    static readonly int[] SheetCells = { 7, 1, 2, 3, 4, 5, 6, 8, 0 };
    internal Sprite[] Sprites { get; } = new Sprite[SheetCells.Length];
    readonly Texture2D[] textures = new Texture2D[SheetCells.Length];

    internal OperatorPortrait()
    {
        TextAsset art = Resources.Load<TextAsset>("Breach/Operadores");
        var sheet = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (art == null || !sheet.LoadImage(art.bytes))
        {
            UnityEngine.Object.Destroy(sheet);
            return;
        }

        Color32[] pixels = sheet.GetPixels32();
        for (int i = 0; i < SheetCells.Length; i++)
        {
            int cell = SheetCells[i];
            int width = sheet.width / 3, height = sheet.height / 3;
            int startX = cell % 3 * width, startY = (2 - cell / 3) * height;
            var crop = new Color32[width * height];
            for (int y = 0; y < height; y++)
                Array.Copy(pixels, (startY + y) * sheet.width + startX, crop, y * width, width);

            RemoveBorderBackground(crop, width, height);
            textures[i] = BakeCrop(crop, width, height);
            Texture2D texture = textures[i];
            Sprites[i] = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(.5f, .5f), Mathf.Max(texture.width, texture.height) / 1.34f);
        }
        UnityEngine.Object.Destroy(sheet);
    }

    static void RemoveBorderBackground(Color32[] crop, int width, int height)
    {
        var frontier = new Queue<int>();
        void Visit(int x, int y)
        {
            if (x < 0 || y < 0 || x >= width || y >= height) return;
            int at = y * width + x;
            Color32 pixel = crop[at];
            if (pixel.a == 0 || pixel.r > 26 || pixel.g > 32 || pixel.b > 42) return;
            crop[at].a = 0;
            frontier.Enqueue(at);
        }

        for (int x = 0; x < width; x++) { Visit(x, 0); Visit(x, height - 1); }
        for (int y = 0; y < height; y++) { Visit(0, y); Visit(width - 1, y); }
        while (frontier.Count > 0)
        {
            int next = frontier.Dequeue();
            int x = next % width, y = next / width;
            Visit(x - 1, y);
            Visit(x + 1, y);
            Visit(x, y + 1);
            Visit(x, y - 1);
        }
    }

    static Texture2D BakeCrop(Color32[] crop, int width, int height)
    {
        int xMin = width - 1, xMax = 0, yMin = height - 1, yMax = 0;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            if (crop[y * width + x].a == 0) continue;
            xMin = Mathf.Min(x, xMin);
            xMax = Mathf.Max(x, xMax);
            yMin = Mathf.Min(y, yMin);
            yMax = Mathf.Max(y, yMax);
        }

        if (xMax < xMin || yMax < yMin) return new Texture2D(1, 1);
        int trimmedWidth = xMax - xMin + 1, trimmedHeight = yMax - yMin + 1;
        var trimmed = new Color32[trimmedWidth * trimmedHeight];
        for (int y = 0; y < trimmedHeight; y++)
            Array.Copy(crop, (y + yMin) * width + xMin, trimmed, y * trimmedWidth, trimmedWidth);
        var texture = new Texture2D(trimmedWidth, trimmedHeight, TextureFormat.RGBA32, true);
        texture.SetPixels32(trimmed);
        texture.Apply(true, true);
        return texture;
    }

    public void Dispose()
    {
        foreach (Sprite sprite in Sprites)
            if (sprite != null) UnityEngine.Object.Destroy(sprite);
        foreach (Texture2D texture in textures)
            if (texture != null) UnityEngine.Object.Destroy(texture);
    }
}
