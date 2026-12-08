using UnityEngine;

namespace OctoHook.Production
{
    [CreateAssetMenu(menuName = "Octo Hook/Production/Level Theme")]
    public sealed class LevelThemeData : ScriptableObject
    {
        [Header("Required gameplay prefabs")]
        [SerializeField] GameObject hookPrefab;
        [SerializeField] GameObject obstaclePrefab;
        [SerializeField] GameObject bumperPrefab;
        [SerializeField] GameObject coinPrefab;
        [SerializeField] GameObject startPlatformPrefab;
        [SerializeField] GameObject finishLinePrefab;
        [SerializeField] GameObject deathZonePrefab;
        [Header("Presentation")]
        [SerializeField] Color backgroundColor = new Color(.98f, .92f, .78f);
        [SerializeField] Color hookColor = new Color(.2f, .75f, .7f);
        [SerializeField] Color hazardColor = new Color(.9f, .28f, .22f);
        [SerializeField] Color coinColor = new Color(1f, .78f, .15f);
        public GameObject HookPrefab => hookPrefab;
        public GameObject ObstaclePrefab => obstaclePrefab;
        public GameObject BumperPrefab => bumperPrefab;
        public GameObject CoinPrefab => coinPrefab;
        public GameObject StartPlatformPrefab => startPlatformPrefab;
        public GameObject FinishLinePrefab => finishLinePrefab;
        public GameObject DeathZonePrefab => deathZonePrefab;
        public Color BackgroundColor => backgroundColor;
        public Color HookColor => hookColor;
        public Color HazardColor => hazardColor;
        public Color CoinColor => coinColor;
        public bool IsComplete => hookPrefab != null && obstaclePrefab != null && bumperPrefab != null
            && coinPrefab != null && startPlatformPrefab != null && finishLinePrefab != null && deathZonePrefab != null;
    }
}
