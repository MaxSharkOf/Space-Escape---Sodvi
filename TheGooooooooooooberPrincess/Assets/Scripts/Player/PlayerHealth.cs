using System;
using UnityEngine;
using SpaceEscape.Core;
using SpaceEscape.World;

namespace SpaceEscape.Player
{
    /// <summary>
    /// Sistema de salud de Roober Goober.
    /// Maneja daño por impacto (con invulnerabilidad breve), daño continuo (tormenta de arena)
    /// y muerte instantánea (caída fuera del entorno).
    /// </summary>
    public class PlayerHealth : MonoBehaviour
    {
        [Header("Salud")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float invulnerabilityDuration = 1.0f;

        private float _currentHealth;
        private float _invulnerabilityTimer;
        private bool _isDead;
        private PlayerShield _shield;
        private PlayerController _controller;

        public float CurrentHealth => _currentHealth;
        public float MaxHealth => maxHealth;
        public float HealthNormalized => maxHealth > 0f ? _currentHealth / maxHealth : 0f;
        public bool IsInvulnerable => _invulnerabilityTimer > 0f;
        public bool IsDead => _isDead;

        public event Action<float, float> OnHealthChanged;
        public event Action OnDamaged;
        public event Action OnDied;

        private void Awake()
        {
            _currentHealth = maxHealth;
            _shield = GetComponent<PlayerShield>();
            _controller = GetComponent<PlayerController>();
        }

        private void Start()
        {
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
        }

        private void Update()
        {
            if (_invulnerabilityTimer > 0f)
            {
                _invulnerabilityTimer -= Time.deltaTime;
            }
        }

        /// <summary>
        /// Daño puntual (rocas, meteoros). Respeta el escudo e invulnerabilidad temporal.
        /// </summary>
        public void TakeDamage(float amount)
        {
            if (_isDead || amount <= 0f) return;

            if (_shield != null && _shield.IsShieldActive)
            {
                _shield.AbsorbHit();
                return;
            }

            if (IsInvulnerable) return;

            _currentHealth = Mathf.Max(0f, _currentHealth - amount);
            _invulnerabilityTimer = invulnerabilityDuration;

            AudioManager.Instance?.PlayImpactSFX();
            CameraShake2D.Instance?.Shake(0.2f, 0.14f);

            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
            OnDamaged?.Invoke();

            if (_currentHealth <= 0f)
            {
                Die();
            }
        }

        /// <summary>
        /// Daño continuo por segundo (ej. Tormenta de Arena). No dispara invulnerabilidad.
        /// </summary>
        public void TakeContinuousDamage(float damagePerSecond)
        {
            if (_isDead || damagePerSecond <= 0f) return;

            // El escudo protege contra la tormenta mientras está activo
            if (_shield != null && _shield.IsShieldActive) return;

            _currentHealth = Mathf.Max(0f, _currentHealth - damagePerSecond * Time.deltaTime);
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);

            if (_currentHealth <= 0f)
            {
                Die();
            }
        }

        /// <summary>
        /// Muerte instantánea al caer a un abismo o salir disparado fuera de cámara.
        /// </summary>
        public void InstantKill()
        {
            if (_isDead) return;
            _currentHealth = 0f;
            OnHealthChanged?.Invoke(_currentHealth, maxHealth);
            AudioManager.Instance?.PlayImpactSFX();
            Die();
        }

        private void Die()
        {
            if (_isDead) return;
            _isDead = true;

            _controller?.OnPlayerDeath();
            OnDied?.Invoke();
            GameManager.Instance?.TriggerGameOver();
        }
    }
}
