using UnityEngine;

namespace OctoHook
{
    public sealed class HookAnchor : MonoBehaviour
    {
        public Rigidbody2D movingBody;
        public SpriteRenderer cue;
        public float activeAfterX = -100;
        public float activeAboveY = -100;
        public Vector2 Point => transform.position;

        public void Highlight(bool selected)
        {
            cue.color = selected ? new Color(.19f, 1f, .91f, .9f) : new Color(.98f, .98f, .77f, .54f);
            float scale = selected ? .53f + Mathf.Sin(Time.time * 7) * .07f : .32f;
            cue.transform.localScale = Vector3.one * scale;
        }
    }
}
