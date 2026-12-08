using UnityEngine;

namespace OctoHook
{
    [CreateAssetMenu(menuName = "Octo Hook/Physics Profile")]
    public sealed class OctoPhysicsProfile : ScriptableObject
    {
        [Header("Swing and flight")]
        [SerializeField, Min(.1f)] float gravityScale = 1.05f;
        [SerializeField, Min(.5f)] float hookReach = 4.75f;
        [SerializeField, Min(0)] float firstImpulse = 3.2f;
        [SerializeField, Min(0)] float assistance = 2.2f;
        [SerializeField, Min(.1f)] float assistedSpeed = 6.4f;
        [SerializeField, Min(1)] float safetySpeed = 13f;
        [Header("Input and forgiveness")]
        [SerializeField, Range(.02f, .5f)] float buffer = .22f;
        [SerializeField, Range(0, 1)] float selectionHysteresis = .3f;
        [SerializeField, Range(0, 2)] float releasedAnchorCooldown = .45f;
        [SerializeField, Min(.5f)] float strandedGrace = 2.5f;
        public float GravityScale => gravityScale;
        public float HookReach => hookReach;
        public float FirstImpulse => firstImpulse;
        public float Assistance => assistance;
        public float AssistedSpeed => assistedSpeed;
        public float SafetySpeed => safetySpeed;
        public float Buffer => buffer;
        public float SelectionHysteresis => selectionHysteresis;
        public float ReleasedAnchorCooldown => releasedAnchorCooldown;
        public float StrandedGrace => strandedGrace;
        public string Fingerprint
        {
            get
            {
                string json = JsonUtility.ToJson(this);
                uint hash = 2166136261;
                foreach (char character in json) hash = (hash ^ character) * 16777619;
                return hash.ToString("X8");
            }
        }
    }
}
