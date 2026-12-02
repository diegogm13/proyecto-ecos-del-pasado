using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Tilemaps;
using static Ecos.EditorTools.EcosEditorUtil;

namespace Ecos.EditorTools
{
    /// <summary>Importación del pixel art, creación de tiles y de Animator Controllers con Blend Tree 2D.</summary>
    public static class EcosArtSetup
    {
        public const string Art = "Assets/Art";
        public const string TileAssets = "Assets/Art/Tiles/Assets";
        public const string Animations = "Assets/Art/Animations";
        public const int PPU = 32;

        public static readonly string[] Characters =
            { "Emiliano", "SakNikte", "Campesino", "Abuela", "Artesano", "AjKinBalam", "Soldado", "Maestra", "Companero",
              "Guardian", "Pescador", "Chan", "Comerciante" };

        // ───────────────── Importación ─────────────────

        public static void ImportSprites()
        {
            AssetDatabase.Refresh();
            string[] files = Directory.GetFiles(Art, "*.png", SearchOption.AllDirectories)
                .Select(p => p.Replace('\\', '/')).ToArray();

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string path in files)
                {
                    if (AssetImporter.GetAtPath(path) is not TextureImporter ti) continue;
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.spritePixelsPerUnit = PPU;
                    ti.filterMode = FilterMode.Point;
                    ti.textureCompression = TextureImporterCompression.Uncompressed;
                    ti.mipmapEnabled = false;
                    ti.alphaIsTransparency = true;
                    ti.wrapMode = TextureWrapMode.Clamp;

                    var settings = new TextureImporterSettings();
                    ti.ReadTextureSettings(settings);
                    settings.spriteAlignment = (int)SpriteAlignment.Custom;
                    settings.spritePivot = PivotFor(path);
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    ti.SetTextureSettings(settings);
                    ti.SaveAndReimport();
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            Debug.Log($"[Ecos] {files.Length} sprites importados (32 PPU, Point, sin compresión).");
        }

        private static Vector2 PivotFor(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            if (path.Contains("/Tiles/") || path.Contains("/Icons/") || path.Contains("/FX/"))
                return new Vector2(0.5f, 0.5f);
            if (name.StartsWith("Arbol")) return new Vector2(0.5f, 4f / 64f);
            if (name.StartsWith("Palapa")) return new Vector2(0.5f, 6f / 80f);
            if (name.StartsWith("Vitrina")) return new Vector2(0.5f, 2f / 48f);
            return new Vector2(0.5f, 2f / 32f); // personajes y objetos: pies en la base
        }

        // ───────────────── Ordenamiento por Y (top-down) ─────────────────

        public static void ConfigureSorting()
        {
            Object renderer = AssetDatabase.LoadMainAssetAtPath("Assets/Settings/Renderer2D.asset");
            if (renderer == null) return;
            var so = new SerializedObject(renderer);
            SerializedProperty mode = so.FindProperty("m_TransparencySortMode");
            SerializedProperty axis = so.FindProperty("m_TransparencySortAxis");
            if (mode != null) mode.intValue = 3; // CustomAxis
            if (axis != null) axis.vector3Value = new Vector3(0f, 1f, 0f);
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("[Ecos] Renderer2D: orden de dibujo por eje Y (los objetos de abajo tapan a los de arriba).");
        }

        // ───────────────── Tiles ─────────────────

        private static readonly HashSet<string> SolidTiles = new() { "Roca", "Follaje", "MuroMuseo" };

        public static void CreateTiles()
        {
            EnsureFolder(TileAssets);
            foreach (string path in Directory.GetFiles("Assets/Art/Tiles", "*.png").Select(p => p.Replace('\\', '/')))
            {
                string name = Path.GetFileNameWithoutExtension(path);
                if (name.StartsWith("Agua_")) continue;
                Tile tile = LoadOrCreate<Tile>($"{TileAssets}/{name}.asset");
                tile.sprite = Sprite(path);
                tile.colliderType = SolidTiles.Contains(name) ? Tile.ColliderType.Grid : Tile.ColliderType.None;
                EditorUtility.SetDirty(tile);
            }

            AnimatedTile water = LoadOrCreate<AnimatedTile>($"{TileAssets}/Agua.asset");
            water.m_AnimatedSprites = Enumerable.Range(0, 3).Select(i => Sprite($"Assets/Art/Tiles/Agua_{i}.png")).ToArray();
            water.m_MinSpeed = 2.5f;
            water.m_MaxSpeed = 3.5f;
            water.m_TileColliderType = Tile.ColliderType.Grid;
            EditorUtility.SetDirty(water);
            AssetDatabase.SaveAssets();
        }

        public static TileBase GetTile(string name) => AssetDatabase.LoadAssetAtPath<TileBase>($"{TileAssets}/{name}.asset");

        // ───────────────── Animaciones (Blend Tree 2D de 4 direcciones) ─────────────────

        private static readonly (string dir, Vector2 pos)[] Directions =
        {
            ("down", new Vector2(0f, -1f)), ("up", new Vector2(0f, 1f)),
            ("left", new Vector2(-1f, 0f)), ("right", new Vector2(1f, 0f)),
        };

        public static void CreateCharacterAnimators()
        {
            foreach (string name in Characters) BuildCharacterController(name);
            AssetDatabase.SaveAssets();
        }

        public static AnimatorController CharacterController(string name) =>
            AssetDatabase.LoadAssetAtPath<AnimatorController>($"{Animations}/{name}/{name}.controller");

        private static AnimatorController BuildCharacterController(string name)
        {
            string folder = $"{Animations}/{name}";
            EnsureFolder(folder);
            string spr = $"Assets/Art/Sprites/Characters/{name}";

            var idle = new Dictionary<string, AnimationClip>();
            var walk = new Dictionary<string, AnimationClip>();
            foreach (var (dir, _) in Directions)
            {
                Sprite[] frames = Enumerable.Range(0, 4).Select(f => Sprite($"{spr}/{name}_{dir}_{f}.png")).ToArray();
                idle[dir] = SpriteClip($"{folder}/{name}_Idle_{dir}.anim", new[] { frames[0] }, 1f);
                walk[dir] = SpriteClip($"{folder}/{name}_Walk_{dir}.anim", new[] { frames[1], frames[2], frames[3], frames[0] }, 8f);
            }

            string controllerPath = $"{folder}/{name}.controller";
            AssetDatabase.DeleteAsset(controllerPath);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter("FaceX", AnimatorControllerParameterType.Float);
            controller.AddParameter("FaceY", AnimatorControllerParameterType.Float);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            AnimatorControllerParameter[] ps = controller.parameters;
            ps.First(p => p.name == "FaceY").defaultFloat = -1f;
            controller.parameters = ps;

            AnimatorState idleState = DirectionalState(controller, "Idle", idle);
            AnimatorState walkState = DirectionalState(controller, "Walk", walk);
            walkState.speedParameterActive = true;   // Speed acelera la caminata al correr
            walkState.speedParameter = "Speed";

            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            sm.defaultState = idleState;

            AnimatorStateTransition toWalk = idleState.AddTransition(walkState);
            toWalk.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
            toWalk.hasExitTime = false; toWalk.duration = 0f;
            AnimatorStateTransition toIdle = walkState.AddTransition(idleState);
            toIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            toIdle.hasExitTime = false; toIdle.duration = 0f;

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimatorState DirectionalState(AnimatorController controller, string stateName,
            Dictionary<string, AnimationClip> clips)
        {
            AnimatorState state = controller.CreateBlendTreeInController(stateName, out BlendTree tree, 0);
            tree.name = stateName;
            tree.blendType = BlendTreeType.SimpleDirectional2D;
            tree.blendParameter = "FaceX";
            tree.blendParameterY = "FaceY";
            foreach (var (dir, pos) in Directions) tree.AddChild(clips[dir], pos);
            return state;
        }

        public static AnimationClip SpriteClip(string path, Sprite[] frames, float fps, bool loop = true)
        {
            var clip = new AnimationClip { frameRate = fps };
            EditorCurveBinding binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
            var keys = new ObjectReferenceKeyframe[frames.Length + 1];
            for (int i = 0; i < frames.Length; i++)
                keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };
            keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length / fps, value = frames[^1] };
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }
    }
}
