using UnityEngine;

namespace WorkFolder.SUH._Scripts.Agent.Interface
{
    public interface IMover
    {
        Vector2 Velocity { get; }

        void MoveRigidbody(float direction);
        void StopImplement();
    }
}
