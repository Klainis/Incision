using UnityEngine;

namespace Incision.Enemies.Templates
{
    [CreateAssetMenu(menuName = "General/Enemy/AI Profile/Ground", fileName = "Ground AI Profile")]
    public class EnemyAITemplate : ScriptableObject
    {
        [SerializeField, Min(0f)] private float _idleTime = 2f;
        [SerializeField, Min(0f)] private float _patrolRadius = 5f;
        [SerializeField, Min(0.03f)] private float _decisionInterval = 0.12f;
        [SerializeField, Min(0f)] private float _alertTime = 0.15f;
        [SerializeField] private float _eyeHeight = 1.4f;
        [SerializeField] private LayerMask _coverMask = (1 << 0) | (1 << 10);
        [SerializeField, Min(0.1f)] private float _slotRadius = 2.5f;
        [SerializeField, Min(0f)] private float _repositionTime = 0.65f;
        [SerializeField] private bool _logTransitions;
        [Header("Presentation")]
        [SerializeField, Min(0f)] private float _spawnDuration = 0.25f;
        [SerializeField, Min(0f)] private float _deathDuration = 0.35f;
        [Header("Impact")]
        [SerializeField, Min(0f)] private float _staggerThreshold = 25f;
        [SerializeField, Min(0f)] private float _staggerDuration = 0.3f;
        [SerializeField, Min(0f)] private float _knockbackDistance = 3f;
        [SerializeField, Range(0f, 1f)] private float _impactResistance;

        public float IdleTime => _idleTime;
        public float PatrolRadius => _patrolRadius;
        public float DecisionInterval => Mathf.Max(0.03f, _decisionInterval);
        public float AlertTime => _alertTime;
        public float EyeHeight => _eyeHeight;
        public int CoverMask => _coverMask;
        public float SlotRadius => _slotRadius;
        public float RepositionTime => _repositionTime;
        public bool LogTransitions => _logTransitions;
        public float SpawnDuration => _spawnDuration;
        public float DeathDuration => _deathDuration;
        public float StaggerThreshold => _staggerThreshold;
        public float StaggerDuration => _staggerDuration;
        public float KnockbackDistance => _knockbackDistance;
        public float ImpactResistance => Mathf.Clamp01(_impactResistance);
    }
}
