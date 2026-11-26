using UnityEngine;

namespace WorkFolder.SUH._Scripts.ForestSunset
{
    public sealed class ParallaxLayer : MonoBehaviour
    {
        // 카메라 이동 대비 화면상 이동 비율. 하늘 0, 먼 능선 0.1, 가까운 능선 0.25, 중경 0.5, 타일 1, 전경 1.2
        [SerializeField] private Transform _cameraTarget;
        [SerializeField, Range(0f, 2f)] private float _factor = .5f;
        [SerializeField, Range(0f, 2f)] private float _verticalFactor = .5f;
        // 0보다 크면 이 폭(유닛)마다 반복되는 Tiled 스프라이트로 보고 카메라를 따라 끝없이 이어 붙인다
        [SerializeField, Min(0f)] private float _loopWidth;

        private Vector3 _origin;
        private Vector3 _cameraOrigin;

        private void Start()
        {
            _origin = transform.position;
            _cameraOrigin = _cameraTarget.position;
        }

        private void LateUpdate()
        {
            Vector3 cameraPosition = _cameraTarget.position;
            Vector3 delta = cameraPosition - _cameraOrigin;
            Vector3 position = _origin;
            position.x += delta.x * (1f - _factor);
            position.y += delta.y * (1f - _verticalFactor);
            if (_loopWidth > 0f)
                position.x = cameraPosition.x + Mathf.Repeat(position.x - cameraPosition.x + _loopWidth * .5f, _loopWidth) - _loopWidth * .5f;
            transform.position = position;
        }
    }
}
