using System;
using UnityEngine;

namespace OctoHook.Production
{
    /// <summary>Endless-only swing tuning, kept off OctoPhysicsProfile so campaign validation stays intact.</summary>
    [Serializable]
    public sealed class SwingFeel
    {
        [Header("Release boost")]
        [Tooltip("Speed multiplier for a release at the edge of the good window.")]
        [Range(1f, 1.3f)] public float minBoost = 1.1f;
        [Tooltip("Speed multiplier for a release at the ideal angle.")]
        [Range(1f, 1.3f)] public float maxBoost = 1.2f;
        [Tooltip("Ideal flight angle above horizontal at the moment of release, in degrees.")]
        [Range(10f, 80f)] public float idealReleaseAngle = 45f;
        [Tooltip("How far (degrees) from the ideal angle a release still earns a boost.")]
        [Range(5f, 60f)] public float angleTolerance = 32f;
        [Min(0)] public float minBoostSpeed = 3.5f;
        [Tooltip("A boost may exceed the safety speed by this factor for a moment.")]
        [Range(1f, 1.5f)] public float boostSpeedCapScale = 1.2f;
        [Min(0)] public float boostCapSeconds = .6f;
        [Header("Rope pull")]
        [Tooltip("Ropes longer than this fraction of hook reach are slowly reeled in.")]
        [Range(.5f, 1f)] public float reelInFraction = .8f;
        [Min(0)] public float reelInSpeed = 1.1f;
    }

    [RequireComponent(typeof(OctoPlayer), typeof(PlayerBridge))]
    public sealed class OctoMotorBridge : MonoBehaviour, IPlayerMotor
    {
        [SerializeField] LevelGenerator generator;
        [SerializeField] OctoPhysicsProfile physicsProfile;
        [SerializeField] SwingFeel feel = new SwingFeel();
        OctoPlayer player;
        OctoControl controls;
        PlayerBridge bridge;
        float swingGravity;

        void Awake()
        {
            player = GetComponent<OctoPlayer>();
            controls = GetComponent<OctoControl>();
            bridge = GetComponent<PlayerBridge>();
            player.BindProduction(bridge);
            bridge.Latched += BeginSwing;
            generator.HooksChanged += RefreshHooks;
        }

        public void SetInputAllowed(bool allowed)
        {
            if (!allowed) controls?.Cancel();
        }

        public void ReleaseHook() => player.Release();

        void RefreshHooks()
        {
            var hooks = new HookAnchor[generator.Hooks.Count];
            for (int i = 0; i < hooks.Length; i++)
            {
                var anchor = generator.Hooks[i].GetComponent<HookAnchor>();
                if (anchor != null && anchor.TryGetComponent<Rigidbody2D>(out var movingBody))
                    anchor.movingBody = movingBody;
                hooks[i] = anchor;
            }
            player.anchors = hooks;
        }

        public void SetPose(Vector2 position, Vector2 velocity)
        {
            RefreshHooks();
            player.ConfigurePhysics(physicsProfile, default);
            player.reach = generator.MaxRopeLength;
            player.Feel = feel;
            swingGravity = player.body.gravityScale;
            if (position == generator.StartPoint)
                player.body.gravityScale = 0;
            player.body.position = position;
            player.body.rotation = 0;
#if UNITY_6000_0_OR_NEWER
            player.body.linearVelocity = velocity;
#else
            player.body.velocity = velocity;
#endif
        }

        void BeginSwing(Transform hook) => player.body.gravityScale = swingGravity;

        public void Launch(Vector2 velocity)
        {
            player.body.gravityScale = swingGravity;
            player.Launch(velocity);
        }

        void OnDestroy()
        {
            if (bridge != null) bridge.Latched -= BeginSwing;
            if (generator != null) generator.HooksChanged -= RefreshHooks;
        }
    }
}
