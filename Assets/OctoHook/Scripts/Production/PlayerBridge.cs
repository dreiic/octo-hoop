using System;
using UnityEngine;

namespace OctoHook.Production
{
    public interface IPlayerTint
    {
        void SetTint(Color color);
    }

    public interface IPlayerMotor
    {
        void SetInputAllowed(bool allowed);
        void ReleaseHook();
        void SetPose(Vector2 position, Vector2 velocity);
        void Launch(Vector2 velocity);
    }
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerBridge : MonoBehaviour
    {
        [SerializeField] Rigidbody2D body;
        [SerializeField] Transform visual;
        [SerializeField] MonoBehaviour motorComponent;
        IPlayerMotor motor;
        bool defeated;
        public Rigidbody2D Body => body;
        public Transform Visual => visual;
        public bool InputAllowed { get; private set; }
        public Transform ActiveHook { get; private set; }
        public Transform LastHook { get; private set; }
        public Vector2 LastHookPoint { get; private set; }
        public string BoostToken { get; private set; }
        public event Action<Transform> Latched;
        public event Action Released;
        /// <summary>Well-timed release; argument is timing quality 0..1.</summary>
        public event Action<float> ReleaseBoosted;
        public event Action Grounded;
        public event Action Died;
        public event Action Finished;
        public event Action<int> CoinCollected;
        public event Action<Vector2> Bounced;
        public event Action<Vector2> Positioned;
        public event Action<bool> InputChanged;
        public event Action ForceReleaseRequested;
        void Awake()
        {
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (visual == null) visual = transform;
            motor = motorComponent as IPlayerMotor;
        }
        public void SetInputAllowed(bool allowed)
        {
            InputAllowed = allowed;
            motor?.SetInputAllowed(allowed);
            InputChanged?.Invoke(allowed);
            if (!allowed) { motor?.ReleaseHook(); ForceReleaseRequested?.Invoke(); }
        }
        public bool CanLatch(Transform anchor)
        {
            if (!InputAllowed || anchor == null) return false;
            var hook = anchor.GetComponent<SwingHook2D>();
            return hook == null || string.IsNullOrEmpty(hook.RequiredBoost) || hook.RequiredBoost == BoostToken;
        }
        public void NotifyLatch(Transform anchor)
        {
            if (!CanLatch(anchor)) return;
            ActiveHook = LastHook = anchor;
            LastHookPoint = anchor.position;
            Latched?.Invoke(anchor);
        }
        public void NotifyRelease()
        {
            ActiveHook = null;
            if (InputAllowed) Released?.Invoke();
        }
        public void NotifyReleaseBoost(float quality) { if (InputAllowed) ReleaseBoosted?.Invoke(quality); }
        public void NotifyGrounded() { if (InputAllowed) Grounded?.Invoke(); }
        public void NotifyCoin(int amount) { if (InputAllowed && amount > 0) CoinCollected?.Invoke(amount); }
        public void NotifyDeath() { if (!InputAllowed || defeated) return; defeated = true; Died?.Invoke(); }
        public void NotifyFinish() { if (InputAllowed && !defeated) Finished?.Invoke(); }
        public void ApplyBumper(Vector2 velocity, string token)
        {
            if (!InputAllowed) return;
            BoostToken = token;
            motor?.ReleaseHook(); ForceReleaseRequested?.Invoke();
            if (motor != null) motor.Launch(velocity);
            else SetVelocity(velocity);
            Bounced?.Invoke(body.position);
        }
        public void ResetAttempt(Vector2 position)
        {
            defeated = false;
            ActiveHook = LastHook = null;
            LastHookPoint = position;
            BoostToken = null;
            ResetPose(position);
        }

        public void Revive(Vector2 position)
        {
            defeated = false;
            ResetPose(position);
        }

        void ResetPose(Vector2 position)
        {
            motor?.ReleaseHook();
            ForceReleaseRequested?.Invoke();
            if (motor != null) motor.SetPose(position, Vector2.zero);
            else
            {
                body.position = position;
                SetVelocity(Vector2.zero);
                body.angularVelocity = 0;
            }
            Positioned?.Invoke(position);
        }
        void SetVelocity(Vector2 value)
        {
#if UNITY_6000_0_OR_NEWER
            body.linearVelocity = value;
#else
            body.velocity = value;
#endif
        }
        void OnCollisionEnter2D(Collision2D collision)
        {
            for (int i = 0; i < collision.contactCount; i++)
                if (collision.GetContact(i).normal.y > .5f) { NotifyGrounded(); break; }
        }
    }
}
