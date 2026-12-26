using KinematicCharacterController;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Incision
{
    public class DebugPlayer : MonoBehaviour
    {
        private PlayerInputActions _inputActions;

        private Vector3 _initialPosition;
        private Player _player;
        private KinematicCharacterMotor _motor;

        private void Awake()
        {
            _inputActions = new PlayerInputActions();
            _inputActions.Debug.Enable();

            _inputActions.Debug.Reposition.performed += Reposition;
        }

        private void Start()
        {
            _player = FindAnyObjectByType<Player>();
            _motor = _player.Motor;
            _initialPosition = _motor.transform.position;
        }

        private void OnDestroy()
        {
            _inputActions.Debug.Reposition.performed -= Reposition;
            _inputActions.Dispose();
        }

        private void Reposition(InputAction.CallbackContext context)
        {
            if (_motor == null) return;

            Debug.Log("[DebugPlayer]: Player reposition");
            _motor.SetPosition(_initialPosition);
            _motor.BaseVelocity = Vector3.zero;
        }
    }
}
