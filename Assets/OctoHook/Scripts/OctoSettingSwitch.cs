using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OctoHook
{
    public sealed class OctoSettingSwitch : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image track;
        [SerializeField] RectTransform knob;
        [SerializeField] TMP_Text label;

        public void Show(bool on, bool available = true)
        {
            button.interactable = available;
            on &= available;
            track.color = !available ? new Color32(228, 226, 215, 255) :
                on ? new Color32(36, 86, 82, 255) : new Color32(207, 199, 175, 255);
            knob.anchorMin = knob.anchorMax = new Vector2(on ? 1f : 0f, .5f);
            float inset = track.rectTransform.rect.height * .5f;
            knob.anchoredPosition = new Vector2(on ? -inset : inset, 0);
            label.color = available ? new Color32(24, 46, 48, 255) : new Color32(99, 113, 107, 255);
        }
    }
}
