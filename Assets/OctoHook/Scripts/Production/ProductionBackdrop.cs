using UnityEngine;

namespace OctoHook.Production
{
    [ExecuteAlways]
    public sealed class ProductionBackdrop : MonoBehaviour
    {
        [SerializeField] SpriteRenderer art;
        Camera view;
        void LateUpdate()
        {
            if (art == null || art.sprite == null) return;
            if (view == null) view = GetComponentInParent<Camera>();
            if (view == null) return;
            var size = art.sprite.bounds.size;
            float visibleHeight = 2f * view.orthographicSize;
            float scale = Mathf.Max(visibleHeight / size.y, visibleHeight * view.aspect / size.x);
            transform.localScale = Vector3.one * scale;
            transform.localPosition = new Vector3(0, 0, 19);
        }
    }
}
