using UnityEngine;
using SpaceEscape.Core;

namespace SpaceEscape.World
{
    /// <summary>
    /// Desplaza elementos de fondo (estrellas, dunas lejanas) en bucle continuo
    /// proporcional a la velocidad actual del endless runner.
    /// </summary>
    public class ParallaxLayer : MonoBehaviour
    {
        [SerializeField] private float parallaxFactor = 0.25f;
        [SerializeField] private float wrapMinX = -11f;
        [SerializeField] private float wrapMaxX = 11f;
        [SerializeField] private float minY = -2f;
        [SerializeField] private float maxY = 4.5f;
        [SerializeField] private bool randomizeYOnWrap = true;

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;

            float worldSpeed = DifficultyScaler.Instance != null
                ? DifficultyScaler.Instance.CurrentScrollSpeed
                : 5f;

            transform.Translate(Vector3.left * (worldSpeed * parallaxFactor * Time.deltaTime), Space.World);

            if (transform.position.x < wrapMinX)
            {
                float newY = randomizeYOnWrap ? Random.Range(minY, maxY) : transform.position.y;
                transform.position = new Vector3(wrapMaxX, newY, transform.position.z);
            }
        }

        public void Configure(float factor, float minX, float maxX, float yMin, float yMax)
        {
            parallaxFactor = factor;
            wrapMinX = minX;
            wrapMaxX = maxX;
            minY = yMin;
            maxY = yMax;
        }
    }
}
