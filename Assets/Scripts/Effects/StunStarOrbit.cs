using Incision.Interfaces;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Incision
{
    public class StunStarOrbit : MonoBehaviour, IStatusVfx
    {
        [SerializeField] private Transform _target;
        [SerializeField] private Transform[] _stars;

        [SerializeField] private float _radius = 0.5f;
        [SerializeField] private float _height = 0.4f;
        [SerializeField] private float _speed = 180f;
        [SerializeField] private float _swayingSpeed = 1;
        [SerializeField] private float _swayingHeight = 0.1f;

        private float _angle;

        private bool _start = false;

        private void Update()
        {
            if (_target == null || !_start)
                return;

            _angle += _speed * Time.deltaTime;

            for (int i = 0; i < _stars.Length; i++)
            {
                float angle = _angle + i * (360f / _stars.Length);
                float radians = angle * Mathf.Deg2Rad;

                Vector3 offset = new Vector3(
                    Mathf.Cos(radians) * _radius,
                    _height + Mathf.Sin(radians * _swayingSpeed) * _swayingHeight,
                    Mathf.Sin(radians) * _radius
                );

                _stars[i].position = _target.position + offset;
            }
        }

        public void Play(StatusEffect statusEffect) 
        {
            _start = true;
        }

        public void Stop()
        {
            _start = false;
            Destroy(gameObject);
        }
    }
}
