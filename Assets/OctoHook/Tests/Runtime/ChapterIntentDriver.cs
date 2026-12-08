using UnityEngine;
using OctoHook.Generation;

namespace OctoHook.EditorGeneration
{
    [DefaultExecutionOrder(-75)]
    public sealed class ChapterIntentDriver : MonoBehaviour
    {
        OctoGame game;
        LevelDefinition level;
        int segment, holdAge, flightAge, pressAge, ticks;
        bool awaiting = true;
        public string Error { get; private set; }
        public void Initialize(OctoGame value, LevelDefinition definition)
        {
            game = value;
            level = definition;
            game.controls.enabled = false;
        }
        void FixedUpdate()
        {
            if (game == null || !game.Playing || Error != null) return;
            var player = game.player;
            if (++ticks > 800) { Error = "Runtime intent replay exceeded its fixed-tick budget"; return; }
            player.RefreshTarget();
            if (awaiting)
            {
                if (segment == 0 || flightAge >= level.validation.catchDelayTicks)
                {
                    if (player.TryAttach())
                    {
                        if (player.Attached != player.anchors[segment]) { Error = "Runtime highlighted hook disagreed with the validated route"; return; }
                        awaiting = false;
                        holdAge = 0;
                    }
                    else if (++pressAge > Mathf.CeilToInt(player.PhysicsProfile.Buffer / Time.fixedDeltaTime)) { Error = "Runtime catch buffer expired"; return; }
                }
                flightAge++;
            }
            else if (segment < level.validation.holdTicks.Length && holdAge++ >= level.validation.holdTicks[segment])
            {
                player.Release();
                segment++;
                flightAge = pressAge = 0;
                awaiting = segment < level.validation.holdTicks.Length;
            }
        }
    }
}
