using UnityEngine;

namespace OctoHook.Production
{
    public sealed class Oscillator2D : MonoBehaviour
    {
        [SerializeField] Vector2 axis = Vector2.up;
        [SerializeField, Min(0)] float amplitude = .3f;
        [SerializeField, Min(.01f)] float frequency = .35f;
        [SerializeField] float phase;
        Vector2 origin;
        Rigidbody2D body;
        float age;
        void Awake() { origin = transform.position; body = GetComponent<Rigidbody2D>(); }
        public void Configure(Vector2 direction, float distance, float speed, float offset, Vector2 reference, float reach)
        {
            origin = transform.position;
            axis = direction.sqrMagnitude > .001f ? direction.normalized : Vector2.up;
            amplitude = Mathf.Min(Mathf.Max(0, distance), Mathf.Max(0, reach - Vector2.Distance(origin, reference)));
            frequency = Mathf.Max(.01f, speed);
            phase = offset;
            age = 0;
            body = GetComponent<Rigidbody2D>();
            if (body == null && GetComponent<Collider2D>() != null)
            {
                body = gameObject.AddComponent<Rigidbody2D>();
                body.bodyType = RigidbodyType2D.Kinematic;
                body.gravityScale = 0;
            }
        }
        void FixedUpdate()
{
            age += Time.fixedDeltaTime;
            Vector2 target = origin + axis * (Mathf.Sin(age * frequency * Mathf.PI * 2 + phase) * amplitude);
            if (body != null) body.MovePosition(target);
            else transform.position = target;
        }
        public Vector2 Origin => origin;
        public float Amplitude => amplitude;
    }
}
