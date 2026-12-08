using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace OctoHook
{
    [DefaultExecutionOrder(-100)]
    public sealed class OctoControl : MonoBehaviour
    {
        public OctoPlayer player;
        public EventSystem events;
        readonly List<RaycastResult> hits = new();
        readonly Queue<bool> pending = new();
        UnityEngine.InputSystem.InputAction mousePress;
        int? fingerIndex;
        bool mouseHeld, gameplayHeld;
        float bufferedUntil = float.NegativeInfinity;
        const float LegacyBuffer = .22f;

        void Awake()
        {
            mousePress = new UnityEngine.InputSystem.InputAction("OctoHold", UnityEngine.InputSystem.InputActionType.Button, "<Mouse>/leftButton");
            mousePress.performed += MouseDown;
            mousePress.canceled += MouseUp;
        }
        void OnEnable()
        {
            UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.Enable();
            UnityEngine.InputSystem.EnhancedTouch.Touch.onFingerDown += FingerDown;
            UnityEngine.InputSystem.EnhancedTouch.Touch.onFingerUp += FingerUp;
            mousePress.Enable();
        }
        void OnDisable()
        {
            UnityEngine.InputSystem.EnhancedTouch.Touch.onFingerDown -= FingerDown;
            UnityEngine.InputSystem.EnhancedTouch.Touch.onFingerUp -= FingerUp;
            mousePress.Disable();
            Cancel();
            UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.Disable();
        }
        void OnDestroy() => mousePress?.Dispose();
        void OnApplicationFocus(bool focused) { if (!focused) Cancel(); }
        void OnApplicationPause(bool paused) { if (paused) Cancel(); }
        void MouseDown(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (fingerIndex.HasValue || !player.AcceptsInput) return;
            mouseHeld = true;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && !OverUi(mouse.position.ReadValue())) pending.Enqueue(true);
        }
        void MouseUp(UnityEngine.InputSystem.InputAction.CallbackContext context)
        {
            if (!mouseHeld) return;
            mouseHeld = false;
            pending.Enqueue(false);
        }
        void FingerDown(UnityEngine.InputSystem.EnhancedTouch.Finger finger)
        {
            if (fingerIndex.HasValue || mouseHeld || !player.AcceptsInput) return;
            fingerIndex = finger.index;
            if (!OverUi(finger.currentTouch.screenPosition)) pending.Enqueue(true);
        }
        void FingerUp(UnityEngine.InputSystem.EnhancedTouch.Finger finger)
        {
            if (fingerIndex != finger.index) return;
            fingerIndex = null;
            pending.Enqueue(false);
        }
        void FixedUpdate()
        {
            if (!player.AcceptsInput) { Cancel(); return; }
            while (pending.Count > 0)
            {
                gameplayHeld = pending.Dequeue();
                if (gameplayHeld)
                    bufferedUntil = Time.unscaledTime + (player.PhysicsProfile != null ? player.PhysicsProfile.Buffer : LegacyBuffer);
                else
                {
                    bufferedUntil = float.NegativeInfinity;
                    player.Release();
                }
            }
            if (gameplayHeld && Time.unscaledTime <= bufferedUntil)
            {
                player.RefreshTarget();
                if (player.TryAttach()) bufferedUntil = float.NegativeInfinity;
            }
        }
        public void Cancel()
        {
            pending.Clear();
            bufferedUntil = float.NegativeInfinity;
            fingerIndex = null;
            mouseHeld = gameplayHeld = false;
            if (player != null) player.Release();
        }
        bool OverUi(Vector2 position)
        {
            if (events == null) return false;
            hits.Clear();
            events.RaycastAll(new PointerEventData(events) { position = position }, hits);
            return hits.Count > 0;
        }
    }
}
