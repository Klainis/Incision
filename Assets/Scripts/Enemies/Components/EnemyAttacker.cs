using System.Collections.Generic;
using Incision.Enemies.Enums;
using Incision.Enemies.Interfaces;
using Incision.Enemies.Runtime.Attacks;
using Incision.Enemies.Templates;
using Incision.Extensions;
using Incision.Interfaces;
using Incision.Structs.Events;
using UnityEngine;
using UnityEngine.AI;
using VContainer;

namespace Incision.Enemies.Components
{
    public class EnemyAttacker : MonoBehaviour, ITaggable
    {
        [SerializeField] private Transform attackPoint;
        [SerializeField] private BoxCollider _hitbox;
        [SerializeField] private SphereCollider _areaHitbox;
        [SerializeField] private AudioSource _telegraphAudio;

        private readonly List<IEnemyAttack> _attacks = new();
        private Enemy _enemy;
        private EnemyBrain _brain;
        private IEventBus _eventBus;
        private EffectFactory _effects;
        private GameObject _telegraphVfx;
        private IEnemyAttack _selected;
        private IEnemyAttack _active;
        private Transform _target;
        private Vector3 _aimPoint;
        private float _elapsed;
        private bool _animationStarted;
        private bool _reportedFailure;

        public string LOG_TAG { get; } = "[Enemy Attacker]".AsTag(Color.red);
        public float MaxRange { get; private set; }
        public Vector3 Origin => GetOrigin(_active);
        public bool HasReleased { get; private set; }
        public bool IsComplete { get; private set; }
        public float RecoveryDuration { get; private set; }
        internal BoxCollider Hitbox => _hitbox;
        internal SphereCollider AreaHitbox => _areaHitbox;
        internal int ProjectileCount => _brain.ProjectileCount;
        internal float ProjectileSpacing => _brain.ProjectileSpacing;
        internal Transform Target => _target;
        internal EnemyView View => _enemy.View;
        internal NavMeshAgent Agent => _enemy.Agent;
        internal ProjectileFactory Projectiles { get; private set; }

        [Inject]
        private void Construct(ProjectileFactory projectiles, IEventBus eventBus, EffectFactory effects)
        {
            Projectiles = projectiles;
            _eventBus = eventBus;
            _effects = effects;
        }

        public void Initialize(Enemy enemy, IReadOnlyList<AttackTemplate> attackTemplates)
        {
            CancelAttack();
            _enemy = enemy;
            _brain = enemy.GetComponent<EnemyBrain>();
            _attacks.Clear();
            MaxRange = 0f;
            _reportedFailure = false;
            if (attackTemplates == null || attackTemplates.Count == 0) return;
            if (!enemy.AnimationEvents || !attackPoint || !_brain)
            {
                ReportFailure("Missing animation events, attack point or brain.");
                return;
            }

            enemy.AnimationEvents.Initialize(this);
            for (int i = 0; i < attackTemplates.Count; i++)
            {
                var template = attackTemplates[i];
                if (!template) continue;
                var attack = template.CreateRuntime();
                if ((attack is MeleeAttack && !_hitbox) || (attack is DashAttack && !Agent) ||
                    (attack is AreaAttack && (!_areaHitbox || _areaHitbox.enabled)) ||
                    (attack is RangedAttack && Projectiles == null))
                {
                    ReportFailure($"Missing dependency for {template.name}.");
                    continue;
                }

                _attacks.Add(attack);
                MaxRange = Mathf.Max(MaxRange, template.HitRange);
            }
        }

        public bool TrySelect(Transform target, out EnemyAttackKind kind)
        {
            kind = default;
            if (_active != null || !target) return false;

            Vector3 position = transform.position;
            // Keep the queued attack while it is eligible, even if a different cooldown expires.
            if (_selected == null || !_selected.CanAttack(position, target))
            {
                _selected = null;
                float now = Time.time;
                foreach (var attack in _attacks)
                {
                    if (now < attack.LastReleaseTime + attack.Template.Cooldown || !attack.CanAttack(position, target))
                        continue;
                    if (_selected == null || attack.Template.Priority > _selected.Template.Priority ||
                        (attack.Template.Priority == _selected.Template.Priority && attack.LastReleaseTime < _selected.LastReleaseTime))
                        _selected = attack;
                }
            }

            if (_selected == null) return false;
            kind = _selected.Kind;
            return true;
        }

        public void ClearSelection() => _selected = null;

        private Vector3 GetOrigin(IEnemyAttack attack)
        {
            if (attack is AreaAttack && _areaHitbox)
                return _areaHitbox.transform.TransformPoint(_areaHitbox.center);
            return attackPoint ? attackPoint.position : transform.position;
        }

        public bool HasClearShot(Transform target)
        {
            if (!target || !_brain || !attackPoint) return false;
            var origin = GetOrigin(_selected ?? _active);
            var heading = target.position - transform.position;
            heading.y = 0f;
            if (heading.sqrMagnitude > 0.0001f)
            {
                var localOffset = Quaternion.Inverse(transform.rotation) * (origin - transform.position);
                origin = transform.position + Quaternion.LookRotation(heading) * localOffset;
            }
            return _brain.ClearShot(origin, target.position);
        }

        public bool BeginTelegraph(Transform target, Vector3 aimPoint)
        {
            if (_active != null || _selected == null || !_selected.CanAttack(transform.position, target))
                return false;

            _active = _selected;
            _selected = null;
            _target = target;
            _aimPoint = aimPoint;
            _elapsed = 0f;
            _animationStarted = false;
            HasReleased = false;
            IsComplete = false;
            RecoveryDuration = Mathf.Max(0.1f, _active.Template.EndDelay);

            _enemy.Motor.Stop();
            _enemy.Motor.FaceTarget(aimPoint);
            var heading = aimPoint - transform.position;
            heading.y = 0f;
            if (heading.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(heading);

            _active.Prepare(this, aimPoint);
            var template = _active.Template;
            if (template.StartDelay <= 0f && !StartAnimation())
            {
                CancelAttack();
                return false;
            }
            if (_telegraphAudio)
            {
                if (template.TelegraphSound) _telegraphAudio.PlayOneShot(template.TelegraphSound);
                else if (_telegraphAudio.clip) _telegraphAudio.Play();
            }
            if (template.TelegraphVfx)
            {
                _telegraphVfx = _effects.CreateVfx(template.TelegraphVfx, Origin, attackPoint.rotation, attackPoint);
                if (_active == null) StopTelegraph();
            }
            return _active != null;
        }

        public void Tick(float deltaTime)
        {
            if (_active == null || IsComplete || deltaTime <= 0f) return;
            _elapsed += deltaTime;
            if (!_target || !_target.gameObject.activeInHierarchy)
            {
                _brain.AbortBlockedAttack();
                return;
            }

            if (!_animationStarted && _elapsed >= _active.Template.StartDelay && !StartAnimation())
            {
                _brain.AbortBlockedAttack();
                return;
            }

            if (_elapsed >= _active.Template.StartDelay + _active.Template.AnimationTimeout)
            {
                ReportFailure($"Missing OnHit event for {_active.Template.name}.");
                _brain.AbortBlockedAttack();
                return;
            }

            if (_animationStarted) _active.Tick(this, deltaTime);
        }

        internal void OnDashStart()
        {
            if (!_animationStarted || IsComplete || HasReleased || !isActiveAndEnabled || _active is not DashAttack dash) return;
            if (!_target || !CanHit(_aimPoint) || !dash.CanStartDash(this))
            {
                _brain.AbortBlockedAttack();
                return;
            }
            if (!TryRelease()) return;
            dash.StartDash(this);
            dash.Release(this, _target);
        }

        internal bool CanHit(Vector3 point) => _brain.CanRelease(Origin, point);

        internal void OnHit()
        {
            if (!_animationStarted || IsComplete || _active == null || !isActiveAndEnabled) return;
            if (_active is DashAttack)
            {
                if (!HasReleased)
                {
                    ReportFailure($"Missing OnDashStart event for {_active.Template.name}.");
                    _brain.AbortBlockedAttack();
                    return;
                }
                View.SetJumpHeight(0f);
            }
            else
            {
                if (!_active.CanRelease(this, _target))
                {
                    _brain.AbortBlockedAttack();
                    return;
                }
                if (!TryRelease()) return;
            }
            IsComplete = true;
            _active.Release(this, _target);
        }

        private bool TryRelease()
        {
            var attack = _active;
            if (!_brain.TryEnterAttack() || _active != attack) return false;
            HasReleased = true;
            attack.RecordRelease(Time.time);
            StopTelegraph();
            return true;
        }

        public void FinishAttack()
        {
            if (_active == null || !HasReleased) return;
            View.EndAttackAnimation();
            _active = null;
            _target = null;
            _animationStarted = false;
        }

        public void CancelAttack()
        {
            _selected = null;
            if (_active != null)
            {
                InterruptAnimation();
                _active = null;
            }
            _target = null;
            _animationStarted = false;
            HasReleased = false;
            IsComplete = true;
        }

        private bool StartAnimation()
        {
            _animationStarted = _enemy.View && _enemy.View.TriggerAttack(_active.Template.AnimationTrigger);
            if (_animationStarted) return true;
            ReportFailure($"Invalid animator or trigger for {_active.Template.name}.");
            return false;
        }

        private void StopTelegraph()
        {
            if (_telegraphAudio) _telegraphAudio.Stop();
            if (_telegraphVfx) Destroy(_telegraphVfx);
            _telegraphVfx = null;
        }

        private void InterruptAnimation()
        {
            StopTelegraph();
            if (_animationStarted && _enemy && _enemy.View)
            {
                if (_active is DashAttack) View.SetJumpHeight(0f);
                _enemy.View.InterruptAttack(_active.Template.AnimationTrigger);
            }
        }

        private void ReportFailure(string message)
        {
            if (_reportedFailure) return;
            _reportedFailure = true;
            _eventBus?.Publish(new Log(LOG_TAG, $"{name}: {message}"));
        }

        private void OnDisable() => CancelAttack();

        private void OnDrawGizmosSelected()
        {
            if (MaxRange <= 0f) return;
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, MaxRange);
        }
    }
}
