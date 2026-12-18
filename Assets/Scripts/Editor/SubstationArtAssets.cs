using System.IO;
using UnityEditor;
using UnityEngine;

namespace SELab.Editor
{
    /// <summary>
    /// Procedurally generates and imports tileable industrial PBR textures under Assets/Textures/.
    /// </summary>
    public static class SubstationArtAssets
    {
        private const string TexturesFolder = "Assets/Textures";
        private const int TexSize = 256;

        public static Texture2D GetOrCreateGravelTexture()
        {
            const string path = TexturesFolder + "/T_SwitchyardGravel.png";
            EnsureTexturesFolder();

            Texture2D tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[TexSize * TexSize];
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    // Multi-scale crushed aggregate look (tileable modulo TexSize)
                    float n1 = Hash2D(x / 4, y / 4, 17);
                    float n2 = Hash2D(x / 2, y / 2, 53);
                    float n3 = Hash2D(x, y, 97);
                    float v = (n1 * 0.50f) + (n2 * 0.30f) + (n3 * 0.20f);
                    float baseL = Mathf.Lerp(0.46f, 0.86f, v);
                    float warm = (n1 - 0.5f) * 0.05f;
                    pixels[(y * TexSize) + x] = new Color(baseL + warm, baseL + (warm * 0.4f), baseL - warm, 1f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return WriteAndImportTexture(path, tex, false);
        }

        public static Texture2D GetOrCreateGravelNormalMap()
        {
            const string path = TexturesFolder + "/T_SwitchyardGravel_N.png";
            EnsureTexturesFolder();

            float[] height = new float[TexSize * TexSize];
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float n1 = Hash2D(x / 4, y / 4, 17);
                    float n2 = Hash2D(x / 2, y / 2, 53);
                    float n3 = Hash2D(x, y, 97);
                    height[(y * TexSize) + x] = (n1 * 0.50f) + (n2 * 0.30f) + (n3 * 0.20f);
                }
            }

            return CreateNormalMapFromHeight(path, height, 3.2f);
        }

        public static Texture2D GetOrCreateConcreteTexture()
        {
            const string path = TexturesFolder + "/T_WeatheredConcrete.png";
            EnsureTexturesFolder();

            Texture2D tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[TexSize * TexSize];
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float coarse = Hash2D(x / 8, y / 8, 101);
                    float fine = Hash2D(x / 2, y / 2, 211);
                    float grain = Hash2D(x, y, 307);
                    float l = 0.78f + ((coarse - 0.5f) * 0.12f) + ((fine - 0.5f) * 0.08f) + ((grain - 0.5f) * 0.06f);

                    // Subtle expansion joint seams every 128 px
                    bool isSeam = (x % 128) <= 1 || (y % 128) <= 1;
                    if (isSeam)
                    {
                        l *= 0.76f;
                    }

                    pixels[(y * TexSize) + x] = new Color(l, l * 0.99f, l * 0.96f, 1f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return WriteAndImportTexture(path, tex, false);
        }

        public static Texture2D GetOrCreateConcreteNormalMap()
        {
            const string path = TexturesFolder + "/T_WeatheredConcrete_N.png";
            EnsureTexturesFolder();

            float[] height = new float[TexSize * TexSize];
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float coarse = Hash2D(x / 8, y / 8, 101);
                    float fine = Hash2D(x / 2, y / 2, 211);
                    float grain = Hash2D(x, y, 307);
                    float h = 0.78f + ((coarse - 0.5f) * 0.14f) + ((fine - 0.5f) * 0.10f) + ((grain - 0.5f) * 0.08f);
                    if ((x % 128) <= 1 || (y % 128) <= 1)
                    {
                        h *= 0.65f;
                    }
                    height[(y * TexSize) + x] = h;
                }
            }

            return CreateNormalMapFromHeight(path, height, 2.2f);
        }

        public static Texture2D GetOrCreateGalvanizedSteelTexture()
        {
            const string path = TexturesFolder + "/T_GalvanizedSteel.png";
            EnsureTexturesFolder();

            Texture2D tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[TexSize * TexSize];
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float spangle = Hash2D(x / 6, y / 6, 409);
                    float brush = Hash2D(x / 16, y, 503);
                    float l = 0.74f + ((spangle - 0.5f) * 0.16f) + ((brush - 0.5f) * 0.08f);
                    pixels[(y * TexSize) + x] = new Color(l * 0.96f, l * 0.98f, l, 1f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return WriteAndImportTexture(path, tex, false);
        }

        public static Texture2D GetOrCreateGalvanizedSteelNormalMap()
        {
            const string path = TexturesFolder + "/T_GalvanizedSteel_N.png";
            EnsureTexturesFolder();

            float[] height = new float[TexSize * TexSize];
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float spangle = Hash2D(x / 6, y / 6, 409);
                    float brush = Hash2D(x / 16, y, 503);
                    height[(y * TexSize) + x] = 0.5f + ((spangle - 0.5f) * 0.20f) + ((brush - 0.5f) * 0.12f);
                }
            }

            return CreateNormalMapFromHeight(path, height, 1.4f);
        }

        public static Texture2D GetOrCreateTransformerPaintTexture()
        {
            const string path = TexturesFolder + "/T_TransformerPaint.png";
            EnsureTexturesFolder();

            Texture2D tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[TexSize * TexSize];
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float ripple = Hash2D(x / 4, y / 4, 809);
                    float speck = Hash2D(x, y, 907);
                    float v = 0.86f + ((ripple - 0.5f) * 0.06f) + ((speck - 0.5f) * 0.04f);
                    bool panelSeam = (x % 128) == 0 || (y % 128) == 0;
                    if (panelSeam)
                    {
                        v *= 0.78f;
                    }

                    pixels[(y * TexSize) + x] = new Color(v * 0.94f, v, v * 0.96f, 1f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return WriteAndImportTexture(path, tex, false);
        }

        public static Texture2D GetOrCreateTransformerPaintNormalMap()
        {
            const string path = TexturesFolder + "/T_TransformerPaint_N.png";
            EnsureTexturesFolder();

            float[] height = new float[TexSize * TexSize];
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    float ripple = Hash2D(x / 4, y / 4, 809);
                    float h = 0.70f + ((ripple - 0.5f) * 0.08f);
                    if ((x % 128) <= 1 || (y % 128) <= 1)
                    {
                        h *= 0.62f;
                    }
                    height[(y * TexSize) + x] = h;
                }
            }

            return CreateNormalMapFromHeight(path, height, 1.8f);
        }

        public static Texture2D GetOrCreateSafetyStripeTexture()
        {
            const string path = TexturesFolder + "/T_SafetyStripe.png";
            EnsureTexturesFolder();

            Texture2D tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[TexSize * TexSize];
            Color yellow = new Color(0.95f, 0.78f, 0.08f, 1f);
            Color dark = new Color(0.11f, 0.11f, 0.12f, 1f);

            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    int band = ((x + y) / 32) % 2;
                    float grit = (Hash2D(x, y, 613) - 0.5f) * 0.05f;
                    Color c = band == 0 ? yellow : dark;
                    pixels[(y * TexSize) + x] = new Color(
                        Mathf.Clamp01(c.r + grit),
                        Mathf.Clamp01(c.g + grit),
                        Mathf.Clamp01(c.b + grit),
                        1f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return WriteAndImportTexture(path, tex, false);
        }

        public static Texture2D GetOrCreateControlFloorTexture()
        {
            const string path = TexturesFolder + "/T_ControlFloor.png";
            EnsureTexturesFolder();

            Texture2D tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[TexSize * TexSize];
            for (int y = 0; y < TexSize; y++)
            {
                for (int x = 0; x < TexSize; x++)
                {
                    int tileX = x / 64;
                    int tileY = y / 64;
                    float tileShift = ((tileX + tileY) % 2 == 0) ? 0.025f : -0.015f;
                    float micro = (Hash2D(x / 2, y / 2, 719) - 0.5f) * 0.04f;
                    bool isGrout = (x % 64) <= 1 || (y % 64) <= 1;

                    float l = 0.24f + tileShift + micro;
                    if (isGrout)
                    {
                        l = 0.12f;
                    }

                    pixels[(y * TexSize) + x] = new Color(l * 0.94f, l * 0.98f, l * 1.06f, 1f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return WriteAndImportTexture(path, tex, false);
        }

        private static Texture2D CreateNormalMapFromHeight(string assetPath, float[] height, float strength)
        {
            Texture2D tex = new Texture2D(TexSize, TexSize, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[TexSize * TexSize];

            for (int y = 0; y < TexSize; y++)
            {
                int yPrev = (y - 1 + TexSize) % TexSize;
                int yNext = (y + 1) % TexSize;

                for (int x = 0; x < TexSize; x++)
                {
                    int xPrev = (x - 1 + TexSize) % TexSize;
                    int xNext = (x + 1) % TexSize;

                    float hL = height[(y * TexSize) + xPrev];
                    float hR = height[(y * TexSize) + xNext];
                    float hD = height[(yPrev * TexSize) + x];
                    float hU = height[(yNext * TexSize) + x];

                    float dx = (hR - hL) * strength;
                    float dy = (hU - hD) * strength;
                    Vector3 n = new Vector3(-dx, -dy, 1.0f).normalized;

                    pixels[(y * TexSize) + x] = new Color(
                        (n.x * 0.5f) + 0.5f,
                        (n.y * 0.5f) + 0.5f,
                        (n.z * 0.5f) + 0.5f,
                        1f);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return WriteAndImportTexture(assetPath, tex, true);
        }

        private static Texture2D WriteAndImportTexture(string assetPath, Texture2D source, bool isNormalMap)
        {
            byte[] png = source.EncodeToPNG();
            Object.DestroyImmediate(source);

            string fullPath = Path.GetFullPath(assetPath);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            File.WriteAllBytes(fullPath, png);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = isNormalMap ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = true;
                importer.anisoLevel = 4;
                importer.sRGBTexture = !isNormalMap;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static void EnsureTexturesFolder()
        {
            if (!AssetDatabase.IsValidFolder(TexturesFolder))
            {
                AssetDatabase.CreateFolder("Assets", "Textures");
            }
        }

        private static float Hash2D(int x, int y, int seed)
        {
            // Wrap coordinates modulo 64/128/256 for seamless tiling
            unchecked
            {
                int h = (x * 374761393) + (y * 668265263) + (seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177;
                h = h ^ (h >> 16);
                return (h & 0xFFFF) / 65535.0f;
            }
        }
    }
}
