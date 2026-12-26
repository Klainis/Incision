using Incision.Data;
using Incision.Enemies.Interfaces;
using UnityEngine;

namespace Incision.Enemies.Components
{
    public class StayEnemyMotor : EnemyMotor
    {
        public override float CurrentSpeed => 0f;
        public override Vector3 Velocity => Vector3.zero;

        public override bool ReachedDestination => true;

        public override void Initialize(Enemy enemy, Stats stats, INavMeshService navMesh)
        {
            _stats = stats;

            enemy.Rigidbody.isKinematic = true;
        }

        public override bool MoveTo(Vector3 position) => false;

        public override void Stop() { }

        public override bool Warp(Vector3 position) => false;

        public override void FaceTarget(Vector3 target)
        {
            if (IsMovementLocked) return;
            var dir = target - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.LookRotation(dir);
        }
    }
}
