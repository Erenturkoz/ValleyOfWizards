using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BuyucuArena.Editor
{
    /// <summary>
    /// Makes the imported VFX packs render in URP. Materials on built-in particle shaders
    /// (Hovl Studio's pack) are switched in place to "Universal Render Pipeline/Particles/Unlit"
    /// (or Lit for the one surface material), keeping texture, tint, blend mode, soft particles and
    /// culling. Materials that already use a URP or Cartoon FX shader are left alone, so running
    /// this again changes nothing. Menu "Buyucu Arena/Convert VFX Pack Materials"; batch method
    /// <c>BuyucuArena.Editor.VfxPackImporter.Build</c>.
    /// </summary>
    public static class VfxPackImporter
    {
        public const string PackRoot = "Assets/ThirdParty/VFX";
        public const string ParticlesUnlit = "Universal Render Pipeline/Particles/Unlit";
        public const string ParticlesLit = "Universal Render Pipeline/Particles/Lit";

        private static readonly string[] BuiltInParticleUnlit =
        {
            "Particles/Standard Unlit", "Legacy Shaders/Particles/Alpha Blended", "Legacy Shaders/Particles/Additive",
            "Legacy Shaders/Particles/Alpha Blended Premultiply", "Legacy Shaders/Particles/Multiply",
            "Legacy Shaders/Particles/Additive (Soft)", "Legacy Shaders/Particles/~Additive-Multiply",
            "Mobile/Particles/Alpha Blended", "Mobile/Particles/Additive", "Mobile/Particles/Multiply",
        };

        [MenuItem("Buyucu Arena/Convert VFX Pack Materials")]
        public static void Build()
        {
            int converted = ConvertAll();
            AssetDatabase.SaveAssets();
            Debug.Log($"[VfxPackImporter] Converted {converted} pack material(s) to URP.");
        }

        /// <summary>Shader names that render correctly in this URP project.</summary>
        public static bool IsUrpShaderName(string shaderName)
        {
            if (string.IsNullOrEmpty(shaderName)) return false;
            return shaderName.StartsWith("Universal Render Pipeline/")
                || shaderName.StartsWith("Cartoon FX/")
                || shaderName.StartsWith("Shader Graphs/");
        }

        public static bool IsUrpCompatible(Material material) =>
            material != null && material.shader != null && IsUrpShaderName(material.shader.name)
            && material.shader.name != "Hidden/InternalErrorShader";

        /// <summary>Converts every pack material that needs it and returns how many changed.</summary>
        public static int ConvertAll()
        {
            var unlit = Shader.Find(ParticlesUnlit);
            var lit = Shader.Find(ParticlesLit);
            if (unlit == null || lit == null)
            {
                Debug.LogError("[VfxPackImporter] URP particle shaders not found; is the URP package installed?");
                return 0;
            }

            int count = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { PackRoot }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null || material.shader == null) continue;
                string name = material.shader.name;
                if (name == "Particles/Standard Surface") { Convert(material, lit, lit: true); count++; }
                else if (System.Array.IndexOf(BuiltInParticleUnlit, name) >= 0) { Convert(material, unlit, lit: false); count++; }
            }
            return count;
        }

        private static void Convert(Material material, Shader target, bool lit)
        {
            // Read everything before the shader changes: Unity drops properties the new shader lacks.
            Texture mainTex = material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
            Vector2 tiling = material.HasProperty("_MainTex") ? material.GetTextureScale("_MainTex") : Vector2.one;
            Vector2 offset = material.HasProperty("_MainTex") ? material.GetTextureOffset("_MainTex") : Vector2.zero;
            Texture bump = material.HasProperty("_BumpMap") ? material.GetTexture("_BumpMap") : null;
            Color color = material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;
            float mode = ReadMode(material);
            float cull = material.HasProperty("_Cull") ? material.GetFloat("_Cull") : 2f;
            bool soft = material.HasProperty("_SoftParticlesEnabled") && material.GetFloat("_SoftParticlesEnabled") > 0.5f;
            float near = material.HasProperty("_SoftParticlesNearFadeDistance") ? material.GetFloat("_SoftParticlesNearFadeDistance") : 0f;
            float far = material.HasProperty("_SoftParticlesFarFadeDistance") ? material.GetFloat("_SoftParticlesFarFadeDistance") : 1f;
            int queue = material.renderQueue;

            material.shader = target;
            material.SetTexture("_BaseMap", mainTex);
            material.SetTextureScale("_BaseMap", tiling);
            material.SetTextureOffset("_BaseMap", offset);
            material.SetColor("_BaseColor", color);
            if (lit && bump != null)
            {
                material.SetTexture("_BumpMap", bump);
                material.EnableKeyword("_NORMALMAP");
            }
            ApplyBlend(material, mode);
            material.SetFloat("_Cull", cull);
            material.SetFloat("_SoftParticlesEnabled", soft ? 1f : 0f);
            material.SetFloat("_SoftParticlesNearFadeDistance", near);
            material.SetFloat("_SoftParticlesFarFadeDistance", far);
            SetKeyword(material, "_SOFTPARTICLES_ON", soft);
            material.renderQueue = mode <= 1f ? (mode == 1f ? (int)RenderQueue.AlphaTest : (int)RenderQueue.Geometry)
                : Mathf.Max(queue, (int)RenderQueue.Transparent);
            EditorUtility.SetDirty(material);
        }

        // Standard particle _Mode: 0 opaque, 1 cutout, 2 fade, 3 transparent, 4 additive, 5 subtractive, 6 modulate.
        private static float ReadMode(Material m)
        {
            if (m.HasProperty("_Mode")) return m.GetFloat("_Mode");
            if (m.HasProperty("_DstBlend")) return Mathf.Approximately(m.GetFloat("_DstBlend"), 1f) ? 4f : 2f;
            return 2f;
        }

        private static void ApplyBlend(Material m, float mode)
        {
            bool transparent = mode >= 2f;
            bool additive = mode == 4f;
            bool premultiply = mode == 3f;
            bool modulate = mode == 6f;
            m.SetFloat("_Surface", transparent ? 1f : 0f);
            m.SetFloat("_Blend", additive ? 2f : premultiply ? 1f : modulate ? 3f : 0f);
            m.SetFloat("_AlphaClip", mode == 1f ? 1f : 0f);
            SetKeyword(m, "_ALPHATEST_ON", mode == 1f);
            SetKeyword(m, "_SURFACE_TYPE_TRANSPARENT", transparent);
            SetKeyword(m, "_ALPHAPREMULTIPLY_ON", premultiply);
            SetKeyword(m, "_ALPHAMODULATE_ON", modulate);
            SetKeyword(m, "_ALPHABLEND_ON", false);
            SetKeyword(m, "_ALPHAPREMULTIPLY_ON", premultiply);
            if (!transparent)
            {
                m.SetFloat("_SrcBlend", (float)BlendMode.One);
                m.SetFloat("_DstBlend", (float)BlendMode.Zero);
                m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
                m.SetFloat("_DstBlendAlpha", (float)BlendMode.Zero);
                m.SetFloat("_ZWrite", 1f);
                m.SetOverrideTag("RenderType", mode == 1f ? "TransparentCutout" : "Opaque");
                return;
            }
            BlendMode src = premultiply ? BlendMode.One : modulate ? BlendMode.DstColor : BlendMode.SrcAlpha;
            BlendMode dst = additive ? BlendMode.One : premultiply ? BlendMode.OneMinusSrcAlpha
                : modulate ? BlendMode.Zero : BlendMode.OneMinusSrcAlpha;
            m.SetFloat("_SrcBlend", (float)src);
            m.SetFloat("_DstBlend", (float)dst);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
        }

        private static void SetKeyword(Material m, string keyword, bool on)
        {
            if (on) m.EnableKeyword(keyword);
            else m.DisableKeyword(keyword);
        }

        /// <summary>Distinct shader names used by materials under <paramref name="root"/>; for diagnostics.</summary>
        public static IEnumerable<string> ShaderNames(string root)
        {
            var names = new SortedSet<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { root }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (material != null && material.shader != null) names.Add(material.shader.name);
            }
            return names;
        }
    }
}
