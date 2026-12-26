using Incision.Enemies.Components;
using Incision.Enemies.Enums;
using Incision.Enemies.Templates;
using UnityEngine;

namespace Incision.Enemies.Runtime.Attacks
{
    public sealed class DashAttack : MeleeAttack
    {
        private readonly DashAttackTemplate _dash;
        private Vector3 _direction;
        private float _remaining;
        private float _speed;
        private float _elapsed;
        private bool _moving;

        public override EnemyAttackKind Kind => EnemyAttackKind.Dash;

        public DashAttack(DashAttackTemplate template) : base(template) => _dash = template;

        public override void Prepare(EnemyAttacker attacker, Vector3 aimPoint)
        {
            base.Prepare(attacker, aimPoint);
            _elapsed = 0f;
            _moving = false;
            var offset = aimPoint - attacker.transform.position;
            offset.y = 0f;
            _direction = offset.normalized;
            float travel = _dash.Distance * _dash.Speed;
            _remaining = Mathf.Max(travel, 0f);
        }

        public bool CanStartDash(EnemyAttacker attacker)
            => !_moving && attacker.Agent.isActiveAndEnabled && attacker.Agent.isOnNavMesh;

        public void StartDash(EnemyAttacker attacker)
        {
            var agent = attacker.Agent;

            if (agent.Raycast(agent.nextPosition + _direction * _remaining, out var hit))
                _remaining = Mathf.Min(_remaining, hit.distance);
            _speed = _remaining / Mathf.Max(0.01f, _dash.Duration);
            _moving = true;
        }

        public override void Tick(EnemyAttacker attacker, float deltaTime)
        {
            if (!_moving) return;
            var agent = attacker.Agent;
            if (!agent.isActiveAndEnabled || !agent.isOnNavMesh) return;

            _elapsed += deltaTime;
            float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.01f, _dash.Duration));
            attacker.View.SetJumpHeight(4f * _dash.JumpHeight * t * (1f - t));
            float step = Mathf.Min(_remaining, _speed * deltaTime);
            if (step > 0f) agent.Move(_direction * step);
            _remaining -= step;
            Release(attacker, attacker.Target);
        }
    }
}
