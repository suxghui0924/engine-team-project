using UnityEngine;
using WorkFolder.Chaehee._Scripts.RoomSystem;
using WorkFolder.SUH._Scripts.Player;
using WorkFolder.SUH._Scripts.Possession;

namespace WorkFolder.LSO._Scripts.RoomLink
{
    public sealed class RoomTransitionBridge : MonoBehaviour, IRoomTransitionTarget
    {
        [SerializeField] private Player player;
        [SerializeField] private PossessionController possession;

        private Rigidbody2D _body;

        private void Awake() => _body = player.GetComponent<Rigidbody2D>();

        public void MoveToRoomPosition(Vector3 position)
        {
            if (possession.IsPossessing)
                possession.ForceRelease(position);
            else
                player.transform.position = position;

            _body.linearVelocity = Vector2.zero;
        }

        public void SetRoomTransitionLocked(bool locked)
        {
            _body.linearVelocity = Vector2.zero;
            _body.simulated = !locked;
        }
    }
}
