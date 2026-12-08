using UnityEngine;

namespace OctoHook
{
    public sealed class GlassWater : MonoBehaviour
    {
        public OctoGame game;
        public Transform ripple;
        float splash;

        void Update()
        {
            splash = Mathf.MoveTowards(splash, 0, Time.deltaTime * 1.8f);
            float wave = Mathf.Sin(Time.time * 3f) * .04f + splash * .45f;
            ripple.localScale = new Vector3(1 + wave, 1 + splash * 1.9f, 1);
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (game.Playing && game.CanFinish && other.TryGetComponent<OctoPlayer>(out var player) && player.body.linearVelocity.y <= 0 && player.body.position.y >= transform.position.y - .20f)
            {
                splash = 1;
                game.Win(transform.position);
            }
        }
    }
}
