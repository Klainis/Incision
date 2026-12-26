using Incision.Enemies.Components;
using Incision.Enemies.Services;
using UnityEngine;
using UnityEngine.AI;

namespace Incision.Enemies.Runtime.States
{
    public sealed class EnemyTakeCenterState : EnemyStateBase
    {
        private const float RetryDelay = 0.35f;
        private const int MaxAttempts = 3;
        private Vector3 _center;
        private NavMeshPath _probe;
        private int _attempts;
        private float _retryAt;
        private float _deadline;
        private bool _moving;
        public bool Completed { get; private set; }

        public EnemyTakeCenterState(EnemyBrain brain, Enemy enemy) : base(brain, enemy) { }

        public void Reset()
        {
            Completed = false;
            _attempts = 0;
            _retryAt = 0f;
        }

        public override void Start()
        {
            if (Time.time >= _retryAt) TryMove();
        }

        private void TryMove()
        {
            var agent = Enemy.Agent;
            if (!agent || !agent.isActiveAndEnabled || !agent.isOnNavMesh ||
                !TryDestination(agent) || !Enemy.Motor.MoveTo(_center))
            {
                Retry();
                return;
            }
            _moving = true;
            _deadline = Time.time + 5f + 3f * Vector3.Distance(agent.nextPosition, _center) /
                Mathf.Max(0.1f, agent.speed);
            Enemy.View.SetSwitch("IsRunning", true);
        }

        private bool TryDestination(NavMeshAgent agent)
        {
            var center = Enemy.ArenaCenter;
            if (_attempts < MaxAttempts - 1)
                return NavMeshService.Project(agent, center, 8f, out _center);

            // Only pay for detour checks after two failed approaches to the marked center.
            var rejected = _center;
            float best = float.PositiveInfinity;
            float radius = Mathf.Max(2f, agent.stoppingDistance + agent.radius);
            for (int i = 0; i < 4; i++)
            {
                var axis = i < 2 ? Vector3.forward : Vector3.right;
                var point = center + axis * (i % 2 == 0 ? radius : -radius);
                if (!NavMeshService.Project(agent, point, radius, out var candidate)) continue;
                float distance = (candidate - center).sqrMagnitude;
                if (distance >= best || (candidate - rejected).sqrMagnitude < 0.25f) continue;
                if (agent.Raycast(candidate, out _))
                {
                    _probe ??= new NavMeshPath();
                    if (!agent.CalculatePath(candidate, _probe) || _probe.status != NavMeshPathStatus.PathComplete)
                        continue;
                }
                best = distance;
                _center = candidate;
            }
            return best < float.PositiveInfinity;
        }

        public override void Tick()
        {
            var agent = Enemy.Agent;
            if (!Brain.HasTarget)
            {
                Brain.Resume();
                return;
            }
            if (!_moving)
            {
                if (Time.time >= _retryAt) TryMove();
                return;
            }
            if (!agent || !agent.isActiveAndEnabled || !agent.isOnNavMesh || Time.time >= _deadline ||
                (!agent.pathPending && (agent.pathStatus != NavMeshPathStatus.PathComplete ||
                 Enemy.Motor is GroundEnemyMotor ground && ground.RouteBlocked())))
            {
                Retry();
                return;
            }
            if (Enemy.Motor.ReachedDestination)
            {
                Finish();
                return;
            }
            Enemy.Motor.FaceTarget(agent.pathPending ? _center : agent.steeringTarget);
        }

        private void Retry()
        {
            if (++_attempts >= MaxAttempts)
            {
                Finish();
                return;
            }
            Stop();
            _retryAt = Time.time + RetryDelay;
        }

        private void Finish()
        {
            Completed = true;
            Brain.Resume();
        }

        public override void Dispose() => Stop();

        private void Stop()
        {
            _moving = false;
            Enemy.Motor.Stop();
            Enemy.View.SetSwitch("IsRunning", false);
        }
    }
}
