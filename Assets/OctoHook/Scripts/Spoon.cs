using UnityEngine;

namespace OctoHook
{
    public sealed class Spoon : MonoBehaviour
    {
        public Transform pivot;
        public Transform landingTarget;
        public Vector2 launch = new(4f, 7f);
        [Min(.05f)] public float recovery = .45f;
        float launchedAt = float.NegativeInfinity;
        bool contacted;
        public int LaunchCount { get; private set; }
        public bool ManualSimulation { get; set; }
        float clock;
        void FixedUpdate() { if (!ManualSimulation) PhysicsStep(Time.fixedDeltaTime); }
        public void PhysicsStep(float dt)
        {
            clock += dt;
            AnimatePose();
        }

        void Update() => AnimatePose();
        void AnimatePose()
        {
            float t = (clock - launchedAt) / recovery;
float angle = t < 1 ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)) * 19 : 0;
            pivot.localRotation = Quaternion.Euler(0, 0, angle);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (contacted || clock < launchedAt + recovery ||
                !other.TryGetComponent<OctoPlayer>(out var player) || !player.AcceptsInput ||
                player.body.linearVelocity.y >= -.75f ||
player.body.position.y < transform.position.y + .08f)
                return;

            contacted = true;
            launchedAt = clock;
            LaunchCount++;
player.Launch(TakeoffVelocity(player.body));
            player.game.Bounce(player.body.position);
        }

        Vector2 TakeoffVelocity(Rigidbody2D body)
        {
            if (landingTarget == null)
                return launch;

            float gravity = -Physics2D.gravity.y * body.gravityScale;
            float verticalDistance = landingTarget.position.y - body.position.y;
            float discriminant = launch.y * launch.y - 2 * gravity * verticalDistance;
            if (gravity <= 0 || discriminant <= 0)
                return launch;

            float travelTime = (launch.y + Mathf.Sqrt(discriminant)) / gravity;
            float approachSpeed = (landingTarget.position.x - body.position.x) / travelTime;
            return new Vector2(Mathf.Clamp(approachSpeed, launch.x * .68f, launch.x * 1.38f), launch.y);
        }

        void OnTriggerExit2D(Collider2D other)
        {
            if (other.TryGetComponent<OctoPlayer>(out _))
                contacted = false;
        }
    }
}
