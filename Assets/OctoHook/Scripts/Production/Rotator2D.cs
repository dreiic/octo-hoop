using UnityEngine;

namespace OctoHook.Production
{
    /// <summary>Spins a hazard at a constant rate (kinematic, so triggers stay accurate).</summary>
    public sealed class Rotator2D : MonoBehaviour
    {
        [SerializeField] float degreesPerSecond = 90f;
        Rigidbody2D body;
        float angle;

        public float DegreesPerSecond => degreesPerSecond;

        public void Configure(float speed)
        {
            degreesPerSecond = speed;
            angle = transform.eulerAngles.z;
            body = GetComponent<Rigidbody2D>();
            if (body == null && GetComponent<Collider2D>() != null)
            {
                body = gameObject.AddComponent<Rigidbody2D>();
                body.bodyType = RigidbodyType2D.Kinematic;
                body.gravityScale = 0;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;
            }
        }

        void Awake()
        {
            angle = transform.eulerAngles.z;
            if (body == null) body = GetComponent<Rigidbody2D>();
        }

        void FixedUpdate()
        {
            angle = Mathf.Repeat(angle + degreesPerSecond * Time.fixedDeltaTime, 360f);
            if (body != null) body.MoveRotation(angle);
            else transform.rotation = Quaternion.Euler(0, 0, angle);
        }
    }
}
