using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ecos.EditorTools
{
    /// <summary>Menú "Ecos" del Editor: reconstruye el proyecto de forma reproducible.</summary>
    public static class EcosMenu
    {
        [MenuItem("Ecos/1 · Arte y datos (sprites, tiles, animaciones, ScriptableObjects)")]
        public static void ArtAndData()
        {
            EcosArtSetup.ImportSprites();
            EcosArtSetup.ConfigureSorting();
            EcosArtSetup.CreateTiles();
            EcosArtSetup.CreateCharacterAnimators();
            EcosDataSetup.CreateAll();
            EcosStoryData.CreateAll();
            EcosAtlasSetup.CreateAll();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Ecos/2 · Construir escenas (Menú, Museo, Zonas 1 a 4 y final)")]
        public static void BuildScenes()
        {
            RequireTmp();
            EcosSceneBuilder.ResetUIPrefabs();
            EcosSceneBuilder.BuildMainMenu();
            EcosSceneBuilder.BuildIntro();
            EcosSceneBuilder.BuildPrologue();
            EcosSceneBuilder.BuildZona1();
            EcosSceneBuilder.BuildZona2();
            EcosSceneBuilder.BuildZona3();
            EcosSceneBuilder.BuildZona4();
            EcosSceneBuilder.BuildFinal();
            EcosSceneBuilder.ConfigureBuildScenes();
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene($"{EcosSceneBuilder.ScenesFolder}/MainMenu.unity");
        }

        [MenuItem("Ecos/3 · Construir Zona 2 (aldea y milpa)")]
        public static void BuildZona2()
        {
            RequireTmp();
            EcosDataSetup.CreateAll();          // objetos nuevos (camote, cacao, cuchillo, jade)
            EcosStoryData.CreateAll();          // diálogos y misiones de la Zona 2
            EcosSceneBuilder.BuildZona2();
            EcosSceneBuilder.ConfigureBuildScenes();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Ecos/4 · Construir Zona 3 (centro ceremonial)")]
        public static void BuildZona3()
        {
            RequireTmp();
            EcosDataSetup.CreateAll();          // antorcha y cuerda
            EcosStoryData.CreateAll();          // diálogos, misiones y Códice de la Zona 3
            EcosSceneBuilder.BuildZona3();
            EcosSceneBuilder.ConfigureBuildScenes();
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Ecos/5 · Construir Zona 4 y final (huida y museo)")]
        public static void BuildZona4()
        {
            RequireTmp();
            EcosDataSetup.CreateAll();
            EcosStoryData.CreateAll();
            EcosSceneBuilder.BuildZona4();
            EcosSceneBuilder.BuildFinal();
            EcosSceneBuilder.ConfigureBuildScenes();
            AssetDatabase.SaveAssets();
        }

        // Ejecutable de desarrollo para medir rendimiento con la sonda (-ecosPerf) y el Profiler.
        [MenuItem("Ecos/6 · Build de rendimiento (desarrollo)")]
        public static void BuildPerf()
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = "Builds/Rendimiento/EcosDelPasado.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[Ecos] Build de rendimiento: {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errores");
        }

        // Build Web para Unity Play (guía WebGL, pasos 6 a 9): menú como primera escena, sin Development Build,
        // compresión Gzip con respaldo de descompresión para que cargue en cualquier servidor.
        [MenuItem("Ecos/7 · Build Web (Unity Play)")]
        public static void BuildWeb()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.productName = "Ecos del Pasado";

            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = "Builds/Web/EcosDelPasado",
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[Ecos] Build Web: {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errores, primera escena {scenes.FirstOrDefault()}");
        }

        // Build final de Windows (sin Development Build) para publicar en una store de descarga.
        [MenuItem("Ecos/8 · Build Windows final")]
        public static void BuildWindows()
        {
            PlayerSettings.productName = "Ecos del Pasado";
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = "Builds/Windows/EcosDelPasado/EcosDelPasado.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"[Ecos] Build Windows: {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} errores");
        }

        [MenuItem("Ecos/Reconstruir todo")]
        public static void BuildAll()
        {
            RequireTmp();
            ArtAndData();
            BuildScenes();
        }

        private static void RequireTmp()
        {
            if (!AssetDatabase.IsValidFolder("Assets/TextMesh Pro") || TMP_Settings.defaultFontAsset == null)
                throw new InvalidOperationException("Faltan los recursos de TextMeshPro (Assets/TextMesh Pro).");
        }
    }
}
