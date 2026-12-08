using UnityEngine;

namespace OctoHook
{
    public sealed class KitchenMotion : MonoBehaviour
    {
        public Vector2 drift;
        public float lean = 5f;
        public float period = 3.8f;
        public float phase;
        Vector3 start;

        void Awake() => start = transform.localPosition;

        void Update()
        {
            float sway = Mathf.Sin(Time.time * Mathf.PI * 2 / period + phase);
            transform.localPosition = start + (Vector3)(drift * sway);
            transform.localRotation = Quaternion.Euler(0, 0, lean * sway);
        }
    }
}
