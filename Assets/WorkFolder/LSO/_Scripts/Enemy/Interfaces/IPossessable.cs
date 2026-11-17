using CombatSystem;
using UnityEngine;
using WorkFolder.SUH._Scripts.Player;
using WorkFolder.SUH._Scripts.Possession;

namespace WorkFolder.LSO._Scripts.Enemy.Interfaces
{
    public interface IPossessable
    {
        bool CanPossess { get; }
        bool IsPossessed { get; }
        GameObject GameObject { get; }
        IControllableBody Body { get; }
        Vector2 ExitCenter { get; }
        Vector2 ExitVelocity { get; }

        string GetBlockReason();
        void OnPossessed(Player player, IHealth hostHealth);
        void OnReleased();
    }
}
