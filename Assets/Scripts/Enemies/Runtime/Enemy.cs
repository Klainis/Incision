using Incision.Data;
using Incision.Enemies.Interfaces;
using Incision.Enemies.Templates;
using Incision.Interfaces;
using UnityEngine;
using UnityEngine.AI;
using VContainer;

namespace Incision.Enemies.Components
{
    [RequireComponent(typeof(EnemyHealth), typeof(EnemyMotor), typeof(EnemyBrain))]
    public class Enemy : MonoBehaviour, ICreature
    {
        public string Name { get; private set; }
        public Transform Transform { get; private set; }
        
        [SerializeField] private EnemyHealth _health;
        [SerializeField] private EnemyMotor _motor;
        [SerializeField] private EnemyBrain _brain;
        [SerializeField] private EnemyAttacker _attacker;
        [SerializeField] private EnemyView _view;
        [SerializeField] private NavMeshAgent _navMeshAgent;
        [SerializeField] private Animator _animator;
        [SerializeField] private EnemyAnimEvents _animEvents;
        [SerializeField] private EnemyEffector _effector;
        [SerializeField] private Rigidbody _rigidbody;
        [SerializeField] private StatusEffectController _statusEffectController;
        
        [Inject] private ITargetProvider _targetProvider;
        [Inject] private INavMeshService _navMesh;
        [Inject] private IEventBus _eventBus;

        private EnemyTemplate template;
        private Stats stats;

        public EnemyTemplate Template => template;
        public EnemyView View => _view;
        public EnemyMotor Motor => _motor;
        public Rigidbody Rigidbody => _rigidbody;
        public EnemyAttacker Attacker => _attacker;
        public NavMeshAgent Agent => _navMeshAgent;
        public EnemyAnimEvents AnimationEvents => _animEvents;
        public Stats Stats => stats;
        public StatusEffectController StatusEffectController => _statusEffectController;

        public void Initialize(EnemyTemplate tpl)
        {
            template = tpl;
            stats = template.Stats.CreateRuntime();
            
            Name = gameObject.name;
            Transform = transform;

            _health.Initialize(stats);

            _effector.Initialize(_health);
            
            _rigidbody.mass = stats.Mass;

            _motor.Initialize(this, stats, _navMesh);
            _brain.Initialize(this, template.AIProfile, _health, _targetProvider);
            
            if (_attacker == null)
            {
                _attacker = gameObject.AddComponent<EnemyAttacker>();
            }
            _attacker.Initialize(this, template.Attacks);

            if (_view == null)
            {
                _view = gameObject.AddComponent<EnemyView>();
            }
            _view.Initialize(_motor, _animator);
        }
    }
}
