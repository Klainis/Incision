using DG.Tweening;
using UnityEngine;

namespace Incision
{
    public class CameraShake : MonoBehaviour
    {
        [SerializeField] private float _duration = 0.12f;
        [SerializeField] private float _strength = 0.05f;
        [SerializeField] private int _vibrato = 15;

        private Transform _cameraTransform;

        private Tween _shakeTween;

        public void Initialize(Camera camera)
        {
            _cameraTransform = camera.transform;
        }

        public void Shake()
        {
            _shakeTween?.Kill();

            _shakeTween = _cameraTransform.DOShakeRotation(
                _duration,
                _strength,
                _vibrato,
                90,
                true,
                ShakeRandomnessMode.Harmonic
            );
        }

        private void OnDestroy()
        {
            _shakeTween?.Kill();
        }
    }
}
