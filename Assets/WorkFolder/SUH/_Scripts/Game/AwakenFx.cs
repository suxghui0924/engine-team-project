using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WorkFolder.SUH._Scripts.Game
{
    internal sealed class AwakenFx
    {
        private const int BeamPoints = 21;
        private const float SpiritRadius = 1.15f;

        private static readonly int FxId = Shader.PropertyToID("_Fx");

        private readonly GameObject _host;
        private readonly Camera _view;
        private readonly Mesh _quad;
        private readonly MeshRenderer _spirit;
        private readonly MeshRenderer _aura;
        private readonly LineRenderer _beam;
        private readonly Material _spiritMat;
        private readonly Material _auraMat;
        private readonly Material _beamMat;
        private readonly AwakenParticles _particles;
        private readonly AwakenScreen _screen;
        private readonly Volume _volume;
        private readonly VolumeProfile _profile;
        private readonly ChromaticAberration _chroma;
        private readonly LensDistortion _lens;
        private readonly Vignette _vignette;
        private readonly Bloom _bloom;
        private readonly bool _bloomEnabled;
        private readonly float _started;

        private float Clock => Time.unscaledTime - _started;

        public AwakenFx(Camera view, SpriteRenderer orb, Color cover, Shader worldShader, Shader particleShader,
            Shader screenShader, bool bloomEnabled)
        {
            _view = view;
            _started = Time.unscaledTime;
            _bloomEnabled = bloomEnabled;
            _host = new("Awaken FX");
            _quad = new()
            {
                name = "Awaken Quad",
                vertices = new Vector3[] { new(-1f, -1f), new(1f, -1f), new(1f, 1f), new(-1f, 1f) },
                uv = new Vector2[] { new(0f, 0f), new(1f, 0f), new(1f, 1f), new(0f, 1f) },
                triangles = new[] { 0, 2, 1, 0, 3, 2 }
            };
            _spiritMat = new(worldShader);
            _auraMat = new(worldShader);
            _beamMat = new(worldShader);
            _spirit = Quad("Spirit", _spiritMat, orb.sortingLayerID, orb.sortingOrder);
            _aura = Quad("Aura", _auraMat, orb.sortingLayerID, orb.sortingOrder - 1);
            _beam = Beam(orb.sortingLayerID, orb.sortingOrder - 1);
            _particles = new(_host.transform, particleShader, orb.sortingOrder + 1);

            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _chroma = _profile.Add<ChromaticAberration>();
            _lens = _profile.Add<LensDistortion>();
            _vignette = _profile.Add<Vignette>();
            _vignette.smoothness.Override(.75f);
            if (_bloomEnabled)
            {
                _bloom = _profile.Add<Bloom>();
                _bloom.threshold.Override(.85f);
                _bloom.scatter.Override(.72f);
            }

            _volume = _host.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 100f;
            _volume.weight = 0f;
            _volume.sharedProfile = _profile;
            _screen = new(view, screenShader, cover);
        }

        public void ShowSpirit(Vector2 spirit, float fade) => DrawSpirit(spirit, 1f, fade);

        public void Absorb(Vector2 spirit, Vector2 center, float scale, float fade, float pull)
        {
            DrawSpirit(spirit, scale, fade);
            DrawBeam(spirit, center, pull);
            DrawFlow(spirit, center, pull, 0f);
            _screen.Frame(center, Clock, .3f * pull * pull, -1f);
            Grade(pull, .28f * pull, 0f, .48f * pull, .4f * pull);
        }

        public void Peak(Vector2 center, float charge)
        {
            _beam.enabled = false;
            DrawFlow(center, center, 1f, charge);
            _screen.Frame(center, Clock, Mathf.Lerp(.3f, .97f, charge), -1f, charge);
            Grade(1f, Mathf.Lerp(.28f, .45f, charge), 0f, Mathf.Lerp(.48f, .7f, charge), .4f + .45f * charge);
        }

        public void Burst(Vector2 center)
        {
            _particles.Flow(Vector2.zero, Vector2.zero, Vector2.zero, Clock, 0f, 0f);
            _particles.Burst(center);
        }

        public void Wake(Vector2 center, float age)
        {
            _screen.Frame(center, Clock, .55f * Decay(age, .1f), age);
            Afterglow(center, age);
        }

        public void Exile(Vector2 center, float age, float radius, float rate)
        {
            _screen.Frame(center, Clock, 0f, age, radius: radius, exile: rate);
            Afterglow(center, age);
        }

        public void Dispose()
        {
            _screen.Dispose();
            _host.SetActive(false);
            _particles.Dispose();
            foreach (VolumeComponent effect in _profile.components)
                Object.Destroy(effect);

            Object.Destroy(_profile);
            Object.Destroy(_quad);
            Object.Destroy(_spiritMat);
            Object.Destroy(_auraMat);
            Object.Destroy(_beamMat);
            Object.Destroy(_host);
        }

        private void DrawSpirit(Vector2 spirit, float scale, float fade)
        {
            _spirit.enabled = fade > 0f;
            _spirit.transform.position = spirit;
            _spirit.transform.localScale = Vector3.one * (SpiritRadius * scale);
            _spiritMat.SetVector(FxId, new(0f, fade, Clock, 0f));
            _particles.Orbit(spirit, scale, Clock, fade);
        }

        private void DrawBeam(Vector2 spirit, Vector2 center, float pull)
        {
            Vector2 path = center - spirit;
            _beam.enabled = pull > .01f && path.sqrMagnitude > .003f;
            if (!_beam.enabled)
                return;

            Vector2 side = Vector2.Perpendicular(path.normalized);
            float clock = Clock;
            for (int i = 0; i < BeamPoints; i++)
            {
                float along = i / (BeamPoints - 1f);
                float wave = Mathf.Sin(along * Mathf.PI) * (Mathf.Sin(along * 11f - clock * 19f)
                    + .35f * Mathf.Sin(along * 27f + clock * 23f));
                _beam.SetPosition(i, spirit + path * along + side * (wave * (.1f + .13f * pull)));
            }

            _beam.widthMultiplier = Mathf.Lerp(.04f, .36f, pull);
            _beamMat.SetVector(FxId, new(1f, pull, clock, 0f));
        }

        private void DrawFlow(Vector2 spirit, Vector2 center, float pull, float peak)
        {
            float height = _view.orthographicSize;
            Vector2 frame = new(height * _view.aspect, height);
            _particles.Flow(spirit, center, frame, Clock, pull, peak);
        }

        private void Afterglow(Vector2 center, float age)
        {
            float rays = Decay(age, .43f);
            float pulse = .48f + .13f * Mathf.Sin(Clock * 11f);
            _aura.enabled = true;
            _aura.transform.position = center;
            _aura.transform.localScale = Vector3.one * Mathf.Lerp(1.35f, 6.5f, rays * rays);
            _auraMat.SetVector(FxId, new(2f, pulse, Clock, rays));
            _particles.Tick();

            float punch = Decay(age, .32f);
            float lens = Mathf.Sin(Mathf.Clamp01(age / .28f) * Mathf.PI) * -.27f;
            Grade(Decay(age, 1.15f), .62f * punch, lens, .19f + .29f * punch, .65f + 4.6f * punch * punch);
        }

        private void Grade(float weight, float chroma, float lens, float vignette, float bloom)
        {
            _volume.weight = weight;
            _chroma.intensity.Override(chroma);
            _lens.intensity.Override(lens);
            _vignette.intensity.Override(vignette);
            if (_bloomEnabled)
                _bloom.intensity.Override(bloom);
        }

        private MeshRenderer Quad(string name, Material material, int layer, int order)
        {
            GameObject mark = new(name);
            mark.transform.SetParent(_host.transform, false);
            mark.AddComponent<MeshFilter>().sharedMesh = _quad;
            MeshRenderer render = mark.AddComponent<MeshRenderer>();
            render.sharedMaterial = material;
            Configure(render, layer, order);
            return render;
        }

        private LineRenderer Beam(int layer, int order)
        {
            GameObject mark = new("Spirit Beam");
            mark.transform.SetParent(_host.transform, false);
            LineRenderer render = mark.AddComponent<LineRenderer>();
            render.sharedMaterial = _beamMat;
            render.positionCount = BeamPoints;
            render.useWorldSpace = true;
            render.textureMode = LineTextureMode.Stretch;
            Configure(render, layer, order);
            return render;
        }

        private static void Configure(Renderer render, int layer, int order)
        {
            render.sortingLayerID = layer;
            render.sortingOrder = order;
            render.shadowCastingMode = ShadowCastingMode.Off;
            render.receiveShadows = false;
            render.enabled = false;
        }

        private static float Decay(float age, float life) => 1f - Mathf.Clamp01(age / life);
    }
}
