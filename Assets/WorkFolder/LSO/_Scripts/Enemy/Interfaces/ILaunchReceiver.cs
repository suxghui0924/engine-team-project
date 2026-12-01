using UnityEngine;
using EnemyBase = WorkFolder.LSO._Scripts.Enemy.Enemy;

namespace WorkFolder.LSO._Scripts.Enemy.Interfaces
{
    public interface ILaunchReceiver
    {
        bool Receive(EnemyBase from, Vector2 velocity);
    }
}
