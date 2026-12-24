using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Cyber
{
    /// <summary>Accumulate the fixed signs and lamps once in a small world-space light map.
    /// The surface shader samples this field for both local spill and broken reflections.</summary>
    internal sealed class StreetLighting
    {
        const int Density = 5, Width = 40 * Density, Height = 50 * Density;
        readonly Color[] colors = new Color[Width * Height];
        readonly Texture2D lighting = new(Width, Height, TextureFormat.RGBA32, false, true)
        {
            name = "Arrears Row / street lighting", wrapMode = TextureWrapMode.Clamp
        };

        VolumeProfile profile;

        internal void Begin(Transform root)
        {
            System.Array.Clear(colors, 0, colors.Length);
            var volume = root.gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 20;
            if (profile)
            {
                volume.sharedProfile = profile;
                return;
            }
            volume.sharedProfile = profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(.7f);
            bloom.intensity.Override(Application.isMobilePlatform ? 1.14f : 1.85f);
            bloom.scatter.Override(.82f);
            bloom.highQualityFiltering.Override(false);
            bloom.maxIterations.Override(Application.isMobilePlatform ? 4 : 5);
            var vignette = profile.Add<Vignette>();
            vignette.intensity.Override(.32f);
            vignette.smoothness.Override(.36f);
            var grade = profile.Add<ColorAdjustments>();
            grade.contrast.Override(9);
            grade.saturation.Override(8);
        }

        internal void Lamp(Vector3 p, float radius, string tint, float power)
        {
            var rgb = Kit.ColorOf(tint).linear * (power*.86f);
            rgb.a = 0;
            Paint(p, radius, rgb);
        }

        internal void Shade(Vector3 p, float radius) => Paint(p, radius, new Color(0,0,0,.74f));

        void Paint(Vector3 p, float radius, Color amount)
        {
            float x = (p.x + 5) * Density - .5f;
            float z = (p.z + 5) * Density - .5f;
            float r = radius * Density;
            for (int j = Mathf.Max(0, (int)(z-r)); j <= z+r && j < Height; j++)
                for (int i = Mathf.Max(0, (int)(x-r)); i <= x+r && i < Width; i++)
                {
                    float weight = Mathf.Max(0, 1 - ((i-x)*(i-x) + (j-z)*(j-z)) / (r*r));
                    colors[j*Width+i] += amount * (weight*weight);
                }
        }

        internal void Finish()
        {
            lighting.SetPixels(colors);
            lighting.Apply(false);
            Bind();
        }

        internal void Bind() => Shader.SetGlobalTexture("_StreetLightMap",lighting);

        internal void Release()
        {
            Object.Destroy(lighting);
            if (profile) Object.Destroy(profile);
        }
    }
}
