using PrimeTween;
using UnityEngine;

namespace OctoHook
{
    public sealed class OctoPose : MonoBehaviour, Production.IPlayerTint
    {
        public enum Pose { Idle, Grip, Flight, Launch, Land, Cheer }
        public SpriteRenderer first;
        public SpriteRenderer second;
        public Sprite[] frames;
        public Vector2 gripArm = new(.44f, .25f);

        Color tint = Color.white;
        Pose showing;
        SpriteRenderer current, previous;
        Tween transition;
        float blend = 1f;

        public void SetTint(Color color)
        {
            tint = color;
            if (current != null) ApplyBlend(blend);
        }

        void Awake()
        {
            current = first;
            previous = second;
            ApplyBlend(1f);
        }

        public void Show(Pose pose)
        {
            if (pose == showing) return;
            if (transition.isAlive) transition.Stop();
            showing = pose;
            (current, previous) = (previous, current);
            current.sprite = frames[(int)pose];
            ApplyBlend(0);
            float duration = pose == Pose.Grip ? .09f : pose == Pose.Launch ? .075f : .14f;
            transition = Tween.Custom(this, 0f, 1f, duration,
                (target, value) => target.ApplyBlend(value), Ease.OutCubic);
        }

        void ApplyBlend(float value)
        {
            blend = value;
            var fade = tint;
            fade.a = value * tint.a;
            current.color = fade;
            fade.a = (1f - value) * tint.a;
            previous.color = fade;
        }

        void OnDisable()
        {
            if (transition.isAlive) transition.Stop();
            if (current != null) ApplyBlend(1f);
        }
    }
}
