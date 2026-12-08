using UnityEngine;

namespace OctoHook
{
    public sealed class PortraitFrame : MonoBehaviour
    {
        public Camera view;
        public RectTransform safe;
        public SpriteRenderer background;
        public OctoPlayer follow;
        public float followStart;
        public float followEnd;
        Vector3 velocity;
        public float levelWidth = 8.55f;
        public float minimumHeight = 13.4f;
        int width;
        int height;
        Rect area;
        Canvas canvas;
        Rect viewport;

        public void StepFollow(float dt)
        {
            if (follow == null || followEnd <= followStart) return;
            float look = Mathf.Clamp(follow.body.linearVelocity.x * .13f, 0, 1);
            float next = Mathf.Clamp(follow.body.position.x + look - .2f, followStart, followEnd);
            Vector3 at = view.transform.position;
            view.transform.position = Vector3.SmoothDamp(at, new Vector3(next, at.y, at.z),
                ref velocity, .28f, 9, dt);
        }
        void LateUpdate()
        {
            StepFollow(Time.deltaTime);
            if (canvas == null && safe != null) canvas = safe.GetComponentInParent<Canvas>();
            Rect canvasViewport = canvas != null ? canvas.pixelRect : new Rect(0, 0, Screen.width, Screen.height);
            if (width == Screen.width && height == Screen.height && area == Screen.safeArea && viewport == canvasViewport)
                return;
            viewport = canvasViewport;
            width = Mathf.Max(1, Screen.width);
            height = Mathf.Max(1, Screen.height);
            area = Screen.safeArea;
            view.orthographicSize = Mathf.Max(minimumHeight, levelWidth * height / width) * .5f;
            if (safe != null)
                Production.SafeAreaFitter.ApplyAnchors(safe, viewport.width > 0 && viewport.height > 0 ?
                    viewport : new Rect(0, 0, width, height), area);

            var artSize = background.sprite.bounds.size;
            float visibleHeight = 2 * view.orthographicSize;
            float scale = Mathf.Max(visibleHeight / artSize.y, visibleHeight * width / height / artSize.x);
            background.transform.localScale = Vector3.one * scale;
            background.transform.localPosition = new Vector3(0, (visibleHeight - artSize.y * scale) * .5f, 10);
        }
    }
}
