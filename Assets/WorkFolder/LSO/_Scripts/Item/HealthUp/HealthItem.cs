using System;
using CombatSystem;
using DevLib.ModuleSystem;
using UnityEngine;
using WorkFolder.Chaehee._Scripts.RoomSystem;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;
using PlayerBody = WorkFolder.SUH._Scripts.Player.Player;

namespace WorkFolder.LSO._Scripts.Item.HealthUp
{
    public sealed class HealthItem : MonoBehaviour, IRoomResettable
    {
        [SerializeField] private HealthItemRuleSO healthItemRule;
        [SerializeField] private string pickupId;

        public event Action<PlayerBody> OnCollected;

        private void Awake()
        {
            if (string.IsNullOrEmpty(pickupId))
                Debug.LogError("아이디 없음", this);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (PickupLog.Has(pickupId))
                return;

            PlayerBody player = FindPlayer(other);
            if (player == null)
                return;

            PickupLog.AddHeartPiece(pickupId);
            if (PickupLog.HeartPieces % healthItemRule.PiecesPerHeart == 0)
                MaxHealthUp(player);

            OnCollected?.Invoke(player);
            gameObject.SetActive(false);
        }

        public void ResetForRoom() => gameObject.SetActive(!PickupLog.Has(pickupId));

        private void MaxHealthUp(PlayerBody player)
        {
            IHealth health = player.Health;
            health.SetMaxHealth(health.MaxHealth + healthItemRule.Amount);
            health.CurrentHealth = health.MaxHealth;
        }

        private PlayerBody FindPlayer(Collider2D other)
        {
            PlayerBody player = other.GetComponentInParent<PlayerBody>();
            if (player != null)
                return player;

            ModuleOwner owner = other.GetComponentInParent<ModuleOwner>();
            if (owner == null)
                return null;

            IPossessionTarget possession = owner.GetModule<IPossessionTarget>();
            if (possession == null || !possession.IsPossessed)
                return null;

            return possession.Player;
        }
    }
}
