using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class AwakenScreen : ScriptableRenderPass
    {
        private static readonly int ViewId = Shader.PropertyToID("_FocusView");
        private static readonly int PulseId = Shader.PropertyToID("_Pulse");
        private static readonly int ExileId = Shader.PropertyToID("_Exile");
        private static readonly int CoverId = Shader.PropertyToID("_CoverTint");

        private readonly Camera _view;
        private readonly UniversalAdditionalCameraData _camera;
        private readonly Material _material;
        private Vector2 _center;
        private bool _visible;

        public AwakenScreen(Camera view, Shader shader, Color cover)
        {
            _view = view;
            _camera = view.GetComponent<UniversalAdditionalCameraData>();
            _material = new(shader);
            _material.SetColor(CoverId, cover);
            renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            requiresIntermediateTexture = true;
            RenderPipelineManager.beginCameraRendering += Enqueue;
        }

        public void Frame(Vector2 center, float clock, float dark, float age, float charge = 0f, float radius = 0f, float exile = 0f)
        {
            _center = center;
            _visible = dark > 0f || age >= 0f && age < .52f || exile > 0f;
            _material.SetVector(PulseId, new(clock, dark, age, charge));
            _material.SetVector(ExileId, new(radius, exile, 0f, 0f));
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= Enqueue;
            Object.Destroy(_material);
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            UniversalResourceData resources = frame.Get<UniversalResourceData>();
            if (resources.isActiveTargetBackBuffer)
                return;

            TextureHandle color = resources.activeColorTexture;
            TextureDesc desc = graph.GetTextureDesc(color);
            desc.name = "Awaken Scene Color";
            desc.clearBuffer = false;
            TextureHandle scene = graph.CreateTexture(desc);
            graph.AddBlitPass(color, scene, Vector2.one, Vector2.zero, passName: "Awaken Color Copy");
            RenderGraphUtils.BlitMaterialParameters pass = new(scene, color, _material, 0);
            graph.AddBlitPass(pass, passName: "Awaken Screen");
        }

        private void Enqueue(ScriptableRenderContext context, Camera camera)
        {
            if (camera != _view || !_visible)
                return;

            Vector3 focus = camera.WorldToViewportPoint(_center);
            _material.SetVector(ViewId, new(focus.x, focus.y, camera.aspect, camera.orthographicSize * 2f));
            _camera.scriptableRenderer.EnqueuePass(this);
        }
    }
}
