using CombatSystem;
using DevLib.ModuleSystem;
using UnityEngine;
using WorkFolder.SUH._Scripts.Agent.Interface;
using WorkFolder.SUH._Scripts.Possession;

namespace WorkFolder.LSO._Scripts.Trap
{
    public sealed class TrapResolver : MonoModule, IAfterInitModule
    {
        private PossessionController _possession;
        private IAgentRenderer _renderer;
        private IHealth _health;
        private IMover _mover;
        private int _damagedFrame = -1;

        public PossessionController Controller => _possession;

        private void OnDisable() => _damagedFrame = -1;

        private void OnDestroy() => _health.OnHealthChanged -= HandleHealthChanged;

        public void AfterInit()
        {
            _renderer = Owner.GetModule<IAgentRenderer>();
            _health = Owner.GetModule<IHealth>();
            _mover = Owner.GetModule<IMover>();
            _health.OnHealthChanged += HandleHealthChanged;
        }

        public void Bind(PossessionController controller) => _possession = controller;

        public void ResolveHazard()
        {
            if (_damagedFrame != Time.frameCount)
                return;

            if (!_health.IsAlive)
                return;

            HazardRespawnMarker marker = HazardRespawnMarker.Current;
            if (marker == null)
                return;

            Vector2 safe = marker.SpawnPosition;
            if (_possession.IsPossessing)
            {
                _possession.ForceRelease(safe);
                _renderer.Flip(marker.FacingRight ? 1f : -1f);
                return;
            }

            Owner.transform.position = safe;
            _mover.StopImplement();
            _renderer.Flip(marker.FacingRight ? 1f : -1f);
        }

        private void HandleHealthChanged(float before, float current, float max)
        {
            if (current < before)
                _damagedFrame = Time.frameCount;
        }
    }
}
