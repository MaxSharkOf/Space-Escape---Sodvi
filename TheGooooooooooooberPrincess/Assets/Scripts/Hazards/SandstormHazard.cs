using System;
using UnityEngine;
using SpaceEscape.Core;
using SpaceEscape.Player;

namespace SpaceEscape.Hazards
{
    /// <summary>
    /// Tormenta de arena persistente del planeta B304:
    /// Se activa periódicamente, ralentiza al jugador y drena salud continua
    /// (el escudo de Roober Goober mitiga el daño mientras está activo).
    /// </summary>
    public class SandstormHazard : MonoBehaviour
    {
        public static SandstormHazard Instance { get; private set; }

        [Header("Efecto sobre el Jugador")]
        [SerializeField] private float slowMultiplier = 0.65f;
        [SerializeField] private float damagePerSecond = 8f;

        [Header("Ciclo de Tormentas")]
        [SerializeField] private float firstStormDelay = 18f;
        [SerializeField] private float minCooldownBetweenStorms = 16f;
        [SerializeField] private float maxCooldownBetweenStorms = 28f;
        [SerializeField] private float minStormDuration = 5f;
        [SerializeField] private float maxStormDuration = 9f;

        [Header("VFX")]
        [SerializeField] private ParticleSystem sandParticles;

        private PlayerController _playerController;
        private PlayerHealth _playerHealth;
        private float _timer;

        public bool IsStormActive { get; private set; }

        public event Action<bool> OnSandstormStateChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _timer = firstStormDelay;
        }

        private void Start()
        {
            _playerController = FindAnyObjectByType<PlayerController>();
            _playerHealth = FindAnyObjectByType<PlayerHealth>();

            if (sandParticles != null)
            {
                sandParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            _timer -= Time.deltaTime;

            if (IsStormActive)
            {
                if (_playerHealth != null)
                {
                    _playerHealth.TakeContinuousDamage(damagePerSecond);
                }

                if (_timer <= 0f)
                {
                    StopStorm();
                }
            }
            else if (_timer <= 0f)
            {
                StartStorm();
            }
        }

        private void StartStorm()
        {
            IsStormActive = true;
            _timer = UnityEngine.Random.Range(minStormDuration, maxStormDuration);

            if (_playerController != null)
            {
                _playerController.SetSpeedMultiplier(slowMultiplier);
            }

            if (sandParticles != null)
            {
                sandParticles.Play();
            }

            OnSandstormStateChanged?.Invoke(true);
        }

        private void StopStorm()
        {
            IsStormActive = false;
            float diffFactor = DifficultyScaler.Instance != null
                ? DifficultyScaler.Instance.DifficultyNormalized
                : 0f;

            float minCd = Mathf.Lerp(minCooldownBetweenStorms, minCooldownBetweenStorms * 0.6f, diffFactor);
            float maxCd = Mathf.Lerp(maxCooldownBetweenStorms, maxCooldownBetweenStorms * 0.6f, diffFactor);
            _timer = UnityEngine.Random.Range(minCd, maxCd);

            if (_playerController != null)
            {
                _playerController.SetSpeedMultiplier(1f);
            }

            if (sandParticles != null)
            {
                sandParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            OnSandstormStateChanged?.Invoke(false);
        }

        public void SetParticleSystem(ParticleSystem ps)
        {
            sandParticles = ps;
        }
    }
}
