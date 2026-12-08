using UnityEngine;

namespace OctoHook
{
    public sealed class ReboundPad : MonoBehaviour
    {
        public Transform cushion;
        public float verticalSpeed = 5.8f;
        public float forwardSpeed = 3.7f;
        public int Bounces { get; private set; }
        float squash;

        void LateUpdate()
        {
            squash = Mathf.MoveTowards(squash, 0, Time.deltaTime * 3.1f);
            cushion.localScale = new Vector3(1f + squash * .15f, 1f - squash, 1);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent<OctoPlayer>(out var player) || !player.AcceptsInput ||
                player.body.position.y < transform.position.y || player.body.linearVelocity.y > -.35f)
                return;

            var velocity = player.body.linearVelocity;
            player.Launch(new Vector2(Mathf.Max(forwardSpeed, velocity.x * .90f), verticalSpeed));
            player.game.Bounce(transform.position);
            squash = .52f;
            Bounces++;
        }
    }
}
