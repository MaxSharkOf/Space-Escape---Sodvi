using UnityEngine;

namespace SpaceEscape.Core
{
    /// <summary>
    /// Escala progresivamente la velocidad de desplazamiento, la complejidad de chunks
    /// y la frecuencia de meteoros conforme avanza la partida.
    /// </summary>
    public class DifficultyScaler : MonoBehaviour
    {
        public static DifficultyScaler Instance { get; private set; }

        [Header("Velocidad de Desplazamiento")]
        [SerializeField] private float initialScrollSpeed = 5.2f;
        [SerializeField] private float maxScrollSpeed = 12.5f;
        [SerializeField] private float secondsToMaxDifficulty = 150f;

        [Header("Frecuencia de Meteoros")]
        [SerializeField] private float initialMeteorInterval = 6.5f;
        [SerializeField] private float minMeteorInterval = 2.0f;

        private float _elapsedPlayTime;

        public float DifficultyNormalized => Mathf.Clamp01(_elapsedPlayTime / Mathf.Max(1f, secondsToMaxDifficulty));
        public float CurrentScrollSpeed => Mathf.Lerp(initialScrollSpeed, maxScrollSpeed, DifficultyNormalized);
        public float MeteorSpawnInterval => Mathf.Lerp(initialMeteorInterval, minMeteorInterval, DifficultyNormalized);

        /// <summary>
        /// 0 = Easy, 1 = Medium, 2 = Hard
        /// </summary>
        public int MaxAllowedChunkDifficulty
        {
            get
            {
                float d = DifficultyNormalized;
                if (d < 0.2f) return 0;
                if (d < 0.55f) return 1;
                return 2;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
            _elapsedPlayTime += Time.deltaTime;
        }
    }
}
