using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ecos.EditorTools
{
    /// <summary>Renderiza vistas de una escena a PNG (verificación visual y capturas para la documentación).</summary>
    public static class EcosCapture
    {
        public static void CaptureZona1() => Capture("Assets/Scenes/Zona1_Selva.unity", "Zona1");

        public static void Capture(string scenePath, string label)
        {
            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Directory.CreateDirectory("Captures");

            GameObject player = GameObject.FindWithTag("Player");
            var grid = Object.FindAnyObjectByType<Grid>();
            Bounds b = new(Vector3.zero, Vector3.zero);
            foreach (var r in grid.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);

            Render($"Captures/{label}_mapa.png", new Vector3(b.center.x, b.center.y, -10f), b.extents.y + 0.5f, 1600, 1200);
            if (player != null)
                Render($"Captures/{label}_jugador.png", player.transform.position + Vector3.back * 10f, 5.625f, 1280, 720);
            Debug.Log($"[Ecos] Capturas guardadas en Captures/{label}_*.png");
        }

        private static void Render(string path, Vector3 position, float orthoSize, int w, int h)
        {
            var go = new GameObject("CapturaTemporal");
            Camera cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = orthoSize;
            cam.transform.position = position;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;

            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());

            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
        }
    }
}
