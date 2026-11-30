using UnityEngine;

namespace OxSearch.Prototype
{
    /// <summary>
    /// 시제품용 그림과 소리를 코드로 만든다(회색 상자 수준). 외부 에셋이 필요 없다.
    /// </summary>
    public static class ProceduralArt
    {
        /// <summary>지름 1 유닛짜리 원.</summary>
        public static Sprite Circle(int size, Color color)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float r = size * 0.5f;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - r;
                    float dy = y + 0.5f - r;
                    float edge = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy));
                    px[y * size + x] = new Color(color.r, color.g, color.b, color.a * edge);
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        /// <summary>
        /// 높이 1 유닛, 너비 widthRatio 유닛짜리 산과 물 풍경. 가로로 이어 붙여도 이음매가 맞는다.
        /// </summary>
        public static Sprite Landscape(int height, int widthRatio, int seed)
        {
            int width = height * widthRatio;
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Repeat;
            var rnd = new System.Random(seed);
            float p1 = (float)rnd.NextDouble() * 6.28f;
            float p2 = (float)rnd.NextDouble() * 6.28f;
            float p3 = (float)rnd.NextDouble() * 6.28f;

            var sky = new Color(0.62f, 0.70f, 0.74f);
            var far = new Color(0.40f, 0.47f, 0.50f);
            var near = new Color(0.25f, 0.33f, 0.30f);
            var water = new Color(0.30f, 0.42f, 0.50f);
            var px = new Color[width * height];

            for (int x = 0; x < width; x++)
            {
                // 2π * k * x / width 꼴이라 양 끝이 이어진다.
                float u = (float)x / width * Mathf.PI * 2f;
                float farH = 0.62f + 0.10f * Mathf.Sin(u * widthRatio + p1) + 0.05f * Mathf.Sin(u * widthRatio * 3 + p2);
                float nearH = 0.45f + 0.09f * Mathf.Sin(u * widthRatio * 2 + p3) + 0.04f * Mathf.Sin(u * widthRatio * 5 + p1);
                for (int y = 0; y < height; y++)
                {
                    float v = (float)y / height;
                    Color c;
                    if (v < 0.22f) c = water;
                    else if (v < nearH) c = near;
                    else if (v < farH) c = far;
                    else c = Color.Lerp(sky, Color.white, (v - farH) * 0.6f);
                    px[y * width + x] = c;
                }
            }
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), height);
        }

        /// <summary>매미 소리를 흉내 낸 합성음(임시). 본 제작 때 실제 녹음으로 바꾼다.</summary>
        public static AudioClip Cicada(float seconds)
        {
            const int sampleRate = 44100;
            int n = Mathf.Max(1, (int)(seconds * sampleRate));
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / sampleRate;
                float carrier = Mathf.Sin(2f * Mathf.PI * 4300f * t) * 0.6f + Mathf.Sin(2f * Mathf.PI * 6100f * t) * 0.4f;
                float pulse = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 32f * t);
                float swell = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * 0.4f * t);
                float fade = Mathf.Clamp01(t / 0.8f) * Mathf.Clamp01((seconds - t) / 1.2f);
                data[i] = carrier * pulse * swell * fade * 0.25f;
            }
            var clip = AudioClip.Create("cicada", n, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>아주 낮은 바람 소리(걸러 낸 잡음, 반복 재생용, 임시).</summary>
        public static AudioClip Wind(float seconds)
        {
            const int sampleRate = 22050;
            int n = Mathf.Max(1, (int)(seconds * sampleRate));
            var data = new float[n];
            var rnd = new System.Random(11);
            float low = 0f, slow = 0f;
            for (int i = 0; i < n; i++)
            {
                float white = (float)(rnd.NextDouble() * 2.0 - 1.0);
                low += 0.02f * (white - low);          // 낮은 소리만 남김
                slow += 0.0005f * (white - slow);       // 천천히 오르내리는 세기
                float t = (float)i / sampleRate;
                float edge = Mathf.Clamp01(t / 0.3f) * Mathf.Clamp01((seconds - t) / 0.3f); // 이음매 딸깍임 줄이기
                data[i] = low * (0.6f + 4f * Mathf.Abs(slow)) * edge * 0.5f;
            }
            var clip = AudioClip.Create("wind", n, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static Font LoadBuiltinFont()
        {
            Font f = null;
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
            if (f == null)
            {
                try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
            }
            return f;
        }
    }
}
