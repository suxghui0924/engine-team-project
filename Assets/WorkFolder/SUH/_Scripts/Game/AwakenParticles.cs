using UnityEngine;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class AwakenParticles
    {
        private static readonly int ModeId = Shader.PropertyToID("_Mode");
        private static readonly int SpiritId = Shader.PropertyToID("_Spirit");
        private static readonly int FocusId = Shader.PropertyToID("_Focus");
        private static readonly int FrameId = Shader.PropertyToID("_FlowFrame");
        private static readonly int MotionId = Shader.PropertyToID("_Motion");

        private readonly Material _orbitMat;
        private readonly Material _flowMat;
        private readonly Material _sparkMat;
        private readonly Material _emberMat;
        private readonly GpuParticles _orbit;
        private readonly GpuParticles _flow;
        private readonly GpuParticles _sparks;
        private readonly GpuParticles _embers;

        public AwakenParticles(Transform parent, Shader shader, int order)
        {
            _orbitMat = MaterialFor(shader, 0f);
            _flowMat = MaterialFor(shader, 1f);
            _sparkMat = MaterialFor(shader, 2f);
            _emberMat = MaterialFor(shader, 3f);
            _orbit = new(parent, _orbitMat, 56, order);
            _flow = new(parent, _flowMat, 192, order);
            _sparks = new(parent, _sparkMat, 256, order);
            _embers = new(parent, _emberMat, 112, order);
        }

        public void Orbit(Vector2 spirit, float scale, float clock, float fade)
        {
            _orbitMat.SetVector(SpiritId, spirit);
            _orbitMat.SetVector(MotionId, new(clock, fade, scale, 0f));
        }

        public void Flow(Vector2 spirit, Vector2 focus, Vector2 frame, float clock, float pull, float peak)
        {
            _flowMat.SetVector(SpiritId, spirit);
            _flowMat.SetVector(FocusId, focus);
            _flowMat.SetVector(FrameId, frame);
            _flowMat.SetVector(MotionId, new(clock, pull, peak, 0f));
        }

        public void Burst(Vector2 center)
        {
            Tick();
            _sparks.Burst(center, 1f);
            _embers.Burst(center, 1f);
        }

        public void Tick() => GpuParticles.Tick();

        public void Dispose()
        {
            _orbit.Release();
            _flow.Release();
            _sparks.Release();
            _embers.Release();
            Object.Destroy(_orbitMat);
            Object.Destroy(_flowMat);
            Object.Destroy(_sparkMat);
            Object.Destroy(_emberMat);
        }

        private static Material MaterialFor(Shader shader, float mode)
        {
            Material material = new(shader);
            material.SetFloat(ModeId, mode);
            return material;
        }
    }
}
