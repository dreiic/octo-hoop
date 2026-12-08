using PrimeTween;
using UnityEngine;

namespace OctoHook
{
    public sealed class ArcadeHomeMotion : MonoBehaviour
    {
        RectTransform logo, grip, hook, actions;
        Vector3 logoScale;
        Vector2 gripPosition, actionPosition;
        Quaternion gripRotation;
        Tween sway, logoArrival, actionArrival, waterMotion;
        RectTransform water;
        Vector3 waterScale;
        bool wired;

        void Awake()
        {
            logo = transform.Find("Wordmark") as RectTransform;
            grip = transform.Find("Illustration/Grip") as RectTransform;
            hook = transform.Find("Illustration/WallHook") as RectTransform;
            actions = transform.Find("Home actions") as RectTransform;
            water = transform.Find("Kitchen counter and glass/Water") as RectTransform;
            wired = logo != null && grip != null && hook != null && actions != null;
            if (!wired) return;
            logoScale = logo.localScale;
            gripRotation = grip.localRotation;
            gripPosition = grip.anchoredPosition;
            actionPosition = actions.anchoredPosition;
            if (water != null) waterScale = water.localScale;
        }

        void OnEnable()
        {
            if (!wired) return;
            logo.localScale = logoScale * .89f;
            actions.anchoredPosition = actionPosition + Vector2.down * 18f;
            logoArrival = Tween.Scale(logo, logoScale, .43f, Ease.OutBack, useUnscaledTime: true);
            actionArrival = Tween.UIAnchoredPosition(actions, actionPosition, .39f, Ease.OutCubic,
                startDelay: .09f, useUnscaledTime: true);
            sway = Tween.Custom(this, -3f, 3f, 1.4f, (target, angle) => target.Swing(angle),
                Ease.InOutSine, cycles: -1, cycleMode: CycleMode.Yoyo, useUnscaledTime: true);
            if (water != null)
                waterMotion = Tween.Scale(water, Vector3.Scale(waterScale, new Vector3(1.08f, .86f, 1f)),
                    .92f, Ease.InOutSine, cycles: -1, cycleMode: CycleMode.Yoyo, useUnscaledTime: true);
        }

        void Swing(float angle)
        {
            var rotation = Quaternion.Euler(0, 0, angle);
            Vector2 pivot = hook.anchoredPosition + hook.rect.center - gripPosition;
            grip.localRotation = gripRotation * rotation;
            grip.anchoredPosition = gripPosition + pivot - (Vector2)(rotation * pivot);
        }

        void OnDisable()
        {
            if (sway.isAlive) sway.Stop();
            if (logoArrival.isAlive) logoArrival.Stop();
            if (actionArrival.isAlive) actionArrival.Stop();
            if (waterMotion.isAlive) waterMotion.Stop();
            if (!wired) return;
            logo.localScale = logoScale;
            grip.localRotation = gripRotation;
            grip.anchoredPosition = gripPosition;
            actions.anchoredPosition = actionPosition;
            if (water != null) water.localScale = waterScale;
        }
    }
}
