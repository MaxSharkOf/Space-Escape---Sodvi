using System;
using UnityEngine;
using SpaceEscape.Core;

namespace SpaceEscape.Player
{
    /// <summary>
    /// Gestiona la habilidad de escudo de Roober Goober (tecla K / Gamepad West).
    /// Activa el sprite animado RG bubble y aplica un tiempo de recarga (cooldown).
    /// </summary>
    public class PlayerShield : MonoBehaviour
    {
        [Header("Parámetros del Escudo")]
        [SerializeField] private float shieldDuration = 3.0f;
        [SerializeField] private float shieldCooldown = 7.0f;
        [SerializeField] private GameObject shieldVisualObject;

        private float _activeTimer;
        private float _cooldownTimer;

        public bool IsShieldActive => _activeTimer > 0f;
        public bool IsReady => !IsShieldActive && _cooldownTimer <= 0f;

        /// <summary>
        /// 1.0 cuando está listo, 0..1 mientras se recarga.
        /// </summary>
        public float CooldownNormalized
        {
            get
            {
                if (IsShieldActive) return _activeTimer / shieldDuration;
                if (_cooldownTimer <= 0f) return 1f;
                return 1f - (_cooldownTimer / shieldCooldown);
            }
        }

        public event Action<bool> OnShieldStateChanged;

        private void Awake()
        {
            if (shieldVisualObject != null)
            {
                shieldVisualObject.SetActive(false);
            }
        }

        private void Start()
        {
            if (InputReader.Instance != null)
            {
                InputReader.Instance.ShieldPressed += TryActivateShield;
            }
        }

        private void OnDestroy()
        {
            if (InputReader.Instance != null)
            {
                InputReader.Instance.ShieldPressed -= TryActivateShield;
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            if (_activeTimer > 0f)
            {
                _activeTimer -= Time.deltaTime;
                if (_activeTimer <= 0f)
                {
                    DeactivateShield();
                }
            }
            else if (_cooldownTimer > 0f)
            {
                _cooldownTimer = Mathf.Max(0f, _cooldownTimer - Time.deltaTime);
            }
        }

        public void TryActivateShield()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            if (!IsReady) return;

            _activeTimer = shieldDuration;
            if (shieldVisualObject != null)
            {
                shieldVisualObject.SetActive(true);
            }

            AudioManager.Instance?.PlayShieldSFX();
            OnShieldStateChanged?.Invoke(true);
        }

        public void AbsorbHit()
        {
            // Feedback de absorción sin perder vida
            AudioManager.Instance?.PlayImpactSFX();
            World.CameraShake2D.Instance?.Shake(0.12f, 0.08f);
        }

        private void DeactivateShield()
        {
            _activeTimer = 0f;
            _cooldownTimer = shieldCooldown;
            if (shieldVisualObject != null)
            {
                shieldVisualObject.SetActive(false);
            }
            OnShieldStateChanged?.Invoke(false);
        }

        public void SetShieldVisual(GameObject visual)
        {
            shieldVisualObject = visual;
            if (shieldVisualObject != null)
            {
                shieldVisualObject.SetActive(false);
            }
        }
    }
}
