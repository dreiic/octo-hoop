using UnityEngine;
namespace OctoHook.Production
{
    public sealed class SwingHook2D : MonoBehaviour
    {
        [SerializeField] string requiredBoost;
        public string RequiredBoost => requiredBoost;
        public Vector2 Point => transform.position;
        public void Configure(string boostId) => requiredBoost = boostId;
    }
}
