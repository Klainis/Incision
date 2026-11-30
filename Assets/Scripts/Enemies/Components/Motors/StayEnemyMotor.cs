using Incision.Data;
using Incision.Enemies.Interfaces;
using UnityEngine;
using UnityEngine.AI;

namespace Incision.Enemies.Components
{
    public class StayEnemyMotor : EnemyMotor
    {
        private float _initialYRotation;

        public override float CurrentSpeed => 0f;
        public override Vector3 Velocity => Vector3.zero;

        public override bool ReachedDestination => false;

        public override void Initialize(Enemy enemy, Stats stats, INavMeshService navMesh)
        {
            _stats = stats;

            _initialYRotation = transform.rotation.y;
        }

        public override bool MoveTo(Vector3 position) => false;

        public override void Stop() { }

        public override bool Warp(Vector3 position) => false;

        public override void FaceTarget(Vector3 target)
        {
            var dir = target - transform.position;
            dir.y = _initialYRotation;
            if (dir.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.LookRotation(dir);
        }
    }
}
