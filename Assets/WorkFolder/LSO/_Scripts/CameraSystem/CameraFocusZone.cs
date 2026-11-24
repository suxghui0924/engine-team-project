using UnityEngine;

namespace WorkFolder.LSO._Scripts.CameraSystem
{
    public sealed class CameraFocusZone : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float weight = 0.6f;
        [SerializeField] private float falloffDistance;
        [SerializeField] private Transform focusPoint;

        public float Weight => weight;
        public float FalloffDistance => falloffDistance;
        public Transform FocusPoint => focusPoint ? focusPoint : transform;

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Vector3 point = FocusPoint.position;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(point, 0.15f);
            if (falloffDistance > 0f)
                Gizmos.DrawWireSphere(point, falloffDistance);
        }
#endif
    }
}
