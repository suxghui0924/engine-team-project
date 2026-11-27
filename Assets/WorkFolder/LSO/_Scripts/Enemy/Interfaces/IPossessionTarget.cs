using UnityEngine;
using PlayerBody = WorkFolder.SUH._Scripts.Player.Player;

namespace WorkFolder.LSO._Scripts.Enemy.Interfaces
{
    public interface IPossessionTarget : IPossessable
    {
        PlayerBody Player { get; }

        void Clear();
        void ForceRelease();
        void Leave(Vector2 direction, IPossessable next);
    }
}
