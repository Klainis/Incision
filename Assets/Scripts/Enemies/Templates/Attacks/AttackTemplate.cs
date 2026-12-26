using Incision.Enemies.Interfaces;
using UnityEngine;

namespace Incision.Enemies.Templates
{
    public abstract class AttackTemplate : ScriptableObject
    {
        [Header("Base")]
        [SerializeField, Min(0f)] protected float _damage = 5f;
        [SerializeField, Min(0f)] protected float _hitRange = 2f;
        [SerializeField, Min(0f)] protected float _onHitRangeMultiplier = 1.15f;
        [SerializeField, Min(0f)] protected float _cooldown = 1f;
        [SerializeField, Range(0f, 3f)] private float startDelay = 0.1f;
        [SerializeField, Range(0f, 3f)] private float endDelay = 0.1f;
        [SerializeField] protected string _animationTrigger = "IsAttacking";
        [SerializeField, Min(0.1f)] private float _animationTimeout = 3f;
        [SerializeField, Tooltip("Higher values take precedence. Equal priorities rotate.")] private int _priority;

        [Header("Telegraph")]
        [SerializeField] private AudioClip _telegraphSound;
        [SerializeField] private GameObject _telegraphVfx;

        public int Priority => _priority;
        public AudioClip TelegraphSound => _telegraphSound;
        public GameObject TelegraphVfx => _telegraphVfx;
        public float Cooldown => _cooldown;
        public float StartDelay => startDelay;
        public float EndDelay => endDelay;
        public float HitRange => _hitRange;
        public float OnHitRangeMultiplier => _onHitRangeMultiplier;
        public float Damage => _damage;
        public string AnimationTrigger => _animationTrigger;
        public float AnimationTimeout => _animationTimeout;

        public abstract IEnemyAttack CreateRuntime();
    }
}


