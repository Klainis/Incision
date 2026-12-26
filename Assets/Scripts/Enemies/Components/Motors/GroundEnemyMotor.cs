using Incision.Data;
using Incision.Enemies.Interfaces;
using Incision.Enemies.Services;
using UnityEngine;
using UnityEngine.AI;

namespace Incision.Enemies.Components
{
    public class GroundEnemyMotor : EnemyMotor
    {
        private const float RepathInterval = 0.12f;
        private const float DestinationTolerance = 0.2f;
        private NavMeshAgent _agent;
        private Vector3 _lastDestination;
        private float _nextRepath;
        private bool _hasDestination;
        private NavMeshPath _probe;
        private float _nextProbe;
        private Vector3 _progressOrigin;
        private float _progressDeadline;
        private readonly Vector3[] _rejected = new Vector3[4];
        private readonly float[] _rejectUntil = new float[4];
        private int _nextRejected;
        [SerializeField] private float _stoppingDistance = 1f;

        private INavMeshService _navMesh;
        public override float CurrentSpeed => Velocity.magnitude;
        public override Vector3 Velocity => _agent && _agent.isActiveAndEnabled && _agent.isOnNavMesh
            ? _agent.velocity : Vector3.zero;

        public override bool ReachedDestination => _navMesh != null && _navMesh.ReachedDestination(_agent);

        public override void Initialize(Enemy enemy, Stats stats, INavMeshService navMesh)
        {
            _agent = enemy.Agent;
            _stats = stats;
            _navMesh = navMesh;
            _hasDestination = false;
            _nextProbe = 0f;
            System.Array.Clear(_rejectUntil, 0, _rejectUntil.Length);
            enemy.Rigidbody.isKinematic = true;
            enemy.Rigidbody.interpolation = RigidbodyInterpolation.None;

            _navMesh.Configure(
                _agent,
                speed: stats.MoveSpeed,
                acceleration: stats.Acceleration,
                angularSpeed: stats.TurnSpeed * 60f,
                stoppingDistance: _stoppingDistance);
        }

        internal bool RouteBlocked()
        {
            if (!_hasDestination || !_agent || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh ||
                _agent.isStopped || _agent.pathPending || IsMovementLocked) return false;

            var delta = _agent.nextPosition - _lastDestination;
            delta.y = 0f;
            float tolerance = _agent.stoppingDistance + DestinationTolerance;
            if (delta.sqrMagnitude <= tolerance * tolerance ||
                (_agent.nextPosition - _progressOrigin).sqrMagnitude > 0.09f)
                RecordProgress();
            if (_agent.hasPath && _agent.pathStatus == NavMeshPathStatus.PathComplete &&
                !_agent.isPathStale && Time.time < _progressDeadline) return false;
            if (!_agent.hasPath && delta.sqrMagnitude <= tolerance * tolerance) return false;

            Reject(_lastDestination);
            _hasDestination = false;
            return true;
        }

        private void Reject(Vector3 point)
        {
            _rejected[_nextRejected] = point;
            _rejectUntil[_nextRejected] = Time.time + 1.25f;
            _nextRejected = (_nextRejected + 1) % _rejected.Length;
        }

        private void RecordProgress()
        {
            _progressOrigin = _agent.nextPosition;
            _progressDeadline = Time.time + Mathf.Max(1f, 0.6f / Mathf.Max(0.1f, _agent.speed));
        }

        internal bool TryPosition(Vector3 point, Vector3 sourceOffset, Vector3 target, float range,
            LayerMask cover, out Vector3 projected)
        {
            projected = default;
            if (!_agent || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh) return false;
            if (!NavMeshService.Project(_agent, point, 2f, out projected))
            {
                point.y = _agent.nextPosition.y;
                if (!NavMeshService.Project(_agent, point, 2f, out projected)) return false;
            }
            var error = projected - point;
            error.y = 0f;
            if (error.sqrMagnitude > 1f) return false;
            for (int i = 0; i < _rejected.Length; i++)
                if (Time.time < _rejectUntil[i] && (projected - _rejected[i]).sqrMagnitude < 0.25f)
                    return false;
            var source = projected + sourceOffset;
            if ((source - target).sqrMagnitude > range * range ||
                Physics.Linecast(source, target, cover, QueryTriggerInteraction.Ignore)) return false;
            if (_hasDestination && (_lastDestination - projected).sqrMagnitude <= 0.25f &&
                _agent.hasPath && !_agent.isPathStale && _agent.pathStatus == NavMeshPathStatus.PathComplete)
                return true;
            if (!_agent.Raycast(projected, out _)) return true;

            // Direct routes are cheap. Bound synchronous detour checks per actor.
            if (Time.time < _nextProbe) return false;
            _nextProbe = Time.time + 0.2f;
            _probe ??= new NavMeshPath();
            if (_agent.CalculatePath(projected, _probe) && _probe.status == NavMeshPathStatus.PathComplete)
                return true;
            Reject(projected);
            return false;
        }

        public override bool MoveTo(Vector3 position)
        {
            if (IsMovementLocked || !_agent || !_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
                return false;

            if (_hasDestination && !_agent.isStopped)
            {
                if (_agent.pathPending || Time.time < _nextRepath) return true;
                var displacement = _lastDestination - position;
                var remaining = transform.position - position;
                displacement.y = remaining.y = 0f;
                if (displacement.sqrMagnitude <= DestinationTolerance * DestinationTolerance &&
                    !_agent.isPathStale && ((_agent.hasPath && _agent.pathStatus == NavMeshPathStatus.PathComplete) || remaining.sqrMagnitude <=
                        (_stoppingDistance + 0.1f) * (_stoppingDistance + 0.1f))) return true;
            }

            if (!_navMesh.MoveTo(_agent, position)) return false;
            if (!_hasDestination) RecordProgress();
            _hasDestination = true;
            _lastDestination = position;
            _nextRepath = Time.time + RepathInterval;
            return true;
        }

        public override void Stop()
        {
            _hasDestination = false;
            _navMesh?.Stop(_agent);
        }

        public override bool Warp(Vector3 position)
        {
            _hasDestination = false;
            return _navMesh.Warp(_agent, position);
        }

        public override void FaceTarget(Vector3 worldPosition)
        {
            if (!IsMovementLocked) _navMesh.FaceTarget(transform, worldPosition, _stats.TurnSpeed);
        }
    }
}
