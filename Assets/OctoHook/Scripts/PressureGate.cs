using UnityEngine;

namespace OctoHook
{
    public sealed class PressureGate : MonoBehaviour
    {
        public Transform keyCap;
        public Transform shutter;
        public Collider2D barrier;
        public SpriteRenderer lamp;
        public Vector2 opening = new(0, 1.9f);
        Vector3 capStart;
        Vector3 shutterStart;
        float travel;
        public bool Open { get; private set; }

        void Awake()
        {
            capStart = keyCap.localPosition;
            shutterStart = shutter.localPosition;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (Open || !other.TryGetComponent<OctoPlayer>(out var octo) || !octo.AcceptsInput)
                return;
            Open = true;
            barrier.enabled = false;
            lamp.color = new Color(.43f, 1f, .76f);
            octo.game.SwitchOpened(transform.position);
        }

        void Update()
        {
            if (!Open)
                return;
            travel = Mathf.MoveTowards(travel, 1, Time.deltaTime * 4.2f);
            float eased = Mathf.SmoothStep(0, 1, travel);
            keyCap.localPosition = capStart + Vector3.down * (.12f * eased);
            shutter.localPosition = shutterStart + (Vector3)opening * eased;
        }
    }
}
