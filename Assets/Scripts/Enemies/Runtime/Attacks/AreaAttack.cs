using Incision.Enemies.Components;
using Incision.Enemies.Enums;
using Incision.Enemies.Structs;
using Incision.Enemies.Templates;
using Incision.Interfaces;
using UnityEngine;

namespace Incision.Enemies.Runtime.Attacks
{
    public sealed class AreaAttack : Attack
    {
        private readonly Collider[] _contacts = new Collider[8];

        public override EnemyAttackKind Kind => EnemyAttackKind.Area;

        public AreaAttack(AreaAttackTemplate template) : base(template) { }

        public override void Release(EnemyAttacker attacker, Transform target)
        {
            var sphere = attacker.AreaHitbox;
            if (!sphere || !target || !target.TryGetComponent<IDamageable>(out var damageable)) return;

            var scale = sphere.transform.lossyScale;
            float radius = sphere.radius * Mathf.Max(Mathf.Abs(scale.x), Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            int count = Physics.OverlapSphereNonAlloc(attacker.Origin, radius, _contacts,
                1 << target.gameObject.layer, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!_contacts[i].transform.IsChildOf(target)) continue;
                damageable.TakeDamage(new DamageInfo(Template.Damage, attacker.gameObject, target.gameObject));
                return;
            }
        }
    }
}
