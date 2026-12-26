using UnityEngine;

namespace Incision.Enemies.Components
{
    public sealed class EnemySupportAnimEvents : MonoBehaviour
    {
        [SerializeField] private EnemySupport _support;

        public void OnBarrierCast()
        {
            if (_support) _support.OnBarrierCast();
        }
    }
}
