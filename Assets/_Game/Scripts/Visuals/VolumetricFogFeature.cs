using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Game.Visuals
{
    /// <summary>
    /// Draws the volumetric fog, in two steps: work it out in a small image, because it is slow, then
    /// scale that up over the full picture. Add it to a renderer asset (Assets/Settings/PC_Renderer);
    /// the look is set on the material.
    /// </summary>
    public class VolumetricFogFeature : ScriptableRendererFeature
    {
        [SerializeField] Material material;
        [Tooltip("How much smaller the fog image is. Lower is sharper but much slower: 2 costs four times as much as 4.")]
        [SerializeField, Range(1, 8)] int downscale = 4;

        FogPass pass;

        public override void Create() =>
            pass = new FogPass { renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing };

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            CameraType type = renderingData.cameraData.cameraType;
            if (material == null || (type != CameraType.Game && type != CameraType.SceneView)) return;

            pass.ConfigureInput(ScriptableRenderPassInput.Depth);
            pass.Material = material;
            pass.Downscale = downscale;
            renderer.EnqueuePass(pass);
        }

        class FogPass : ScriptableRenderPass
        {
            const int MarchPass = 0, CombinePass = 1; // The order in VolumetricFog.shader.
            static readonly int FogSize = Shader.PropertyToID("_FogSize");

            public Material Material;
            public int Downscale;

            class PassData
            {
                public Material Material;
                public TextureHandle Fog;
                public Vector4 Size;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var resources = frame.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer) return;

                TextureDesc size = graph.GetTextureDesc(resources.activeColorTexture);
                int width = Mathf.Max(1, size.width / Downscale), height = Mathf.Max(1, size.height / Downscale);
                TextureHandle fog = graph.CreateTexture(new TextureDesc(width, height)
                {
                    name = "Volumetric Fog",
                    format = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat,
                    filterMode = FilterMode.Point,
                });

                using (var builder = graph.AddRasterRenderPass<PassData>("Volumetric Fog March", out var data))
                {
                    data.Material = Material;
                    builder.UseTexture(resources.cameraDepthTexture);
                    builder.UseAllGlobalTextures(true); // The shadow map.
                    builder.SetRenderAttachment(fog, 0);
                    builder.SetRenderFunc(static (PassData d, RasterGraphContext context) =>
                        Blitter.BlitTexture(context.cmd, new Vector4(1, 1, 0, 0), d.Material, MarchPass));
                }

                using (var builder = graph.AddRasterRenderPass<PassData>("Volumetric Fog Combine", out var data))
                {
                    data.Material = Material;
                    data.Fog = fog;
                    data.Size = new Vector4(width, height, 1f / width, 1f / height);
                    builder.UseTexture(fog);
                    builder.UseTexture(resources.cameraDepthTexture);
                    builder.AllowGlobalStateModification(true);
                    builder.SetRenderAttachment(resources.activeColorTexture, 0);
                    builder.SetRenderFunc(static (PassData d, RasterGraphContext context) =>
                    {
                        context.cmd.SetGlobalVector(FogSize, d.Size);
                        Blitter.BlitTexture(context.cmd, d.Fog, new Vector4(1, 1, 0, 0), d.Material, CombinePass);
                    });
                }
            }
        }
    }
}
