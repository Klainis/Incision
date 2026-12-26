using Incision.Enemies.Components;
using Incision.Enemies.Templates;
using UnityEngine;

namespace Incision.Enemies.Runtime
{
    public sealed class EnemyEvasion
    {
        private readonly Collider[] _nearby = new Collider[16];
        private Vector3 _velocity;
        private float _remaining;
        private float _readyAt;
        private float _nextScan;

        public void Stop() => _remaining = 0f;

        public bool Tick(Enemy enemy, MobileEnemyAITemplate settings, Vector3 target, bool canAdvance)
        {
            var agent = enemy.Agent;
            if (!agent || !agent.isActiveAndEnabled || !agent.isOnNavMesh) return false;
            if (_remaining > 0f)
            {
                float step = Mathf.Min(_remaining, Time.deltaTime);
                agent.Move(_velocity * step);
                _remaining -= step;
                return true;
            }

            if (Time.time < _readyAt || Time.time < _nextScan) return false;
            _nextScan = Time.time + 0.05f;
            Vector3 position = enemy.Transform.position;
            int count = Physics.OverlapSphereNonAlloc(position, settings.ScanRadius, _nearby,
                settings.Projectiles, QueryTriggerInteraction.Ignore);
            float earliest = settings.ReactionTime;
            Vector3 dodge = Vector3.zero;
            for (int i = 0; i < count; ++i)
            {
                var body = _nearby[i].attachedRigidbody;
                if (!body) continue;
                var velocity = body.linearVelocity;
                var offset = position + Vector3.up * (agent.height * 0.5f - agent.baseOffset) - body.position;
                float t = Vector3.Dot(offset, velocity) / Mathf.Max(0.001f, velocity.sqrMagnitude);
                if (t <= 0f || t > earliest) continue;
                var miss = offset - velocity * t;
                if (Mathf.Abs(miss.y) > agent.height * 0.5f + settings.Clearance) continue;
                miss.y = 0f;
                float radius = agent.radius + settings.Clearance;
                if (miss.sqrMagnitude > radius * radius) continue;
                var closest = body.position + velocity * t;
                if (Physics.Linecast(body.position, closest, settings.CoverMask, QueryTriggerInteraction.Ignore))
                    continue;

                earliest = t;
                dodge = Vector3.Cross(Vector3.up, velocity).normalized;
                if (dodge.sqrMagnitude < 0.01f) dodge = enemy.Transform.right;
                if (Vector3.Dot(dodge, miss) < 0f) dodge = -dodge;
            }

            if (dodge.sqrMagnitude > 0.01f)
                return TryDash(enemy, settings, dodge * settings.DashDistance) ||
                       TryDash(enemy, settings, -dodge * settings.DashDistance);

            var delta = target - position;
            delta.y = 0f;
            float range = enemy.Attacker.MaxRange;
            if (!canAdvance || range <= 0f || delta.sqrMagnitude <= range * range) return false;
            return TryDash(enemy, settings, delta.normalized *
                Mathf.Min(settings.DashDistance, delta.magnitude - range * 0.7f));
        }

        private bool TryDash(Enemy enemy, MobileEnemyAITemplate settings, Vector3 offset)
        {
            var agent = enemy.Agent;
            var goal = agent.nextPosition + offset;
            if (agent.Raycast(goal, out var hit)) offset = hit.position - agent.nextPosition;
            if (offset.sqrMagnitude < 0.5f) return false;
            enemy.Motor.Stop();
            _remaining = settings.DashDuration;
            _velocity = offset / _remaining;
            _readyAt = Time.time + _remaining + settings.DashCooldown;
            return true;
        }
    }
}
