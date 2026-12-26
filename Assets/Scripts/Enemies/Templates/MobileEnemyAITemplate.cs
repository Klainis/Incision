using UnityEngine;

namespace Incision.Enemies.Templates
{
    [CreateAssetMenu(menuName = "General/Enemy/AI Profile/Mobile", fileName = "Mobile AI Profile")]
    public sealed class MobileEnemyAITemplate : EnemyAITemplate
    {
        [SerializeField, Min(0.1f)] private float _dashDistance = 5f;
        [SerializeField, Min(0.05f)] private float _dashDuration = 0.18f;
        [SerializeField, Min(0f)] private float _dashCooldown = 2f;
        [SerializeField, Min(0.1f)] private float _scanRadius = 14f;
        [SerializeField, Min(0.01f)] private float _reactionTime = 0.35f;
        [SerializeField, Min(0f)] private float _clearance = 0.5f;
        [SerializeField] private LayerMask _projectiles = 1 << 8;

        public float DashDistance => _dashDistance;
        public float DashDuration => Mathf.Max(0.05f, _dashDuration);
        public float DashCooldown => _dashCooldown;
        public float ScanRadius => _scanRadius;
        public float ReactionTime => _reactionTime;
        public float Clearance => _clearance;
        public int Projectiles => _projectiles;
    }
}
