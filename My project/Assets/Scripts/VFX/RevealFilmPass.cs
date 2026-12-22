// Mục đích tệp: vẽ hình phim của màn trình diễn lên khung hình đã hoàn tất, dưới giao diện và đúng độ phân giải màn hình.
// Nhóm chức năng: hiệu ứng hình ảnh và công cụ dựng hiệu ứng trong Unity. Các chú thích tại từng khai báo bên dưới mô tả thêm điều kiện và cách xử lý cụ thể.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace PickleVerse.VFX
{
    /// <summary>
    /// Draws the film over the finished frame: after the room's grading, so nothing changes colour when one dissolves into the other, and
    /// after the frame was brought to the screen's size, so every pixel of the film stays as sharp as it is whatever the render scale.
    /// The HUD comes on top. Queued for one camera only, while the film shows.
    /// </summary>
    sealed class RevealFilmPass : ScriptableRenderPass
    {
        static readonly int TargetId = Shader.PropertyToID("_FilmTarget");

        class PassData
        {
            public Material material;
            public MaterialPropertyBlock block;
            public TextureHandle target;
            public bool srgb;
        }

        readonly Material material;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        public RevealFilmPass(Material material)
        {
            this.material = material;
            renderPassEvent = RenderPassEvent.AfterRendering;
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            if (!material)
                return;
            var resources = frame.Get<UniversalResourceData>();
            using (var builder = graph.AddRasterRenderPass<PassData>("Reveal Film", out var pass))
            {
                pass.material = material;
                pass.block = block;
                pass.target = resources.activeColorTexture;
                pass.srgb = resources.isActiveTargetBackBuffer && Display.main.requiresSrgbBlitToBackbuffer;
                builder.SetRenderAttachment(pass.target, 0, AccessFlags.ReadWrite);
                builder.SetRenderFunc(static (PassData p, RasterGraphContext context) =>
                {
                    bool topFirst = context.GetTextureUVOrigin(in p.target) == TextureUVOrigin.TopLeft;
                    p.block.SetVector(TargetId, new Vector4(topFirst ? 1 : 0, p.srgb ? 1 : 0));
                    context.cmd.DrawProcedural(Matrix4x4.identity, p.material, 0, MeshTopology.Triangles, 3, 1, p.block);
                });
            }
        }
    }
}
