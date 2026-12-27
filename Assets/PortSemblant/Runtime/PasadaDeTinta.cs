using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace PortSemblant
{
    /// <summary>Dibuja el contorno de tinta sobre los opacos y el cielo, antes de los transparentes.</summary>
    [DisallowMultipleRendererFeature("Pasada de tinta")]
    public sealed class PasadaDeTinta : ScriptableRendererFeature
    {
        [SerializeField] Shader shader;

        Material material;
        Pasada pasada;

        public Shader Shader { set => shader = value; }

        public override void Create() =>
            pasada = new Pasada { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents };

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData datos)
        {
            if (!shader || datos.cameraData.cameraType is CameraType.Preview or CameraType.Reflection) return;
            if (!material) material = CoreUtils.CreateEngineMaterial(shader);
            pasada.Material = material;
            renderer.EnqueuePass(pasada);
        }

        protected override void Dispose(bool disposing) => CoreUtils.Destroy(material);

        sealed class Pasada : ScriptableRenderPass
        {
            sealed class Datos { public Material Material; }

            public Material Material;

            public Pasada() => ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal);

            public override void RecordRenderGraph(RenderGraph grafo, ContextContainer marco)
            {
                var recursos = marco.Get<UniversalResourceData>();
                using var paso = grafo.AddRasterRenderPass<Datos>("Port-Semblant: tinta", out var datos);
                datos.Material = Material;
                paso.UseTexture(recursos.cameraDepthTexture);
                paso.UseTexture(recursos.cameraNormalsTexture);
                paso.SetRenderAttachment(recursos.activeColorTexture, 0);
                paso.SetRenderFunc(static (Datos d, RasterGraphContext c) =>
                    c.cmd.DrawProcedural(Matrix4x4.identity, d.Material, 0, MeshTopology.Triangles, 3));
            }
        }
    }
}
