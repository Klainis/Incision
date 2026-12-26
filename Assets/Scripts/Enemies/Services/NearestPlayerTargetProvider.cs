using Incision.Enemies.Interfaces;
using Incision.Extensions;
using UnityEngine;

namespace Incision.Enemies.Services
{
    public class NearestPlayerTargetProvider : ITargetProvider
    {
        public string LOG_TAG { get; } = "[Nearest Player Target Provider]".AsTag(Color.green);
        
        private readonly Transform _target;

        public NearestPlayerTargetProvider(Transform target)
        {
            _target = target;
        }

        public Transform GetTarget(Transform transform, float range)
        {
            if (!_target || !transform || range < 0f) return null;
            return (transform.position - _target.position).sqrMagnitude <= range * range ? _target : null;
        }
    }
}
