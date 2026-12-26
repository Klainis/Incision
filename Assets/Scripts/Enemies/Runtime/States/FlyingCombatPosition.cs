using Incision.Enemies.Components;
using Incision.Enemies.Services;
using Incision.Enemies.Templates;
using UnityEngine;

namespace Incision.Enemies.Runtime.States
{
    internal struct FlyingCombatPosition
    {
        private readonly float _clearance;
        private readonly int _neighbors;
        private float _side;
        private float _retryAt;
        private Vector3 _goal;
        private Vector3 _lastTarget;
        private Vector3 _lastPosition;
        private float _switchAt;
        private bool _repositioning;

        internal FlyingCombatPosition(Enemy enemy, FlyingEnemyAITemplate profile) : this()
        {
            _side = Random.value > 0.5f ? 1f : -1f;
            _neighbors = LayerMask.GetMask("EnemySimple", "EnemyHeavy");
            _clearance = enemy.TryGetComponent(out CapsuleCollider body)
                ? body.radius * Mathf.Max(enemy.Transform.lossyScale.x, enemy.Transform.lossyScale.z)
                : Mathf.Max(0.1f, profile.AvoidanceRadius * 0.5f);
        }

        internal Vector3 Select(Enemy enemy, FlyingEnemyAITemplate profile, Vector3 target,
            bool reposition, bool strafe = false)
        {
            var origin = enemy.Transform.position;
            var radial = Vector3.ProjectOnPlane(origin - target, Vector3.up);
            float distance = radial.magnitude;
            radial = distance > 0.01f ? radial / distance : Vector3.forward;
            float range = enemy.Attacker.MaxRange;
            float minimum = Mathf.Max(profile.MinAltitude, _clearance + 0.1f);
            float height = Mathf.Clamp(profile.FlyingCombatHeight, minimum, Mathf.Max(minimum, profile.MaxAltitude));
            float radius = Mathf.Min(Mathf.Max(profile.StrafeRadius, range * 0.6f),
                Mathf.Sqrt(Mathf.Max(0f, range * range - height * height)) * 0.95f);
            float tolerance = Mathf.Max(0.5f, profile.StopDistance);
            if (!reposition && Mathf.Abs(distance - radius) < tolerance &&
                (origin - target).sqrMagnitude <= range * range)
            {
                _retryAt = 0f;
                var hover = target + radial * distance + Vector3.up * height;
                // Keep a recovered firing lane above cover until descending is safe.
                if (origin.y > hover.y + tolerance &&
                    (Physics.Linecast(hover + Vector3.up * profile.EyeHeight, target,
                        profile.CoverMask, QueryTriggerInteraction.Ignore) ||
                     !EnemyFiringLane.ClearFrom(enemy, hover, target))) return origin;
                return hover;
            }

            if (!strafe && _repositioning == reposition && Time.time < _retryAt &&
                (target - _lastTarget).sqrMagnitude < 1f &&
                (_goal - origin).sqrMagnitude > tolerance * tolerance) return _goal;
            if (strafe || Time.time >= _switchAt)
            {
                if (strafe || (origin - _lastPosition).sqrMagnitude < 0.25f) _side = -_side;
                _switchAt = Time.time + Mathf.Clamp(profile.StrafeSwitchInterval, 0.3f, 2f);
                _lastPosition = origin;
            }

            _retryAt = Time.time + 0.35f;
            _repositioning = reposition;
            _lastTarget = target;
            var side = Vector3.Cross(Vector3.up, radial) * _side;
            float step = Mathf.Max(profile.StrafeRadius, tolerance * 2f);
            var ring = radial * radius;
            var center = target + Vector3.up * height;
            float rise = Mathf.Max(0f, Mathf.Min(step, profile.MaxAltitude - height));
            for (int i = reposition ? 1 : 0; i < 6; i++)
            {
                Vector3 goal = i switch
                {
                    1 => center + (ring + side * step).normalized * radius,
                    2 => center + (ring - side * step).normalized * radius,
                    3 => center + ring + Vector3.up * rise,
                    4 => center + side * radius,
                    5 => center - side * radius,
                    _ => center + ring
                };
                var travel = goal - origin;
                if ((goal - target).sqrMagnitude > range * range ||
                    (reposition && travel.sqrMagnitude <= tolerance * tolerance) ||
                    Physics.Linecast(goal + Vector3.up * profile.EyeHeight, target,
                        profile.CoverMask, QueryTriggerInteraction.Ignore) ||
                    !Clear(origin, travel, profile.CoverMask) ||
                    !EnemyFiringLane.ClearFrom(enemy, goal, target)) continue;
                float spacing = Mathf.Max(_clearance, profile.AvoidanceRadius);
                if (travel.sqrMagnitude > (spacing + _clearance) * (spacing + _clearance) &&
                    Physics.CheckSphere(goal, spacing, _neighbors, QueryTriggerInteraction.Ignore)) continue;
                return _goal = goal;
            }

            // A firing position may be hidden behind a long wall. Follow its edge before trying again.
            if (Physics.SphereCast(origin, _clearance, (center - origin).normalized, out var hit,
                    (center - origin).magnitude, profile.CoverMask, QueryTriggerInteraction.Ignore))
            {
                var tangent = Vector3.Cross(Vector3.up, hit.normal).normalized;
                if (tangent.sqrMagnitude > 0.01f)
                    side = Vector3.Dot(tangent, side) < 0f ? -tangent : tangent;
            }
            else if (distance > radius + tolerance) return _goal = center + ring;
            if (Clear(origin, side * step, profile.CoverMask)) return _goal = origin + side * step;
            if (Clear(origin, -side * step, profile.CoverMask)) return _goal = origin - side * step;
            return _goal = center + ring + Vector3.up * rise;
        }

        private bool Clear(Vector3 origin, Vector3 travel, int mask)
            => travel.sqrMagnitude < 0.001f || !Physics.SphereCast(origin, _clearance, travel.normalized,
                out _, travel.magnitude, mask, QueryTriggerInteraction.Ignore);
    }
}
