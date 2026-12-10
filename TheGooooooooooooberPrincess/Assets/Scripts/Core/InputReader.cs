using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceEscape.Core
{
    /// <summary>
    /// Lector centralizado de entrada usando el nuevo Unity Input System.
    /// Soporta teclado (WASD/Flechas, J/Space, K, P/Esc, Enter) y Gamepad.
    /// </summary>
    public class InputReader : MonoBehaviour
    {
        public static InputReader Instance { get; private set; }

        public Vector2 MoveInput { get; private set; }
        public bool JumpGlideHeld { get; private set; }
        public bool CrouchHeld => MoveInput.y < -0.5f;

        public event Action JumpGlidePressed;
        public event Action JumpGlideReleased;
        public event Action ShieldPressed;
        public event Action PausePressed;
        public event Action<int> MenuNavigateVertical;
        public event Action MenuSubmitPressed;
        public event Action MenuCancelPressed;

        private InputAction _moveAction;
        private InputAction _jumpGlideAction;
        private InputAction _shieldAction;
        private InputAction _pauseAction;
        private InputAction _submitAction;
        private InputAction _cancelAction;

        private float _lastNavTime;
        private const float NavRepeatDelay = 0.2f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            SetupActions();
        }

        private void SetupActions()
        {
            _moveAction = new InputAction("Move", InputActionType.Value);
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            _moveAction.AddBinding("<Gamepad>/leftStick");
            _moveAction.AddBinding("<Gamepad>/dpad");

            _jumpGlideAction = new InputAction("JumpGlide", InputActionType.Button);
            _jumpGlideAction.AddBinding("<Keyboard>/j");
            _jumpGlideAction.AddBinding("<Keyboard>/space");
            _jumpGlideAction.AddBinding("<Gamepad>/buttonSouth");

            _shieldAction = new InputAction("Shield", InputActionType.Button);
            _shieldAction.AddBinding("<Keyboard>/k");
            _shieldAction.AddBinding("<Gamepad>/buttonWest");

            _pauseAction = new InputAction("Pause", InputActionType.Button);
            _pauseAction.AddBinding("<Keyboard>/p");
            _pauseAction.AddBinding("<Keyboard>/escape");
            _pauseAction.AddBinding("<Gamepad>/start");

            _submitAction = new InputAction("Submit", InputActionType.Button);
            _submitAction.AddBinding("<Keyboard>/enter");
            _submitAction.AddBinding("<Keyboard>/numpadEnter");
            _submitAction.AddBinding("<Keyboard>/j");
            _submitAction.AddBinding("<Keyboard>/space");
            _submitAction.AddBinding("<Gamepad>/buttonSouth");

            _cancelAction = new InputAction("Cancel", InputActionType.Button);
            _cancelAction.AddBinding("<Keyboard>/escape");
            _cancelAction.AddBinding("<Keyboard>/backspace");
            _cancelAction.AddBinding("<Gamepad>/buttonEast");

            _jumpGlideAction.started += _ =>
            {
                JumpGlideHeld = true;
                JumpGlidePressed?.Invoke();
            };
            _jumpGlideAction.canceled += _ =>
            {
                JumpGlideHeld = false;
                JumpGlideReleased?.Invoke();
            };

            _shieldAction.performed += _ => ShieldPressed?.Invoke();
            _pauseAction.performed += _ => PausePressed?.Invoke();
            _submitAction.performed += _ => MenuSubmitPressed?.Invoke();
            _cancelAction.performed += _ => MenuCancelPressed?.Invoke();
        }

        private void OnEnable()
        {
            _moveAction?.Enable();
            _jumpGlideAction?.Enable();
            _shieldAction?.Enable();
            _pauseAction?.Enable();
            _submitAction?.Enable();
            _cancelAction?.Enable();
        }

        private void OnDisable()
        {
            _moveAction?.Disable();
            _jumpGlideAction?.Disable();
            _shieldAction?.Disable();
            _pauseAction?.Disable();
            _submitAction?.Disable();
            _cancelAction?.Disable();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            _moveAction?.Dispose();
            _jumpGlideAction?.Dispose();
            _shieldAction?.Dispose();
            _pauseAction?.Dispose();
            _submitAction?.Dispose();
            _cancelAction?.Dispose();
        }

        private void Update()
        {
            if (_moveAction == null) return;
            MoveInput = _moveAction.ReadValue<Vector2>();

            if (Mathf.Abs(MoveInput.y) > 0.5f && Time.unscaledTime - _lastNavTime >= NavRepeatDelay)
            {
                _lastNavTime = Time.unscaledTime;
                MenuNavigateVertical?.Invoke(MoveInput.y > 0f ? -1 : 1);
            }
            else if (Mathf.Abs(MoveInput.y) <= 0.2f)
            {
                _lastNavTime = 0f;
            }
        }
    }
}
