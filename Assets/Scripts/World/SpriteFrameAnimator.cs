using UnityEngine;

namespace Ecos.World
{
    /// <summary>Animación simple por cuadros para objetos del escenario (fogata, vitrina).</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteFrameAnimator : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float framesPerSecond = 8f;
        [SerializeField] private bool randomStart = true;

        private SpriteRenderer sr;
        private float time;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            if (randomStart) time = Random.value * 10f;
        }

        private void Update()
        {
            if (frames == null || frames.Length == 0) return;
            time += Time.deltaTime;
            sr.sprite = frames[(int)(time * framesPerSecond) % frames.Length];
        }
    }
}
