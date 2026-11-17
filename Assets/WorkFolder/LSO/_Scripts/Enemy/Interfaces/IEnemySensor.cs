using UnityEngine;

namespace WorkFolder.LSO._Scripts.Enemy.Interfaces
{
    public interface IEnemySensor
    {
        bool HasTarget { get; }
        Transform Target { get; }

        void Tick(float dt);
        void ClearTarget();
        bool HasGroundAhead(float direction);
        bool HasWallAhead(float direction);
    }
}
