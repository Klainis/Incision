using UnityEngine;

namespace Incision.Enemies.Components
{
    public class EnemyView : MonoBehaviour
    {
        [SerializeField] private string _deathTrigger = "Death";
        [SerializeField] private Transform _jumpRoot;
        [SerializeField] private Transform _presentationRoot;
        private Vector3 _restScale;
        private static readonly int Idle = Animator.StringToHash("Base Layer.Idle");
        private static readonly int Attack = Animator.StringToHash("Base Layer.Attack");
        private Animator _animator;
        private AnimatorControllerParameter[] _parameters;
        private Vector3 _restPosition;

        public void Initialize(EnemyMotor enemyMotor, Animator animator)
        {
            _animator = animator;
            _parameters = _animator && _animator.runtimeAnimatorController ? _animator.parameters : null;
            EndAttackAnimation();
            if (_jumpRoot) _restPosition = _jumpRoot.localPosition;
            if (_presentationRoot) _restScale = _presentationRoot.localScale;
        }

        public void SetVisibility(float fraction)
        {
            if (_presentationRoot && _presentationRoot != transform)
                _presentationRoot.localScale = _restScale * Mathf.SmoothStep(0f, 1f, fraction);
        }

        public void SetJumpHeight(float height)
        {
            if (_jumpRoot && _jumpRoot != transform)
                _jumpRoot.localPosition = _restPosition + Vector3.up * height;
        }

        public void SetSwitch(string switchParam, bool switchValue)
        {
            if (HasParameter(switchParam, AnimatorControllerParameterType.Bool))
                _animator.SetBool(switchParam, switchValue);
        }

        public void TriggerEvent(string trigger)
        {
            if (HasParameter(trigger, AnimatorControllerParameterType.Trigger))
                _animator.SetTrigger(trigger);
        }

        public bool TriggerAttack(string trigger)
        {
            if (!HasParameter(trigger, AnimatorControllerParameterType.Trigger) || !_animator.isActiveAndEnabled)
                return false;

            // Off-screen attacks still need animation events to release their hit and token.
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            SetSwitch("IsRunning", false);
            if (_animator.GetCurrentAnimatorStateInfo(0).fullPathHash == Attack && _animator.HasState(0, Idle))
                _animator.Play(Idle, 0, 0f);
            _animator.SetTrigger(trigger);
            return true;
        }

        public void EndAttackAnimation()
        {
            if (_animator) _animator.cullingMode = AnimatorCullingMode.CullCompletely;
        }

        public void InterruptAttack(string trigger)
        {
            EndAttackAnimation();
            if (!_animator || !_animator.isActiveAndEnabled) return;
            if (HasParameter(trigger, AnimatorControllerParameterType.Trigger))
                _animator.ResetTrigger(trigger);
            if (_animator.runtimeAnimatorController && _animator.HasState(0, Idle))
                _animator.Play(Idle, 0, 0f);
        }

        public void TriggerDeath() => TriggerEvent(_deathTrigger);

        public void ResetTriggers()
        {
            if (!_animator || _parameters == null) return;
            foreach (var parameter in _parameters)
                if (parameter.type == AnimatorControllerParameterType.Trigger)
                    _animator.ResetTrigger(parameter.nameHash);
        }

        private bool HasParameter(string parameter, AnimatorControllerParameterType type)
        {
            if (!_animator || _parameters == null || string.IsNullOrEmpty(parameter)) return false;
            int hash = Animator.StringToHash(parameter);
            foreach (var item in _parameters)
                if (item.type == type && item.nameHash == hash)
                    return true;

            return false;
        }
    }
}
