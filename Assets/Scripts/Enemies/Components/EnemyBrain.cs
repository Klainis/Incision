using System;
using System.Collections.Generic;
using Incision.Enemies.Enums;
using Incision.Enemies.Interfaces;
using Incision.Enemies.Runtime.States;
using Incision.Enemies.Structs.Events;
using Incision.Enemies.Templates;
using Incision.Interfaces;
using Incision.Enums;
using UnityEngine;
using VContainer;

namespace Incision.Enemies.Components
{
    public class EnemyBrain : MonoBehaviour
    {
        private Enemy _enemy;
        private EnemyHealth _health;
        private EnemyAITemplate _profile;
        private EnemyStateBase _current;
        private StatusEffectController _statusEffectController;
        private readonly Dictionary<Type, EnemyStateBase> _states = new();

        public EnemyAITemplate Profile => _profile;
        [Inject] private IEventBus _eventBus;

        public void Initialize(Enemy enemy, EnemyAITemplate profile, EnemyHealth health, ITargetProvider targetProvider)
        {
            _profile = profile;
            _enemy = enemy;
            _health = health;
            _health.OnDied += _ => ChangeState<EnemyDeadState>();

            _states[typeof(EnemyIdleState)] = new EnemyIdleState(this, enemy, targetProvider);
            _states[typeof(EnemyPatrolState)] = new EnemyPatrolState(this, enemy, targetProvider);
            _states[typeof(EnemyChaseState)] = new EnemyChaseState(this, enemy);
            _states[typeof(EnemyAttackState)] = new EnemyAttackState(this, enemy);
            _states[typeof(EnemyDeadState)] = new EnemyDeadState(this, enemy);

            if (_enemy.Template.Type == EnemyType.Flying &&
                _profile is FlyingEnemyAITemplate { UseStrafe: true } flyingProfile)
            {
                _states[typeof(EnemyStrafeState)] = new EnemyStrafeState(this, enemy, flyingProfile);
            }

            //Status States
            _states[typeof(EnemyStunState)] = new EnemyStunState(this, enemy);
            _statusEffectController = enemy.StatusEffectController;
            _statusEffectController.Initialize(enemy.Template.Immunities);
            _statusEffectController.FlagsChanged += flags =>
            {
                if (_current is EnemyDeadState) return;
                if ((flags & StatusFlags.Stunned) != 0) ChangeState<EnemyStunState>();
                else if (_current is EnemyStunState) ChangeState<EnemyChaseState>();
            };

            ChangeState<EnemyIdleState>();
        }

        private void Update() => _current?.Tick();

        public void ChangeState<T>() where T : EnemyStateBase
        {
            if (_current is EnemyDeadState) return;
            if (!_states.TryGetValue(typeof(T), out var next)) return;
            _current?.Dispose();
            _eventBus.Publish(new OnEnemyStateChanged(_enemy,_current, next));
            _current = next;
            _current.Start();
        }
        
        public bool HasState<T>() where T : EnemyStateBase
        {
            return _states.ContainsKey(typeof(T));
        }
        
        public Transform CurrentTarget { get; private set; }
        public void SetTarget(Transform target) => CurrentTarget = target;

        void OnDrawGizmosSelected()
        {
            if (_current == null)
                return;
            
            switch (_current.GetType().Name)
            {
                case nameof(EnemyIdleState):
                    Gizmos.color = Color.blue;
                    Gizmos.DrawWireSphere(_enemy.transform.position, Profile.PatrolRadius);
                    break;
                case nameof(EnemyPatrolState):
                    Gizmos.color = Color.magenta;
                    Gizmos.DrawWireSphere(_enemy.transform.position, _enemy.Stats.DetectionRadius);
                    break;
                case nameof(EnemyChaseState):
                    Gizmos.color = Color.yellow;
                    Gizmos.DrawWireSphere(_enemy.transform.position, _enemy.Stats.DetectionRadius);
                    break;
                case nameof(EnemyAttackState):
                    Gizmos.color = Color.red;
                    Gizmos.DrawWireSphere(_enemy.transform.position, _enemy.Stats.DetectionRadius);
                    break;
            }
        }
    }
}