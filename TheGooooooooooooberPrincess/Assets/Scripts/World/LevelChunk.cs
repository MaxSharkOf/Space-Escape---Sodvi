using UnityEngine;

namespace SpaceEscape.World
{
    public enum ChunkDifficulty
    {
        Easy = 0,
        Medium = 1,
        Hard = 2
    }

    /// <summary>
    /// Representa un segmento modular del terreno en el endless runner.
    /// </summary>
    public class LevelChunk : MonoBehaviour
    {
        [SerializeField] private float chunkWidth = 16f;
        [SerializeField] private ChunkDifficulty difficulty = ChunkDifficulty.Easy;

        public float ChunkWidth => chunkWidth;
        public ChunkDifficulty Difficulty => difficulty;
        public float RightEdgeX => transform.position.x + chunkWidth;

        public void Configure(float width, ChunkDifficulty diff)
        {
            chunkWidth = width;
            difficulty = diff;
        }
    }
}
