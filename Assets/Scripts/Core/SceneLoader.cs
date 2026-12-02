using UnityEngine;

namespace Ecos.Core
{
    /// <summary>
    /// Carga de escenas con fundido. Nombres centralizados para no repetir cadenas en el código.
    /// </summary>
    public static class SceneLoader
    {
        public const string MainMenu = "MainMenu";
        public const string Intro = "Intro";
        public const string Prologue = "Prologo_Museo";
        public const string Zone1 = "Zona1_Selva";
        public const string Zone2 = "Zona2_Aldea";
        public const string GameOver = "GameOver";

        private static ScreenFader fader;

        public static ScreenFader Fader
        {
            get
            {
                if (fader == null)
                {
                    var go = new GameObject("[ScreenFader]");
                    Object.DontDestroyOnLoad(go);
                    fader = go.AddComponent<ScreenFader>();
                }
                return fader;
            }
        }

        /// <summary>
        /// Si es verdadero, la escena que se carga debe encargarse de aparecer desde negro
        /// (p. ej. el despertar en la selva tras el viaje en el tiempo).
        /// </summary>
        public static bool SceneHandlesFadeIn { get; private set; }

        public static bool IsLoading => fader != null && fader.IsBusy;

        public static void Load(string scene, string title = null) =>
            Load(scene, Color.black, Color.black, 0.6f, 0.1f, 0.8f, title, false);

        public static void Load(string scene, Color outColor, Color inColor, float fadeOut, float hold, float fadeIn,
            string title, bool sceneHandlesFadeIn)
        {
            if (IsLoading) return;
            Time.timeScale = 1f;
            GameplayLock.Clear();
            SceneHandlesFadeIn = sceneHandlesFadeIn;
            Fader.StartCoroutine(Fader.Transition(scene, outColor, inColor, fadeOut, hold,
                sceneHandlesFadeIn ? 0f : fadeIn, title));
        }

        public static bool Exists(string scene) => Application.CanStreamedLevelBeLoaded(scene);

        public static void ConsumeSceneFadeIn() => SceneHandlesFadeIn = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            fader = null;
            SceneHandlesFadeIn = false;
        }
    }
}
