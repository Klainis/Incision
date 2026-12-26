using Incision.Enemies.Interfaces;
using Incision.Enemies.Runtime.Attacks;
using UnityEngine;

namespace Incision.Enemies.Templates
{
    [CreateAssetMenu(menuName = "General/Enemy/Attacks/Area", fileName = "AreaTemplate")]
    public sealed class AreaAttackTemplate : AttackTemplate
    {
        public override IEnemyAttack CreateRuntime() => new AreaAttack(this);
    }
}
