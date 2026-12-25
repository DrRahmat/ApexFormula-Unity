using UnityEngine;

namespace ApexFormula
{
    /// <summary>
    /// Self-bootstrapping entry point for Apex Formula v2.0 AAA.
    /// Automatically provisions RaceGame and GameUI at runtime even in an empty scene,
    /// eliminating missing-reference bugs across Editor and IL2CPP Android builds.
    /// </summary>
    public class ApexBootstrap : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureBootstrapped()
        {
            if (FindObjectOfType<ApexBootstrap>() != null) return;
            var go = new GameObject("ApexBootstrap");
            go.AddComponent<ApexBootstrap>();
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;

            if (FindObjectOfType<RaceGame>() == null)
            {
                var gameGo = new GameObject("RaceGame");
                gameGo.AddComponent<RaceGame>();
            }

            if (FindObjectOfType<GameUI>() == null)
            {
                var uiGo = new GameObject("GameUI");
                uiGo.AddComponent<GameUI>();
            }
        }
    }
}
