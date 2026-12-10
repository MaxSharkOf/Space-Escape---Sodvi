using System;
using UnityEngine;
using SpaceEscape.Core;

namespace SpaceEscape.Player
{
    /// <summary>
    /// Controlador principal de Roober Goober:
    /// - Ajuste horizontal controlado (A/D) dentro de la zona segura de pantalla.
    /// - Salto responsivo con coyote time, jump buffer y corte de salto variable.
    /// - Planeo / vuelo propulsado al mantener J/Space en el aire.
    /// - Agacharse / deslizamiento con S para reducir hitbox.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movimiento Horizontal (Ajuste en Pantalla)")]
        [SerializeField] private float horizontalSpeed = 4.5f;
        [SerializeField] private float minXPosition = -5.5f;
        [SerializeField] private float maxXPosition = 2.0f;

        [Header("Salto")]
        [SerializeField] private float jumpVelocity = 11.5f;
        [SerializeField] private float jumpCutMultiplier = 0.5f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.12f;

        [Header("Planeo / Vuelo (Mochila Propulsora)")]
        [SerializeField] private float glideMaxFallSpeed = -1.6f;
        [SerializeField] private float glideThrustForce = 18f;
        [SerializeField] private float maxUpwardGlideSpeed = 5.5f;
        [SerializeField] private float maxGlideFuel = 2.5f;
        [SerializeField] private float glideFuelRegenRate = 1.6f;
        [SerializeField] private bool allowUpwardJetpack = true;

        [Header("Agacharse / Deslizamiento")]
        [SerializeField] private Vector2 standingColliderSize = new Vector2(0.72f, 0.85f);
        [SerializeField] private Vector2 standingColliderOffset = new Vector2(0f, -0.05f);
        [SerializeField] private Vector2 crouchingColliderSize = new Vector2(0.75f, 0.48f);
        [SerializeField] private Vector2 crouchingColliderOffset = new Vector2(0f, -0.24f);

        [Header("Detección de Suelo")]
        [SerializeField] private LayerMask groundLayer;
        [SerializeField] private float groundCheckDistance = 0.08f;

        private Rigidbody2D _rb;
        private BoxCollider2D _col;
        private float _coyoteCounter;
        private float _jumpBufferCounter;
        private float _glideFuel;
        private float _knockbackTimer;
        private float _speedMultiplier = 1f;
        private bool _wasGrounded;
        private bool _isDead;

        public bool IsGrounded { get; private set; }
        public bool IsGliding { get; private set; }
        public bool IsCrouching { get; private set; }
        public float VelocityY => _rb != null ? _rb.linearVelocity.y : 0f;
        public float GlideFuelNormalized => maxGlideFuel > 0f ? _glideFuel / maxGlideFuel : 0f;

        public event Action OnJumped;
        public event Action OnLanded;
        public event Action<bool> OnGlideChanged;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<BoxCollider2D>();
            _rb.freezeRotation = true;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _col.sharedMaterial = new PhysicsMaterial2D("PlayerZeroFriction")
            {
                friction = 0f,
                bounciness = 0f
            };
            _glideFuel = maxGlideFuel;

            if (groundLayer.value == 0)
            {
                groundLayer = LayerMask.GetMask("Ground", "Obstacle", "Default");
            }
        }

        private void OnEnable()
        {
            if (InputReader.Instance != null)
            {
                InputReader.Instance.JumpGlidePressed += HandleJumpPressed;
                InputReader.Instance.JumpGlideReleased += HandleJumpReleased;
            }
        }

        private void Start()
        {
            if (InputReader.Instance != null)
            {
                InputReader.Instance.JumpGlidePressed -= HandleJumpPressed;
                InputReader.Instance.JumpGlideReleased -= HandleJumpReleased;
                InputReader.Instance.JumpGlidePressed += HandleJumpPressed;
                InputReader.Instance.JumpGlideReleased += HandleJumpReleased;
            }
        }

        private void OnDisable()
        {
            if (InputReader.Instance != null)
            {
                InputReader.Instance.JumpGlidePressed -= HandleJumpPressed;
                InputReader.Instance.JumpGlideReleased -= HandleJumpReleased;
            }
        }

        private void Update()
        {
            if (_isDead || (GameManager.Instance != null && !GameManager.Instance.IsPlaying))
            {
                return;
            }

            CheckGround();
            UpdateTimers();
            HandleCrouch();
        }

        private void FixedUpdate()
        {
            if (_isDead || (GameManager.Instance != null && !GameManager.Instance.IsPlaying))
            {
                return;
            }

            HandleHorizontalMovement();
            TryExecuteJump();
            HandleGlide();
            ClampHorizontalBounds();
        }

        private void CheckGround()
        {
            Bounds b = _col.bounds;
            Vector2 origin = new Vector2(b.center.x, b.min.y + 0.02f);
            Vector2 boxSize = new Vector2(b.size.x * 0.85f, 0.05f);
            RaycastHit2D hit = Physics2D.BoxCast(origin, boxSize, 0f, Vector2.down, groundCheckDistance, groundLayer);

            IsGrounded = hit.collider != null && _rb.linearVelocity.y <= 0.1f;

            if (IsGrounded && !_wasGrounded)
            {
                OnLanded?.Invoke();
                AudioManager.Instance?.PlayLandSFX();
            }

            if (IsGrounded)
            {
                _coyoteCounter = coyoteTime;
                _glideFuel = Mathf.Min(maxGlideFuel, _glideFuel + glideFuelRegenRate * Time.deltaTime);
                if (IsGliding) SetGliding(false);
            }
            else
            {
                _coyoteCounter -= Time.deltaTime;
            }

            _wasGrounded = IsGrounded;
        }

        private void UpdateTimers()
        {
            if (_jumpBufferCounter > 0f)
            {
                _jumpBufferCounter -= Time.deltaTime;
            }
        }

        private void HandleJumpPressed()
        {
            if (_isDead || (GameManager.Instance != null && !GameManager.Instance.IsPlaying)) return;
            _jumpBufferCounter = jumpBufferTime;
        }

        private void HandleJumpReleased()
        {
            if (_isDead) return;
            if (_rb.linearVelocity.y > 0f && !IsGliding)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, _rb.linearVelocity.y * jumpCutMultiplier);
            }
            if (IsGliding)
            {
                SetGliding(false);
            }
        }

        private void TryExecuteJump()
        {
            if (_jumpBufferCounter > 0f && _coyoteCounter > 0f)
            {
                _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpVelocity * Mathf.Lerp(0.85f, 1f, _speedMultiplier));
                _jumpBufferCounter = 0f;
                _coyoteCounter = 0f;
                IsGrounded = false;
                OnJumped?.Invoke();
                AudioManager.Instance?.PlayJumpSFX();
            }
        }

        private void HandleGlide()
        {
            bool wantsGlide = InputReader.Instance != null && InputReader.Instance.JumpGlideHeld && !IsGrounded && _glideFuel > 0f;

            if (wantsGlide && (_rb.linearVelocity.y < 1.5f || allowUpwardJetpack))
            {
                if (!IsGliding) SetGliding(true);

                _glideFuel = Mathf.Max(0f, _glideFuel - Time.fixedDeltaTime);

                if (allowUpwardJetpack)
                {
                    _rb.AddForce(Vector2.up * glideThrustForce, ForceMode2D.Force);
                    if (_rb.linearVelocity.y > maxUpwardGlideSpeed)
                    {
                        _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, maxUpwardGlideSpeed);
                    }
                }
                else if (_rb.linearVelocity.y < glideMaxFallSpeed)
                {
                    _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, glideMaxFallSpeed);
                }
            }
            else if (IsGliding)
            {
                SetGliding(false);
            }
        }

        private void SetGliding(bool active)
        {
            if (IsGliding == active) return;
            IsGliding = active;
            OnGlideChanged?.Invoke(active);
            AudioManager.Instance?.SetFlightLoop(active);
        }

        private void HandleHorizontalMovement()
        {
            if (_knockbackTimer > 0f)
            {
                _knockbackTimer -= Time.fixedDeltaTime;
                return;
            }

            float moveX = InputReader.Instance != null ? InputReader.Instance.MoveInput.x : 0f;
            float targetVx = moveX * horizontalSpeed * _speedMultiplier;
            _rb.linearVelocity = new Vector2(targetVx, _rb.linearVelocity.y);
        }

        private void ClampHorizontalBounds()
        {
            Vector3 pos = transform.position;
            if (pos.x > maxXPosition)
            {
                pos.x = maxXPosition;
                transform.position = pos;
                if (_rb.linearVelocity.x > 0f)
                {
                    _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
                }
            }
            else if (pos.x < minXPosition && _rb.linearVelocity.x < 0f)
            {
                // Permitimos que un obstáculo empuje fuera de minX hacia la KillZone,
                // pero el jugador no puede caminar por sí mismo más atrás de minX.
                _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
            }
        }

        private void HandleCrouch()
        {
            bool wantsCrouch = InputReader.Instance != null && InputReader.Instance.CrouchHeld && IsGrounded;
            if (wantsCrouch == IsCrouching) return;

            IsCrouching = wantsCrouch;
            _col.size = IsCrouching ? crouchingColliderSize : standingColliderSize;
            _col.offset = IsCrouching ? crouchingColliderOffset : standingColliderOffset;
        }

        /// <summary>
        /// Modificador de velocidad usado por peligros como la Tormenta de Arena.
        /// </summary>
        public void SetSpeedMultiplier(float multiplier)
        {
            _speedMultiplier = Mathf.Clamp(multiplier, 0.25f, 1.5f);
        }

        public void ApplyKnockback(Vector2 impulse)
        {
            if (_isDead) return;
            _knockbackTimer = 0.22f;
            _rb.linearVelocity = new Vector2(0f, Mathf.Max(0f, _rb.linearVelocity.y));
            _rb.AddForce(impulse, ForceMode2D.Impulse);
        }

        public void OnPlayerDeath()
        {
            _isDead = true;
            SetGliding(false);
            _rb.linearVelocity = Vector2.zero;
            _rb.simulated = false;
        }
    }
}
