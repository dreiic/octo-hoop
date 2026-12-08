using PrimeTween;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OctoHook
{
    [RequireComponent(typeof(Button))]
    public sealed class ArcadeButtonMotion : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, ISubmitHandler
    {
        public RectTransform face;
        public RectTransform shadow;
        [Min(0)] public float pressDepth = 6;
        Vector2 restPosition;
        Vector3 restScale;
        Tween movement, scale;
        Button button;
        bool initialized;

        void Awake()
        {
            button = GetComponent<Button>();
            Initialize();
        }

        void Initialize()
        {
            if (initialized || face == null) return;
            restPosition = face.anchoredPosition;
            restScale = face.localScale;
            initialized = true;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && button.IsInteractable())
                Push(true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                Push(false);
        }

        public void OnPointerExit(PointerEventData eventData) => Push(false);

        public void OnSubmit(BaseEventData eventData)
        {
            if (face == null || !isActiveAndEnabled || !button.IsInteractable()) return;
            Push(true);
            scale.OnComplete(this, target => target.Push(false));
        }

        void Push(bool pressed)
        {
            if (face == null || !isActiveAndEnabled) return;
            Initialize();
            if (movement.isAlive) movement.Stop();
            if (scale.isAlive) scale.Stop();
            float duration = pressed ? .075f : .19f;
            var ease = pressed ? Ease.OutQuad : Ease.OutBack;
            movement = Tween.UIAnchoredPosition(face, restPosition + Vector2.down * (pressed ? pressDepth : 0),
                duration, ease, useUnscaledTime: true);
            scale = Tween.Scale(face, restScale * (pressed ? .969f : 1), duration, ease, useUnscaledTime: true);
        }

        void OnDisable()
        {
            if (movement.isAlive) movement.Stop();
            if (scale.isAlive) scale.Stop();
            if (!initialized || face == null) return;
            face.anchoredPosition = restPosition;
            face.localScale = restScale;
        }
    }
}
