using System.Collections;
using UnityEngine;

namespace Incision
{
    public class GroundSlamShockwave : MonoBehaviour
    {
        [SerializeField] private float _duration = 0.3f;
        [SerializeField] private float _maxRadius = 4f;
        [SerializeField] private float _targetAlpha = 0.1f;
        [SerializeField] private float _initialAlpha = 0.9f;
        [SerializeField] private MeshRenderer _renderer;

        private MaterialPropertyBlock _properties;
        private static readonly int ColorID = Shader.PropertyToID("_BaseColor");

        private void Awake()
        {
            _properties = new MaterialPropertyBlock();
            Play();
        }

        public void Play()
        {
            StartCoroutine(Animate());
        }

        private IEnumerator Animate()
        {
            float timer = 0f;

            while (timer < _duration)
            {
                timer += Time.deltaTime;

                float t = Mathf.Clamp01(timer / _duration);
                float radius = Mathf.Lerp(0.1f, _maxRadius, t);
                float alpha = Mathf.Lerp(_initialAlpha, _targetAlpha, t);

                transform.localScale = Vector3.one * radius * 2f;

                _renderer.GetPropertyBlock(_properties);
                _properties.SetColor(ColorID, new Color(1f, 1f, 1f, alpha));
                _renderer.SetPropertyBlock(_properties);

                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
