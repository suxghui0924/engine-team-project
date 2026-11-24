using DG.Tweening;
using UnityEngine;

namespace WorkFolder.LSO._Scripts.InteractableObject.Lever
{
    public sealed class LeverVisual : MonoBehaviour
    {
        [SerializeField] private Lever lever;
        [SerializeField] private Transform handle;
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private LeverVisualSO data;

        private Tween _tween;
        private bool _started;

        private void OnEnable()
        {
            lever.OnValueChange += Swing;
            if (_started)
                Snap(lever.IsOn);
        }

        private void Start()
        {
            _started = true;
            Snap(lever.IsOn);
        }

        private void OnDisable()
        {
            lever.OnValueChange -= Swing;
            _tween?.Kill(true);
        }

        private void Swing(bool isOn)
        {
            _tween?.Kill();
            body.sprite = isOn ? data.onSprite : data.offSprite;
            _tween = handle.DOLocalRotate(TargetAngle(isOn), data.duration).SetEase(data.ease);
        }

        private void Snap(bool isOn)
        {
            _tween?.Kill();
            body.sprite = isOn ? data.onSprite : data.offSprite;
            handle.localRotation = Quaternion.Euler(TargetAngle(isOn));
        }

        private Vector3 TargetAngle(bool isOn) => new(0f, 0f, isOn ? data.onAngle : data.offAngle);
    }
}
