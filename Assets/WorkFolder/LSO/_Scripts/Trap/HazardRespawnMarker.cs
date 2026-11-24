using DevLib.ModuleSystem;
using UnityEngine;
using WorkFolder.LSO._Scripts.Enemy.Interfaces;
using PlayerBody = WorkFolder.SUH._Scripts.Player.Player;

namespace WorkFolder.LSO._Scripts.Trap
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class HazardRespawnMarker : MonoBehaviour
    {
        [SerializeField] private bool facingRight = true;
        [SerializeField] private float senseDistance = 3f;
        [SerializeField] private float yOffset;
        [SerializeField] private LayerMask groundMask = 1 << 6;

        public static HazardRespawnMarker Current { get; private set; }

        public bool FacingRight => facingRight;

        public Vector2 SpawnPosition
        {
            get
            {
                RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.down, senseDistance, groundMask);
                Vector2 ground = hit ? hit.point : (Vector2)transform.position;
                return ground + Vector2.up * yOffset;
            }
        }

        private void Awake()
        {
            if (!HasTriggerZone())
                Debug.LogError("트리거 없음", this);
        }

        private void OnDisable()
        {
            if (Current == this)
                Current = null;
        }

        private void OnTriggerEnter2D(Collider2D other) => Capture(other);

        private void OnTriggerStay2D(Collider2D other) => Capture(other);

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Vector2 origin = transform.position;
            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, senseDistance, groundMask);
            Gizmos.color = hit ? Color.green : Color.red;
            Gizmos.DrawLine(origin, hit ? hit.point : origin + Vector2.down * senseDistance);
            Gizmos.DrawWireSphere(SpawnPosition, 0.15f);

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(origin, origin + (facingRight ? Vector2.right : Vector2.left) * .5f);
        }
#endif

        private void Capture(Collider2D other)
        {
            if (Current == this)
                return;

            if (FindPlayer(other) == null)
                return;

            Current = this;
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

        private bool HasTriggerZone()
        {
            foreach (Collider2D zone in GetComponents<Collider2D>())
                if (zone.isTrigger)
                    return true;

            return false;
        }
    }
}
