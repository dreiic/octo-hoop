using UnityEngine;

namespace OctoHook.Production
{
    /// <summary>
    /// Phase-3 hook that gives way if Octo hangs on too long: it shakes and flashes as a warning,
    /// then drops the rope. It grows back after a few seconds so a revive never lands on a missing hook.
    /// </summary>
    [RequireComponent(typeof(HookAnchor))]
    public sealed class CrumblingHook2D : MonoBehaviour
    {
        [SerializeField, Min(.5f)] float holdSeconds = 2f;
        [SerializeField, Min(0)] float warnSeconds = .8f;
        [SerializeField, Min(.5f)] float regrowSeconds = 3.5f;
        [SerializeField] Color crackedTint = new Color(.93f, .62f, .44f, 1f);
        [SerializeField] Color warningTint = new Color(1f, .32f, .25f, 1f);
        HookAnchor anchor;
        SpriteRenderer art;
        Vector3 artHome;
        Color artColor;
        PlayerBridge player;
        float latchedAt = -1f, brokeAt;
        bool broken;

        public float HoldSeconds => holdSeconds;

        public void Configure(float hold) => holdSeconds = Mathf.Max(.5f, hold);

        void Awake()
        {
            anchor = GetComponent<HookAnchor>();
            foreach (var renderer in GetComponentsInChildren<SpriteRenderer>(true))
                if (anchor.cue == null || renderer != anchor.cue) { art = renderer; break; }
            if (art != null)
            {
                artHome = art.transform.localPosition;
                // Always readable as fragile, even before it is grabbed.
                artColor = Color.Lerp(art.color, crackedTint, .5f);
                art.color = artColor;
            }
        }

        void Start()
        {
            var game = GameManager.Instance;
            if (game != null && game.Player != null) Bind(game.Player);
        }

        void Bind(PlayerBridge bridge)
        {
            player = bridge;
            player.Latched += Latched;
            player.Released += Released;
            player.ForceReleaseRequested += Released;
        }

        void Latched(Transform hook)
        {
            if (hook == transform && !broken) latchedAt = Time.time;
        }

        void Released()
        {
            if (latchedAt < 0) return;
            latchedAt = -1f;
            Settle();
        }

        void Update()
        {
            if (broken)
            {
                if (Time.time - brokeAt >= regrowSeconds) Regrow();
                return;
            }
            if (latchedAt < 0 || art == null) return;
            float held = Time.time - latchedAt;
            float warn = Mathf.InverseLerp(holdSeconds - warnSeconds, holdSeconds, held);
            if (warn > 0)
            {
                art.transform.localPosition = artHome + (Vector3)(Random.insideUnitCircle * (.07f * warn));
                float flash = Mathf.PingPong(held * 12f, 1f);
                art.color = Color.Lerp(artColor, warningTint, warn * flash);
            }
            if (held >= holdSeconds) Break();
        }

        void Break()
        {
            broken = true;
            brokeAt = Time.time;
            latchedAt = -1f;
            // A disabled anchor is unreachable, and OctoPlayer drops any rope attached to it.
            anchor.enabled = false;
            SetVisible(false);
        }

        /// <summary>Instantly repairs the hook (used by revive).</summary>
        public void Restore()
        {
            latchedAt = -1f;
            if (broken) Regrow(); else Settle();
        }

        void Regrow()
        {
            broken = false;
            anchor.enabled = true;
            SetVisible(true);
            Settle();
        }

        void Settle()
        {
            if (art == null) return;
            art.transform.localPosition = artHome;
            art.color = artColor;
        }

        void SetVisible(bool visible)
        {
            foreach (var renderer in GetComponentsInChildren<SpriteRenderer>(true)) renderer.enabled = visible;
        }

        void OnDestroy()
        {
            if (player == null) return;
            player.Latched -= Latched;
            player.Released -= Released;
            player.ForceReleaseRequested -= Released;
        }
    }
}
