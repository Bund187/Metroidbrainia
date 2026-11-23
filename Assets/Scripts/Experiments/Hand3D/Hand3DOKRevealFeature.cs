using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Metroidbrainia.Hand3DExperiment
{
    // Installed explicitly in Unity. No renderer/pipeline asset is edited by runtime code.
    public sealed class Hand3DOKRevealFeature : ScriptableRendererFeature
    {
        [SerializeField] private Shader compositeShader;
        private Material material;
        private RevealPass pass;
        public override void Create()
        {
            CoreUtils.Destroy(material);
            if (compositeShader == null) compositeShader = Shader.Find("Hidden/Metroidbrainia/Hand3DOKReveal");
            if (compositeShader == null) return;
            material = CoreUtils.CreateEngineMaterial(compositeShader);
            pass = new RevealPass(material);
        }
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (pass == null || renderingData.cameraData.cameraType != CameraType.Game) return;
            var camera = renderingData.cameraData.camera;
            if (Hand3DOKReveal.ForCamera(camera) != null) renderer.EnqueuePass(pass);
        }
        protected override void Dispose(bool disposing) { CoreUtils.Destroy(material); material = null; pass = null; }

        private sealed class RevealPass : ScriptableRenderPass
        {
            private readonly Material material;
            private sealed class DrawData
            {
                internal TextureHandle depth;
                internal Material material;
                internal readonly List<Hand3DOKRevealable.Draw> draws = new List<Hand3DOKRevealable.Draw>();
            }
            private sealed class CompositeData
            {
                internal TextureHandle color;
                internal Material material;
                internal Vector4 center, basis;
            }
            internal RevealPass(Material material)
            {
                this.material = material;
                renderPassEvent = RenderPassEvent.BeforeRenderingTransparents;
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var camera = frameData.Get<UniversalCameraData>().camera;
                var owner = Hand3DOKReveal.ForCamera(camera);
                if (owner == null || !owner.TryGetAperture(camera, out Vector2 center, out Vector2 x, out Vector2 y)) return;
                var resources = frameData.Get<UniversalResourceData>();
                if (!resources.cameraDepthTexture.IsValid()) return;
                var descriptor = graph.GetTextureDesc(resources.activeColorTexture);
                descriptor.name = "OK Reveal Color"; descriptor.msaaSamples = MSAASamples.None;
                descriptor.depthBufferBits = DepthBits.None; descriptor.colorFormat = GraphicsFormat.R16G16B16A16_SFloat;
                descriptor.clearBuffer = true; descriptor.clearColor = Color.clear;
                var color = graph.CreateTexture(descriptor);
                descriptor.name = "OK Reveal Private Depth"; descriptor.colorFormat = GraphicsFormat.None;
                descriptor.depthBufferBits = DepthBits.Depth32;
                var depth = graph.CreateTexture(descriptor);
                using (var builder = graph.AddRasterRenderPass<DrawData>("OK Reveal: isolated original materials", out var data))
                {
                    data.depth = resources.cameraDepthTexture; data.material = material;
                    Hand3DOKRevealable.Collect(camera, data.draws);
                    builder.UseTexture(data.depth, AccessFlags.Read);
                    builder.SetRenderAttachment(color, 0, AccessFlags.Write);
                    builder.SetRenderAttachmentDepth(depth, AccessFlags.Write);
                    builder.SetRenderFunc((DrawData d, RasterGraphContext context) =>
                    {
                        // Copy the world's opaque depth into a private attachment. Hidden
                        // geometry must never change the depth used by the normal scene.
                        Blitter.BlitTexture(context.cmd, d.depth, new Vector4(1, 1, 0, 0), d.material, 0);
                        foreach (var draw in d.draws)
                            if (draw.renderer != null && draw.material != null && draw.renderer.enabled && draw.renderer.gameObject.activeInHierarchy)
                                context.cmd.DrawRenderer(draw.renderer, draw.material, draw.submesh, draw.pass);
                    });
                }
                using (var builder = graph.AddRasterRenderPass<CompositeData>("OK Reveal: aperture composite", out var data))
                {
                    data.color = color; data.material = material;
                    data.center = new Vector4(center.x, center.y, 0, 0); data.basis = new Vector4(x.x, x.y, y.x, y.y);
                    builder.UseTexture(color, AccessFlags.Read);
                    builder.SetRenderAttachment(resources.activeColorTexture, 0, AccessFlags.ReadWrite);
                    builder.SetRenderFunc((CompositeData d, RasterGraphContext context) =>
                    {
                        d.material.SetVector("_OKCenter", d.center); d.material.SetVector("_OKBasis", d.basis);
                        Blitter.BlitTexture(context.cmd, d.color, new Vector4(1, 1, 0, 0), d.material, 1);
                    });
                }
            }
        }
    }
}
