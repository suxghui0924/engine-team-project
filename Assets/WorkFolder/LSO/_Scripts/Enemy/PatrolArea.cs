using UnityEngine;

namespace WorkFolder.LSO._Scripts.Enemy
{
    public sealed class PatrolArea : MonoBehaviour
    {
        [SerializeField] private float left;
        [SerializeField] private float right;

        private Vector2 Center => Application.isPlaying ? GetComponent<Enemy>().HomePos : transform.position;
        public float MinX => Center.x - left;
        public float MaxX => Center.x + right;

        private void OnDrawGizmosSelected()
        {
            Vector2 center = Center;
            Vector2 start = new(MinX, center.y);
            Vector2 end = new(MaxX, center.y);
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(start, end);
            Gizmos.DrawLine(start + Vector2.down * 0.2f, start + Vector2.up * 0.2f);
            Gizmos.DrawLine(end + Vector2.down * 0.2f, end + Vector2.up * 0.2f);
        }
    }
}
