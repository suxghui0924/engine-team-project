using System.Collections.Generic;
using UnityEngine;

namespace WorkFolder.LSO._Scripts.CameraSystem
{
    public sealed class FocusProbe : MonoBehaviour
    {
        [SerializeField] private FollowObject followObject;

        private readonly List<CameraFocusZone> _zones = new();

        private void LateUpdate()
        {
            Transform target = followObject.Target;
            transform.position = target.position;

            CameraFocusZone closestZone = null;
            float closestDistance = float.PositiveInfinity;
            Vector3 targetPosition = target.position;

            for (int i = _zones.Count - 1; i >= 0; i--)
            {
                CameraFocusZone zone = _zones[i];
                if (zone == null || !zone.isActiveAndEnabled)
                {
                    _zones.RemoveAt(i);
                    continue;
                }

                float distance = ((Vector2)(zone.FocusPoint.position - targetPosition)).sqrMagnitude;
                if (distance >= closestDistance)
                    continue;

                closestDistance = distance;
                closestZone = zone;
            }

            if (closestZone == null)
            {
                followObject.ClearFocus();
                return;
            }

            Vector3 focusPosition = closestZone.FocusPoint.position;
            float weight = closestZone.Weight;
            float falloff = closestZone.FalloffDistance;
            if (falloff > 0f)
            {
                float distance = Vector2.Distance(targetPosition, focusPosition);
                weight *= Mathf.Clamp01(1f - distance / falloff);
            }

            followObject.SetFocus(focusPosition, weight);
        }

        private void OnDisable()
        {
            _zones.Clear();
            followObject.ClearFocus();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            CameraFocusZone zone = other.GetComponentInParent<CameraFocusZone>();
            if (zone == null || _zones.Contains(zone))
                return;

            _zones.Add(zone);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            CameraFocusZone zone = other.GetComponentInParent<CameraFocusZone>();
            if (zone == null)
                return;

            _zones.Remove(zone);
        }
    }
}

