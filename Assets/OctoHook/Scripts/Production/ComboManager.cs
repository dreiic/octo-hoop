using System;
using UnityEngine;

namespace OctoHook.Production
{
    public sealed class ComboManager : MonoBehaviour
    {
        public int Count { get; private set; }
        public int Best { get; private set; }
        public int Multiplier => Count >= 5 ? 5 : Count >= 3 ? 3 : Count >= 2 ? 2 : 1;
        public bool Fever => Count >= 5;
        Transform last;
        public event Action<int, int> Changed;
        public event Action<string> Popup;
        public void ResetAttempt() { Count = Best = 0; last = null; Changed?.Invoke(0, 1); }
        public void Latch(Transform hook)
        {
            if (hook == null || hook == last) return;
            last = hook; Count++; Best = Mathf.Max(Best, Count);
            Changed?.Invoke(Count, Multiplier);
            if (Count == 2 || Count == 3) Popup?.Invoke("x" + Multiplier);
            if (Count == 5) Popup?.Invoke("FEVER!");
        }
        public void Ground() { Count = 0; last = null; Changed?.Invoke(0, 1); }
        public int BonusValue(int value) => Mathf.Max(0, value) * Multiplier;
        public int Stars(int collected, int possible, float elapsed, float parSeconds)
        {
            float ratio = possible > 0 ? Mathf.Clamp01((float)collected / possible) : 1;
            if (ratio >= .85f && (Best >= 5 || elapsed <= parSeconds)) return 3;
            if (ratio >= .55f && (Best >= 3 || elapsed <= parSeconds * 1.5f)) return 2;
            return 1;
        }
    }
}
