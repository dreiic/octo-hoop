using UnityEngine;
namespace OctoHook.Production
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class Bumper2D : MonoBehaviour
    {
        [SerializeField] Vector2 launchVelocity = new Vector2(6, 11);
        [SerializeField, Min(.05f)] float cooldown = .3f;
        [SerializeField] string boostId;
        float nextAllowed;
        public void Configure(Vector2 velocity, string token) { launchVelocity = velocity; boostId = token; }
        void Awake() { GetComponent<Collider2D>().isTrigger = true; }
        void OnTriggerEnter2D(Collider2D other)
        {
            var bridge = other.GetComponentInParent<PlayerBridge>();
            if (bridge == null || !bridge.InputAllowed || Time.time < nextAllowed) return;
#if UNITY_6000_0_OR_NEWER
            if (bridge.Body.linearVelocity.y > .2f) return;
#else
            if (bridge.Body.velocity.y > .2f) return;
#endif
            nextAllowed = Time.time + cooldown;
            bridge.ApplyBumper(launchVelocity, boostId);
        }
    }
}
