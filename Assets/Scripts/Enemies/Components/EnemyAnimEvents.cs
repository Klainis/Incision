using UnityEngine;

namespace Incision.Enemies.Components
{
    public class EnemyAnimEvents : MonoBehaviour
    {
        private EnemyAttacker _attacker;

        public void Initialize(EnemyAttacker attacker) => _attacker = attacker;

        public void OnDashStart() => _attacker?.OnDashStart();
        public void OnHit() => _attacker?.OnHit();
    }
}
