using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Metroidbrainia.Hand3DExperiment
{
    // Keeps original TMP presets on the renderer. Only explicit masked draws use these copies.
    internal sealed class Hand3DOKRevealMaterials
    {
        private readonly Dictionary<Material, Material> copies = new Dictionary<Material, Material>();
        internal static string SdfResource(Material material)
        {
            if (material == null || material.shader == null) return null;
            switch (material.shader.name)
            {
                case "TextMeshPro/Distance Field": return "Hand3DOKRevealTMP";
                case "TextMeshPro/Mobile/Distance Field": return "Hand3DOKRevealTMPMobile";
                case "TextMeshPro/Distance Field SSD": return "Hand3DOKRevealTMPSSD";
                case "TextMeshPro/Mobile/Distance Field SSD": return "Hand3DOKRevealTMPMobileSSD";
                default: return null;
            }
        }
        internal static int ForwardPass(Material material)
        {
            if (material == null) return -1;
            if (SdfResource(material) != null) return 0;
            if (material.renderQueue > (int)RenderQueue.AlphaTest + 50) return -1;
            for (int p = 0; p < material.passCount; p++)
            {
                string mode = material.shader.FindPassTagValue(p, new ShaderTagId("LightMode")).name;
                if (string.IsNullOrEmpty(mode) || mode == "UniversalForward" || mode == "UniversalForwardOnly" || mode == "SRPDefaultUnlit") return p;
            }
            return -1;
        }
        internal Material ForDraw(Material original)
        {
            string resource = SdfResource(original);
            if (resource == null) return original;
            if (!copies.TryGetValue(original, out var copy))
            {
                var shader = Resources.Load<Shader>(resource);
                if (shader == null || !shader.isSupported) return null;
                copy = new Material(original) { shader = shader, hideFlags = HideFlags.HideAndDontSave };
                copies.Add(original, copy);
            }
            // Reflect preset, atlas, keyword and localization changes without allocating another material.
            copy.CopyPropertiesFromMaterial(original);
            return copy;
        }
        internal void Release()
        {
            foreach (var copy in copies.Values) CoreUtils.Destroy(copy);
            copies.Clear();
        }
    }
}