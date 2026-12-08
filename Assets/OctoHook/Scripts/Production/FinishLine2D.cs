using UnityEngine;
namespace OctoHook.Production
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class FinishLine2D : MonoBehaviour
    {
        [SerializeField] LineRenderer guide;
        bool finished;

        public void Configure(float height)
        {
            float bottom = 1f - height;
            var trigger = GetComponent<BoxCollider2D>();
            if (trigger != null)
            {
                trigger.offset = Vector2.up * ((bottom + 1f) * .5f);
                trigger.size = new Vector2(2.3f, height);
            }
            if (guide != null)
            {
                guide.SetPosition(0, Vector3.up * .45f);
                guide.SetPosition(1, new Vector3(0, bottom + .2f));
            }
        }
        void Awake() { GetComponent<Collider2D>().isTrigger = true; }
        void OnTriggerEnter2D(Collider2D other)
        {
            var bridge = other.GetComponentInParent<PlayerBridge>();
            if (finished || bridge == null || !bridge.InputAllowed) return;
            finished = true; bridge.NotifyFinish();
        }
    }
}
