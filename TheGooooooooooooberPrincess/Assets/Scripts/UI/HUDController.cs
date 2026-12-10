using UnityEngine;
using UnityEngine.UI;
using SpaceEscape.Core;
using SpaceEscape.Player;
using SpaceEscape.Hazards;

namespace SpaceEscape.UI
{
    /// <summary>
    /// HUD in-game: distancia, récord, salud, estado del escudo, combustible de planeo y aviso de tormenta.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        [Header("Textos")]
        [SerializeField] private Text distanceText;
        [SerializeField] private Text highScoreText;
        [SerializeField] private Text stormWarningText;

        [Header("Barras")]
        [SerializeField] private Image healthFillImage;
        [SerializeField] private Image shieldFillImage;
        [SerializeField] private Image fuelFillImage;
        [SerializeField] private Image sandstormTintOverlay;

        [Header("Colores Paleta Caléndula")]
        [SerializeField] private Color shieldReadyColor = new Color(0.961f, 0.941f, 0.910f, 1f);   // #F5F0E8
        [SerializeField] private Color shieldActiveColor = new Color(0.976f, 0.631f, 0.106f, 1f);  // #F9A11B
        [SerializeField] private Color shieldCooldownColor = new Color(0.55f, 0.55f, 0.58f, 0.7f);

        private PlayerHealth _playerHealth;
        private PlayerShield _playerShield;
        private PlayerController _playerController;

        private void Start()
        {
            _playerHealth = FindAnyObjectByType<PlayerHealth>();
            _playerShield = FindAnyObjectByType<PlayerShield>();
            _playerController = FindAnyObjectByType<PlayerController>();

            if (_playerHealth != null)
            {
                _playerHealth.OnHealthChanged += HandleHealthChanged;
                HandleHealthChanged(_playerHealth.CurrentHealth, _playerHealth.MaxHealth);
            }

            if (ScoreManager.Instance != null)
            {
                ScoreManager.Instance.OnScoreUpdated += HandleScoreUpdated;
                HandleScoreUpdated(ScoreManager.Instance.DistanceMeters, ScoreManager.Instance.HighScore);
            }

            if (SandstormHazard.Instance != null)
            {
                SandstormHazard.Instance.OnSandstormStateChanged += HandleSandstormChanged;
            }

            HandleSandstormChanged(false);
        }

        private void OnDestroy()
        {
            if (_playerHealth != null) _playerHealth.OnHealthChanged -= HandleHealthChanged;
            if (ScoreManager.Instance != null) ScoreManager.Instance.OnScoreUpdated -= HandleScoreUpdated;
            if (SandstormHazard.Instance != null) SandstormHazard.Instance.OnSandstormStateChanged -= HandleSandstormChanged;
        }

        private void Update()
        {
            if (_playerShield != null && shieldFillImage != null)
            {
                shieldFillImage.fillAmount = _playerShield.CooldownNormalized;
                if (_playerShield.IsShieldActive)
                    shieldFillImage.color = shieldActiveColor;
                else if (_playerShield.IsReady)
                    shieldFillImage.color = shieldReadyColor;
                else
                    shieldFillImage.color = shieldCooldownColor;
            }

            if (_playerController != null && fuelFillImage != null)
            {
                fuelFillImage.fillAmount = _playerController.GlideFuelNormalized;
            }
        }

        private void HandleHealthChanged(float current, float max)
        {
            if (healthFillImage != null)
            {
                healthFillImage.fillAmount = max > 0f ? current / max : 0f;
            }
        }

        private void HandleScoreUpdated(int distance, int highScore)
        {
            if (distanceText != null) distanceText.text = $"{distance} m";
            if (highScoreText != null) highScoreText.text = $"MAX: {highScore} m";
        }

        private void HandleSandstormChanged(bool active)
        {
            if (stormWarningText != null) stormWarningText.gameObject.SetActive(active);
            if (sandstormTintOverlay != null) sandstormTintOverlay.gameObject.SetActive(active);
        }

        public void ConfigureUI(
            Text distText,
            Text bestText,
            Text stormText,
            Image hpFill,
            Image shFill,
            Image flFill,
            Image stormOverlay)
        {
            distanceText = distText;
            highScoreText = bestText;
            stormWarningText = stormText;
            healthFillImage = hpFill;
            shieldFillImage = shFill;
            fuelFillImage = flFill;
            sandstormTintOverlay = stormOverlay;
        }
    }
}
