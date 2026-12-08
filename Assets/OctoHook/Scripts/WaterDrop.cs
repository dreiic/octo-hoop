using UnityEngine;

namespace OctoHook
{
    public sealed class WaterDrop : MonoBehaviour
    {
        public Transform art;
        public float phase;
        public OctoGame game;

        bool collected;
        float fade;
        public bool Collected => collected;

        void Update()
        {
            if (!collected)
            {
                art.localPosition = new Vector3(0, Mathf.Sin(Time.time * 3 + phase) * .10f, 0);
                return;
            }
            fade += Time.deltaTime * 5;
            art.localPosition = Vector3.up * fade * .34f;
            art.localScale = Vector3.one * Mathf.Max(0, (1 - fade) * (1 + fade * 2));
            if (fade >= 1)
                gameObject.SetActive(false);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (collected || !game.Playing || !other.TryGetComponent<OctoPlayer>(out _))
                return;
            collected = true;
            game.Collect(transform.position);
        }
    }
}
