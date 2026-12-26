using Incision.Enemies.Components;
using UnityEngine;

namespace Incision.Enemies.Runtime
{
    public sealed class EnemyImpact
    {
        private const float Clearance = 0.02f;
        private Vector3 _direction;
        private float _remaining;
        private float _speed;

        public void Begin(Enemy enemy, Vector3 direction)
        {
            Stop();
            if (enemy.Motor is StayEnemyMotor) return;

            var profile = enemy.Template.AIProfile;
            float scale = 1f - Mathf.Clamp01(profile.ImpactResistance);
            float distance = profile.KnockbackDistance * scale;
            if (distance <= 0f) return;

            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
                direction = Vector3.ProjectOnPlane(-enemy.Transform.forward, Vector3.up);
            _direction = direction.normalized;
            _remaining = distance;
            _speed = distance / Mathf.Max(0.01f, profile.StaggerDuration * scale);
        }

        public void Tick(Enemy enemy, float deltaTime)
        {
            if (_remaining <= 0f || deltaTime <= 0f) return;
            float step = Mathf.Min(_remaining, _speed * deltaTime);
            _remaining -= step;

            if (enemy.Motor is FlyingEnemyMotor)
            {
                var body = enemy.Rigidbody;
                if (!body || body.isKinematic) { Stop(); return; }
                if (body.SweepTest(_direction, out var hit, step + Clearance, QueryTriggerInteraction.Ignore))
                {
                    step = Mathf.Max(0f, hit.distance - Clearance);
                    Stop();
                }
                if (step > 0f) body.position += _direction * step;
                return;
            }

            var agent = enemy.Agent;
            if (!agent || !agent.isActiveAndEnabled || !agent.isOnNavMesh) { Stop(); return; }
            if (agent.Raycast(agent.nextPosition + _direction * (step + Clearance), out var boundary))
            {
                step = Mathf.Clamp(Vector3.Dot(boundary.position - agent.nextPosition, _direction) - Clearance, 0f, step);
                Stop();
            }
            if (step > 0f) agent.Move(_direction * step);
        }

        public void Stop() => _remaining = 0f;
    }
}
