using UnityEngine;
namespace OctoHook.Production
{
    /// <summary>A droplet (the game's currency) pickup.</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class CoinPickup2D : MonoBehaviour
    {
        /// <summary>Set while a Droplet Magnet is active; droplets within <see cref="MagnetRadius"/> drift to it.</summary>
        public static Rigidbody2D MagnetTarget;
        public static float MagnetRadius = 2.6f;
        const float MagnetSpeed = 14f;
        [SerializeField, Min(1)] int value = 1;
        bool collected;
        void Awake() { GetComponent<Collider2D>().isTrigger = true; }
        void Update()
        {
            if (collected || MagnetTarget == null) return;
            Vector2 target = MagnetTarget.position;
            Vector2 position = transform.position;
            if ((target - position).sqrMagnitude > MagnetRadius * MagnetRadius) return;
            transform.position = Vector2.MoveTowards(position, target, MagnetSpeed * Time.deltaTime);
        }
        void OnTriggerEnter2D(Collider2D other)
        {
            var bridge = other.GetComponentInParent<PlayerBridge>();
            if (collected || bridge == null || !bridge.InputAllowed) return;
            collected = true; bridge.NotifyCoin(value); gameObject.SetActive(false);
        }
    }
}
