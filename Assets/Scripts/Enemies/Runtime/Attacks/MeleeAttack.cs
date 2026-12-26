using Incision.Enemies.Components;
using Incision.Enemies.Enums;
using Incision.Enemies.Structs;
using Incision.Enemies.Templates;
using Incision.Interfaces;
using UnityEngine;

namespace Incision.Enemies.Runtime.Attacks
{
    public class MeleeAttack : Attack
    {
        private readonly Collider[] _contacts = new Collider[4];
        private bool _hit;
        public override EnemyAttackKind Kind => EnemyAttackKind.Melee;

        public MeleeAttack(MeleeAttackTemplate template) : base(template) { }
        protected MeleeAttack(AttackTemplate template) : base(template) { }

        public override bool CanAttack(Vector3 origin, Transform target)
        {
            if (!target) return false;
            var delta = target.position - origin;
            if (Mathf.Abs(delta.y) > Template.HitRange + 1f) return false;
            delta.y = 0f;
            return delta.sqrMagnitude <= Template.HitRange * Template.HitRange;
        }

        public override void Prepare(EnemyAttacker attacker, Vector3 aimPoint) => _hit = false;

        public override void Release(EnemyAttacker attacker, Transform target)
        {
            var box = attacker.Hitbox;
            if (_hit || !box || !target) return;

            // Animation events control when the authored shape can deal damage.
            var pose = box.transform;
            var size = Vector3.Scale(box.size, pose.lossyScale);
            var halfExtents = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) * 0.5f;
            int count = Physics.OverlapBoxNonAlloc(pose.TransformPoint(box.center), halfExtents, _contacts,
                pose.rotation, 1 << target.gameObject.layer, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                if (!_contacts[i].transform.IsChildOf(target) || !attacker.CanHit(target.position) ||
                    !target.TryGetComponent<IDamageable>(out var damageable)) continue;
                _hit = true;
                damageable.TakeDamage(new DamageInfo(Template.Damage, attacker.gameObject, target.gameObject));
                break;
            }
        }
    }
}
