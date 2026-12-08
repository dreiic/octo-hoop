using System.Collections;
using UnityEngine;

namespace OctoHook.Production
{
    [RequireComponent(typeof(Camera))]
    public sealed class DynamicCamera2D : MonoBehaviour
    {
        [SerializeField] Rigidbody2D target;
        [SerializeField] float followDamping = .2f;
        [SerializeField] Vector2 velocityLookAhead = new Vector2(.3f, .1f);
        [SerializeField] float baseSize = 6.5f;
        [SerializeField] float leadingOffset = 2.1f;
        [SerializeField] float minimumWorldWidth = 12f;
        [SerializeField] float fastSize = 9f;
        [SerializeField] float fastSpeed = 14f;
        [SerializeField] float shakeStrength = .18f;
        [SerializeField] float traumaDecay = 1.8f;
        Camera view;
        PlayerBridge boundPlayer;
        Vector3 position, smoothing;
        float trauma;
        bool stopping;
        readonly object hitStopOwner = new object();
        void Awake() { view = GetComponent<Camera>(); view.orthographic = true; position = transform.position; }
        void Start()
        {
            if (GameManager.Instance != null) { GameManager.Instance.PlayerBound += Bind; if (GameManager.Instance.Player != null) Bind(GameManager.Instance.Player); }
        }
        void Bind(PlayerBridge player)
        {
            if (boundPlayer != null) boundPlayer.Positioned -= Snap;
            boundPlayer = player;
            target = player.Body;
            boundPlayer.Positioned += Snap;
            Snap(target.position);
        }

        void Snap(Vector2 worldPoint)
        {
            smoothing = Vector3.zero;
            trauma = 0;
            position = new Vector3(worldPoint.x + leadingOffset, worldPoint.y + .6f, position.z);
            transform.position = position;
            view.orthographicSize = MinimumSize(baseSize);
        }

        float MinimumSize(float size) => Mathf.Max(size, minimumWorldWidth * .5f / Mathf.Max(.1f, view.aspect));
        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (target != null)
            {
#if UNITY_6000_0_OR_NEWER
                Vector2 velocity = target.linearVelocity;
#else
                Vector2 velocity = target.velocity;
#endif
                Vector2 look = Vector2.Scale(velocity, velocityLookAhead);
                Vector3 destination = new Vector3(target.position.x + leadingOffset + look.x, target.position.y + .6f + look.y, position.z);
                position = Vector3.SmoothDamp(position, destination, ref smoothing, followDamping, Mathf.Infinity, dt);
                float zoom = Mathf.Lerp(baseSize, fastSize, Mathf.Clamp01(velocity.magnitude / fastSpeed));
                zoom = MinimumSize(zoom);
                view.orthographicSize = Mathf.Lerp(view.orthographicSize, zoom, 1 - Mathf.Exp(-dt * 3));
            }
            trauma = Mathf.Max(0, trauma - dt * traumaDecay);
            float strength = trauma * trauma * shakeStrength;
            float x = Mathf.PerlinNoise(Time.unscaledTime * 37, 0) * 2 - 1;
            float y = Mathf.PerlinNoise(0, Time.unscaledTime * 43) * 2 - 1;
            transform.position = position + new Vector3(x, y, 0) * strength;
        }
        public void AddTrauma(float amount) => trauma = Mathf.Clamp01(trauma + Mathf.Max(0, amount));
        public void TriggerHitStop(float duration)
        {
            if (stopping || Time.timeScale == 0) return;
            StartCoroutine(HitStop(Mathf.Clamp(duration, 1f / 60f, 2f / 60f)));
        }
        IEnumerator HitStop(float seconds)
        {
            stopping = true; PlaybackGate.Set(hitStopOwner, 0);
            yield return new WaitForSecondsRealtime(seconds);
            PlaybackGate.Release(hitStopOwner); stopping = false;
        }
        void OnDisable() { StopAllCoroutines(); PlaybackGate.Release(hitStopOwner); stopping = false; }
        void OnDestroy()
        {
            if (boundPlayer != null) boundPlayer.Positioned -= Snap;
            if (GameManager.Instance != null) GameManager.Instance.PlayerBound -= Bind;
        }
    }
}
