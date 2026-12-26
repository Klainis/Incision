using Incision.Enemies.Components;
using Incision.Enemies.Enums;
using Incision.Enemies.Templates;
using UnityEngine;

namespace Incision.Enemies.Interfaces
{
    public interface IEnemyAttack
    {
        EnemyAttackKind Kind { get; }
        AttackTemplate Template { get; }
        float LastReleaseTime { get; }
        void RecordRelease(float time);
        bool CanAttack(Vector3 origin, Transform target);
        void Prepare(EnemyAttacker attacker, Vector3 aimPoint);
        bool CanRelease(EnemyAttacker attacker, Transform target);
        void Tick(EnemyAttacker attacker, float deltaTime);
        void Release(EnemyAttacker attacker, Transform target);
    }
}
