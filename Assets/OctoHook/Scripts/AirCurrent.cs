using UnityEngine;

namespace OctoHook
{
    public sealed class AirCurrent : MonoBehaviour
    {
        public Transform blades;
        public Transform[] streaks;
        public Vector2 acceleration = new(1.1f, 8f);
        public int PhysicsTicks { get; private set; }
        Vector3[] origins;

        void Awake()
        {
            origins = new Vector3[streaks.Length];
            for (int i = 0; i < origins.Length; i++)
                origins[i] = streaks[i].localPosition;
        }

        void Update()
        {
            blades.Rotate(0, 0, -Time.deltaTime * 425);
            for (int i = 0; i < origins.Length; i++)
            {
                float pulse = Mathf.Repeat(Time.time * 1.25f + i * .22f, 1);
                streaks[i].localPosition = origins[i] + new Vector3(pulse * .25f, pulse * .87f, 0);
                streaks[i].localScale = new Vector3(1.40f + pulse * .92f, .10f + Mathf.Sin(pulse * Mathf.PI) * .22f, 1);
            }
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (!other.TryGetComponent<OctoPlayer>(out var octo) || !octo.AcceptsInput)
                return;
            PhysicsTicks++;
            octo.body.AddForce(acceleration * octo.body.mass);
        }
    }
}
