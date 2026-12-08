using UnityEngine;
namespace OctoHook.Production
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class DeathZone2D : MonoBehaviour
    {
        void Awake() { GetComponent<Collider2D>().isTrigger = true; }
        void OnTriggerEnter2D(Collider2D other)
        {
            var bridge = other.GetComponentInParent<PlayerBridge>();
            if (bridge != null) bridge.NotifyDeath();
        }
    }
}
