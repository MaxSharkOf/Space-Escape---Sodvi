using System.Collections.Generic;
using UnityEngine;
using SpaceEscape.Core;
using SpaceEscape.Hazards;

namespace SpaceEscape.World
{
    /// <summary>
    /// Generador procedural del escenario con Object Pooling de chunks y spawner de meteoros.
    /// </summary>
    public class LevelGenerator : MonoBehaviour
    {
        [Header("Chunks de Terreno")]
        [SerializeField] private LevelChunk startingChunkPrefab;
        [SerializeField] private List<LevelChunk> chunkPrefabs = new List<LevelChunk>();
        [SerializeField] private int initialActiveChunks = 4;
        [SerializeField] private float despawnX = -18f;
        [SerializeField] private float spawnAheadX = 20f;

        [Header("Spawner de Meteoros")]
        [SerializeField] private MeteorHazard meteorPrefab;
        [SerializeField] private float meteorSpawnX = 11f;
        [SerializeField] private float meteorMinY = -2.0f;
        [SerializeField] private float meteorMaxY = 3.5f;

        private readonly List<LevelChunk> _activeChunks = new List<LevelChunk>();
        private readonly Dictionary<LevelChunk, Queue<LevelChunk>> _pool = new Dictionary<LevelChunk, Queue<LevelChunk>>();
        private readonly Dictionary<LevelChunk, LevelChunk> _instanceToPrefab = new Dictionary<LevelChunk, LevelChunk>();

        private float _nextRightEdgeX = -10f;
        private float _meteorTimer = 4f;

        private void Start()
        {
            InitializeLevel();
        }

        private void InitializeLevel()
        {
            _nextRightEdgeX = -10f;

            if (startingChunkPrefab != null)
            {
                SpawnChunk(startingChunkPrefab);
            }

            while (_activeChunks.Count < initialActiveChunks && chunkPrefabs.Count > 0)
            {
                SpawnChunk(PickNextChunkPrefab(allowHard: false));
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            float speed = DifficultyScaler.Instance != null
                ? DifficultyScaler.Instance.CurrentScrollSpeed
                : 5.5f;

            float deltaX = speed * Time.deltaTime;

            for (int i = _activeChunks.Count - 1; i >= 0; i--)
            {
                LevelChunk chunk = _activeChunks[i];
                chunk.transform.Translate(Vector3.left * deltaX, Space.World);

                if (chunk.RightEdgeX < despawnX)
                {
                    ReturnChunkToPool(chunk);
                    _activeChunks.RemoveAt(i);
                }
            }

            _nextRightEdgeX -= deltaX;

            while (_nextRightEdgeX < spawnAheadX && chunkPrefabs.Count > 0)
            {
                SpawnChunk(PickNextChunkPrefab(allowHard: true));
            }

            UpdateMeteorSpawner();
        }

        private void UpdateMeteorSpawner()
        {
            if (meteorPrefab == null) return;

            _meteorTimer -= Time.deltaTime;
            if (_meteorTimer <= 0f)
            {
                float interval = DifficultyScaler.Instance != null
                    ? DifficultyScaler.Instance.MeteorSpawnInterval
                    : 5f;
                _meteorTimer = interval * Random.Range(0.75f, 1.25f);

                float y = Random.Range(meteorMinY, meteorMaxY);
                MeteorHazard m = Instantiate(meteorPrefab, new Vector3(meteorSpawnX, y, 0f), Quaternion.identity);
                float baseSpeed = DifficultyScaler.Instance != null
                    ? DifficultyScaler.Instance.CurrentScrollSpeed * 1.45f
                    : 8f;
                m.Launch(baseSpeed);
            }
        }

        private LevelChunk PickNextChunkPrefab(bool allowHard)
        {
            int maxDiff = 0;
            if (allowHard && DifficultyScaler.Instance != null)
            {
                maxDiff = DifficultyScaler.Instance.MaxAllowedChunkDifficulty;
            }

            List<LevelChunk> candidates = new List<LevelChunk>();
            foreach (LevelChunk prefab in chunkPrefabs)
            {
                if (prefab != null && (int)prefab.Difficulty <= maxDiff)
                {
                    candidates.Add(prefab);
                }
            }

            if (candidates.Count == 0)
            {
                return chunkPrefabs[Random.Range(0, chunkPrefabs.Count)];
            }

            return candidates[Random.Range(0, candidates.Count)];
        }

        private void SpawnChunk(LevelChunk prefab)
        {
            LevelChunk instance = GetFromPool(prefab);
            instance.transform.position = new Vector3(_nextRightEdgeX, 0f, 0f);
            instance.gameObject.SetActive(true);
            _activeChunks.Add(instance);
            _nextRightEdgeX += instance.ChunkWidth;
        }

        private LevelChunk GetFromPool(LevelChunk prefab)
        {
            if (!_pool.TryGetValue(prefab, out Queue<LevelChunk> queue))
            {
                queue = new Queue<LevelChunk>();
                _pool[prefab] = queue;
            }

            if (queue.Count > 0)
            {
                return queue.Dequeue();
            }

            LevelChunk created = Instantiate(prefab, transform);
            _instanceToPrefab[created] = prefab;
            return created;
        }

        private void ReturnChunkToPool(LevelChunk instance)
        {
            instance.gameObject.SetActive(false);
            if (_instanceToPrefab.TryGetValue(instance, out LevelChunk prefab) && _pool.TryGetValue(prefab, out Queue<LevelChunk> queue))
            {
                queue.Enqueue(instance);
            }
            else
            {
                Destroy(instance.gameObject);
            }
        }

        public void SetPrefabs(LevelChunk startChunk, List<LevelChunk> chunks, MeteorHazard meteor)
        {
            startingChunkPrefab = startChunk;
            chunkPrefabs = chunks;
            meteorPrefab = meteor;
        }
    }
}
