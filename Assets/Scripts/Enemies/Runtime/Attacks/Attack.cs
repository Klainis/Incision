using Incision.Enemies.Components;
using Incision.Enemies.Enums;
using Incision.Enemies.Interfaces;
using Incision.Enemies.Templates;
using UnityEngine;

namespace Incision.Enemies.Runtime.Attacks
{
    public abstract class Attack : IEnemyAttack
    {
        public abstract EnemyAttackKind Kind { get; }
        public AttackTemplate Template { get; }
        public float LastReleaseTime { get; private set; } = float.NegativeInfinity;

        protected Attack(AttackTemplate template) => Template = template;

        public void RecordRelease(float time) => LastReleaseTime = time;

        public virtual bool CanAttack(Vector3 origin, Transform target)
            => target && (target.position - origin).sqrMagnitude <= Template.HitRange * Template.HitRange;

        public virtual void Prepare(EnemyAttacker attacker, Vector3 aimPoint) { }
        public virtual bool CanRelease(EnemyAttacker attacker, Transform target)
            => target && attacker.CanHit(target.position);
        public virtual void Tick(EnemyAttacker attacker, float deltaTime) { }
        public abstract void Release(EnemyAttacker attacker, Transform target);
    }
}
