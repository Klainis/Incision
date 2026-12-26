using Incision.Data;
using Incision.Enemies.Interfaces;
using Incision.Enemies.Templates;
using Incision.Extensions;
using Incision.Interfaces;
using Incision.Structs.Events;
using UnityEngine;
using VContainer;

namespace Incision.Enemies.Components
{
    public class FlyingEnemyMotor : EnemyMotor, ITaggable
    {
        private const float ProbeInterval = 0.1f;
        private readonly Collider[] _neighbors = new Collider[8];
        private Rigidbody _rb;
        private FlyingEnemyAITemplate _settings;
        private IEventBus _eventBus;
        private Vector3 _destination;
        private Vector3 _separation;
        private Vector3 _detour;
        private bool _hasDestination;
        private float _hoverPhase;
        private float _currentBank;
        private float _targetYaw;
        private float _groundHeight;
        private float _nextProbe;
        private float _bodyRadius;
        private int _wallMask;
        private int _groundMask;
        private int _neighborMask;
        private int _side;

        public string LOG_TAG => "[Flying Enemy Motor]".AsTag(Color.red);
        public override float CurrentSpeed => Velocity.magnitude;
        public override Vector3 Velocity => _rb ? _rb.linearVelocity : Vector3.zero;
        public override bool ReachedDestination => !_hasDestination ||
            (ClampedDestination() - _rb.position).sqrMagnitude <= _settings.StopDistance * _settings.StopDistance;

        [Inject]
        private void Construct(IEventBus eventBus) => _eventBus = eventBus;

        public override void Initialize(Enemy enemy, Stats stats, INavMeshService navMesh)
        {
            _rb = enemy.Rigidbody;
            _stats = stats;
            _settings = enemy.Template.AIProfile as FlyingEnemyAITemplate;
            if (!_settings || !_rb)
            {
                _eventBus.Publish(new Log(LOG_TAG, $"{name} requires a flying AI profile and Rigidbody."));
                return;
            }

            _rb.isKinematic = false;
            _rb.useGravity = false;
            _neighborMask = LayerMask.GetMask("EnemySimple", "EnemyHeavy");
            int ignored = _neighborMask | LayerMask.GetMask("Player", "PlayerModel", "CardProjectile", "EnemyProjectile");
            _wallMask = (_settings.ObstacleMask.value | _settings.GroundMask.value) & ~ignored;
            _groundMask = _settings.GroundMask.value & ~ignored;
            _bodyRadius = TryGetComponent(out CapsuleCollider body)
                ? body.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z)
                : Mathf.Max(0.1f, _settings.AvoidanceRadius * 0.5f);

            int phase = (GetHashCode() ^ (GetHashCode() >> 5)) & 31;
            _side = (phase & 1) == 0 ? 1 : -1;
            _nextProbe = Time.fixedTime + ProbeInterval * (phase / 32f);
            _targetYaw = transform.eulerAngles.y;
            Warp(_rb.position);
        }

        public override bool MoveTo(Vector3 position)
        {
            if (IsMovementLocked || !_settings || !_rb) return false;
            _destination = position;
            _hasDestination = true;
            return true;
        }

        public override void Stop()
        {
            _hasDestination = false;
            _detour = _separation = Vector3.zero;
            if (_rb && !_rb.isKinematic) _rb.linearVelocity = Vector3.zero;
        }

        public override bool Warp(Vector3 position)
        {
            if (!_rb || !_settings) return false;
            Stop();
            SampleGround(position);
            position.y = ClampAltitude(position.y);
            _rb.position = position;
            return true;
        }

        public override void FaceTarget(Vector3 target)
        {
            if (IsMovementLocked || !_rb) return;
            var direction = target - _rb.position;
            if (direction.x * direction.x + direction.z * direction.z < 0.0001f) return;
            _targetYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        }

        public override void FixedTick()
        {
            if (IsMovementLocked || !_settings || !_rb || _rb.isKinematic) return;
            float dt = Time.fixedDeltaTime;
            if (_hasDestination)
            {
                var position = _rb.position;
                bool probe = Time.fixedTime >= _nextProbe;
                if (probe)
                {
                    // Retain the agent's probe phase even after a long stop or stun.
                    _nextProbe += (1f + Mathf.Floor((Time.fixedTime - _nextProbe) / ProbeInterval)) * ProbeInterval;
                    SampleGround(position);
                    _separation = GetSeparation(position);
                }

                var offset = ClampedDestination() - position;
                float distance = offset.magnitude;
                bool hovering = distance <= _settings.StopDistance;
                var direction = hovering ? Vector3.zero : offset / Mathf.Max(distance, 0.001f);
                direction = Vector3.ClampMagnitude(direction + _separation * _settings.AvoidanceStrength, 1f);
                if (probe) _detour = GetDetour(position, direction, distance);

                float speed = Mathf.Clamp01(distance / Mathf.Max(0.01f, _settings.ArriveSlowdownRadius));
                var desired = _detour.sqrMagnitude > 0f ? _detour : direction * Mathf.Max(speed, _separation.magnitude);
                var velocity = Vector3.MoveTowards(_rb.linearVelocity, desired * Stats.MoveSpeed, Stats.Acceleration * dt);
                if (hovering && desired.sqrMagnitude < 0.0001f)
                {
                    _hoverPhase += dt * _settings.HoverFrequency * Mathf.PI * 2f;
                    velocity.y = Mathf.Sin(_hoverPhase) * _settings.HoverAmplitude;
                }

                float nextY = position.y + velocity.y * dt;
                velocity.y = Mathf.Clamp((ClampAltitude(nextY) - position.y) / dt, -Stats.MoveSpeed, Stats.MoveSpeed);
                _rb.linearVelocity = velocity;
            }

            float lateralSpeed = Vector3.Dot(_rb.linearVelocity, transform.right);
            float bank = -Mathf.Clamp(lateralSpeed / Mathf.Max(0.01f, Stats.MoveSpeed), -1f, 1f) * _settings.MaxBankAngle;
            _currentBank = Mathf.Lerp(_currentBank, bank, _settings.BankSmoothing * dt);
            var rotation = Quaternion.Euler(0f, _targetYaw, _currentBank);
            _rb.MoveRotation(Quaternion.RotateTowards(_rb.rotation, rotation, Stats.TurnSpeed * 60f * dt));
        }

        private Vector3 GetSeparation(Vector3 position)
        {
            float radius = _settings.AvoidanceRadius;
            if (radius <= 0f) return Vector3.zero;
            int count = Physics.OverlapSphereNonAlloc(position, radius, _neighbors, _neighborMask, QueryTriggerInteraction.Ignore);
            var sum = Vector3.zero;
            for (int i = 0; i < count; i++)
            {
                var neighbor = _neighbors[i].attachedRigidbody;
                _neighbors[i] = null;
                if (!neighbor || neighbor == _rb || neighbor.isKinematic) continue;
                var offset = position - neighbor.position;
                float distance = offset.magnitude;
                if (distance >= radius) continue;
                sum += distance > 0.001f ? offset * ((radius - distance) / (radius * distance)) : transform.right * _side;
            }
            return Vector3.ClampMagnitude(sum, 1f);
        }

        private Vector3 GetDetour(Vector3 position, Vector3 direction, float distance)
        {
            if (direction.sqrMagnitude < 0.0001f) return Vector3.zero;
            float lookAhead = Mathf.Max(_settings.AvoidanceLookAhead, Stats.MoveSpeed * ProbeInterval +
                Stats.MoveSpeed * Stats.MoveSpeed / (2f * Mathf.Max(1f, Stats.Acceleration)));
            lookAhead = Mathf.Min(lookAhead, Mathf.Max(_bodyRadius, distance));
            if (!Blocked(position, direction, lookAhead, out var hit)) return Vector3.zero;

            // Keep the same side along a wall instead of turning back towards the blocked target.
            var tangent = Vector3.Cross(Vector3.up, hit.normal).normalized;
            if (tangent.sqrMagnitude < 0.001f) tangent = transform.right;
            if (_detour.sqrMagnitude < 0.001f && Mathf.Abs(Vector3.Dot(tangent, direction)) > 0.1f)
                _side = Vector3.Dot(tangent, direction) > 0f ? 1 : -1;

            var lateral = tangent * _side + hit.normal * 0.2f;
            if (!Blocked(position, lateral, lookAhead, out _)) return lateral.normalized;
            if (position.y + lookAhead < _groundHeight + _settings.MaxAltitude &&
                !Blocked(position, Vector3.up, lookAhead, out _)) return Vector3.up;
            _side = -_side;
            return (tangent * _side + hit.normal * 0.2f).normalized;
        }

        private bool Blocked(Vector3 origin, Vector3 direction, float distance, out RaycastHit hit)
            => Physics.SphereCast(origin, _bodyRadius, direction, out hit, distance, _wallMask, QueryTriggerInteraction.Ignore);

        private Vector3 ClampedDestination()
            => new(_destination.x, ClampAltitude(_destination.y), _destination.z);

        private float ClampAltitude(float y)
        {
            float minimum = Mathf.Max(_settings.MinAltitude, _bodyRadius + 0.1f);
            return Mathf.Clamp(y, _groundHeight + minimum, _groundHeight + Mathf.Max(minimum, _settings.MaxAltitude));
        }

        private void SampleGround(Vector3 position)
        {
            if (Physics.Raycast(position + Vector3.up * 0.1f, Vector3.down, out var hit, 200f,
                _groundMask, QueryTriggerInteraction.Ignore))
                _groundHeight = hit.point.y;
        }
    }
}
