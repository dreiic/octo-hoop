using PrimeTween;
using UnityEngine;

namespace OctoHook
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class ArcadePanelMotion : MonoBehaviour
    {
        CanvasGroup group;
        Tween fade, scale;
        Vector3 restingScale;
        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            restingScale = transform.localScale;
        }

        void OnEnable()
        {
            group.alpha = 0;
            transform.localScale = restingScale * .978f;
            fade = Tween.Alpha(group, 1f, .17f, Ease.OutCubic, useUnscaledTime: true);
            scale = Tween.Scale(transform, restingScale, .22f, Ease.OutCubic, useUnscaledTime: true);
        }

        void OnDisable()
        {
            if (fade.isAlive) fade.Stop();
            if (scale.isAlive) scale.Stop();
            if (group == null) return;
            group.alpha = 1;
            transform.localScale = restingScale;
        }
    }
}
