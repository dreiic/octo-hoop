using UnityEngine;

namespace OctoHook.Production
{
    public sealed class JuiceAndHaptics : MonoBehaviour
    {
        [SerializeField] PlayerBridge player;
        [SerializeField] DynamicCamera2D cameraEffects;
        [SerializeField] ParticleSystem hookBurst, releaseBurst, bounceBurst, finishConfetti;
        [Tooltip("Optional dedicated ink systems; fall back to the release/bounce bursts when empty.")]
        [SerializeField] ParticleSystem inkBurst, deathBurst;
        [SerializeField] Color inkColor = new Color(.16f, .12f, .27f, 1f);
        [SerializeField, Range(0, 1)] float deathTrauma = .7f;
        [SerializeField] float stretchPerSpeed = .012f;
        Transform visual;
        Vector3 originalScale;
        float squash;
        bool bound;
        void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.PlayerBound += Bind;
                if (player == null) player = GameManager.Instance.Player;
            }
            if (player != null) Bind(player);
        }
        void Bind(PlayerBridge bridge)
        {
            Unbind(); player = bridge;
            visual = player.Visual != player.transform ? player.Visual : null;
            originalScale = visual != null ? visual.localScale : Vector3.one;
            player.Latched += Latch; player.Released += Release; player.Bounced += Bounce; player.Finished += Finish; player.CoinCollected += Coin;
            player.ReleaseBoosted += Boost; player.Died += Death;
            bound = true;
        }
        void LateUpdate()
        {
            if (player == null || visual == null) return;
#if UNITY_6000_0_OR_NEWER
            float speed = player.Body.linearVelocity.magnitude;
#else
            float speed = player.Body.velocity.magnitude;
#endif
            squash = Mathf.MoveTowards(squash, 0, Time.deltaTime * 3);
            float stretch = Mathf.Clamp(speed * stretchPerSpeed, 0, .2f);
            Vector3 desired = Vector3.Scale(originalScale, new Vector3(1 + squash - stretch * .5f, 1 - squash + stretch, 1));
            visual.localScale = Vector3.Lerp(visual.localScale, desired, 1 - Mathf.Exp(-Time.deltaTime * 14));
        }
        void Latch(Transform hook) { Burst(hookBurst, hook.position, 6); OctoHaptics.Play(HapticCue.Grab); }
        void Release() { Burst(releaseBurst, player.Body.position, 4); OctoHaptics.Play(HapticCue.Release); }
        void Bounce(Vector2 point)
        {
            squash = .2f; Burst(bounceBurst, point, 12); OctoHaptics.Play(HapticCue.Bounce);
            if (cameraEffects != null) { cameraEffects.AddTrauma(.25f); cameraEffects.TriggerHitStop(1f / 60f); }
        }
        void Boost(float quality)
        {
            Ink(inkBurst != null ? inkBurst : releaseBurst, player.Body.position, 10 + Mathf.RoundToInt(quality * 12));
            squash = -.12f;
            if (cameraEffects != null) cameraEffects.AddTrauma(.08f + .1f * quality);
            OctoHaptics.Play(HapticCue.Release);
        }
        void Death()
        {
            Ink(deathBurst != null ? deathBurst : bounceBurst, player.Body.position, 38);
            squash = .3f;
            if (cameraEffects != null) cameraEffects.AddTrauma(deathTrauma);
        }
        /// <summary>Emits ink-coloured particles at a point, keeping the system's own shape and speed.</summary>
        void Ink(ParticleSystem system, Vector2 point, int count)
        {
            if (system == null) return;
            system.transform.position = point;
            system.Emit(new ParticleSystem.EmitParams { startColor = inkColor, applyShapeToPosition = true }, Mathf.Max(0, count));
        }
        void Coin(int amount) => Burst(releaseBurst, player.Body.position, Mathf.Clamp(amount * 3, 3, 9));
        void Finish() { Burst(finishConfetti, player.Body.position, 35); OctoHaptics.Play(HapticCue.Success); }
        public void Burst(ParticleSystem system, Vector2 point, int count)
        {
            if (system == null) return;
            system.transform.position = point; system.Emit(Mathf.Max(0, count));
        }
        void Unbind()
        {
            if (!bound || player == null) return;
            player.Latched -= Latch; player.Released -= Release; player.Bounced -= Bounce; player.Finished -= Finish; player.CoinCollected -= Coin;
            player.ReleaseBoosted -= Boost; player.Died -= Death;
            if (visual != null) visual.localScale = originalScale;
            bound = false;
        }
        void OnDestroy() { Unbind(); if (GameManager.Instance != null) GameManager.Instance.PlayerBound -= Bind; }
    }
}
