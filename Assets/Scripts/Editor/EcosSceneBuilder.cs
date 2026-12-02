using System.Collections.Generic;
using System.Linq;
using Cinemachine;
using Ecos.Core;
using Ecos.Data;
using Ecos.Enemies;
using Ecos.Player;
using Ecos.Systems;
using Ecos.UI;
using Ecos.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using UnityEngine.AI;
using NavMeshPlus.Components;
using NavMeshPlus.Extensions;
using static Ecos.EditorTools.EcosEditorUtil;
using static Ecos.EditorTools.EcosUIBuilder;

namespace Ecos.EditorTools
{
    /// <summary>Construye prefabs (Player, HUD, GameUI) y las escenas a partir de los mapas de texto.</summary>
    public static class EcosSceneBuilder
    {
        public const string ScenesFolder = "Assets/Scenes";
        public const string PrefabsFolder = "Assets/Prefabs";
        // Resolución de referencia del pixel art: 800×450 (25×14 tiles visibles), escalada a la pantalla.
        private const int RefWidth = 800;
        private const int RefHeight = 450;
        private const float OrthoSize = RefHeight / 2f / EcosArtSetup.PPU;

        private static GameChannels Ch => EcosDataSetup.Channels;

        // ───────────────── Menú principal ─────────────────

        public static void BuildMainMenu()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.1f, 0.2f);
            camGo.AddComponent<AudioListener>();
            AddPostProcessing(cam);
            // Música del menú (flauta de barro, tunkul y sonaja), en loop
            AudioSource music = camGo.AddComponent<AudioSource>();
            music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/musica_menu.wav");
            music.loop = true;
            music.playOnAwake = true;
            music.volume = 0.55f;
            BuildMainMenuCanvas();
            CreateEventSystem();
            Save(scene, "MainMenu");
        }

        // ───────────────── Escena 1 · Museo (viñetas 01–03) ─────────────────

        public static void BuildPrologue()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MapResult map = BuildMap(LoadMap("Prologo_Museo"), Theme.Museum);

            CreateGlobalLight(new Color(1f, 0.98f, 0.95f), 1f);
            GameObject player = CreatePlayer(map.playerStart);
            CameraRig rig = CreateCameraRig(player, map.width, map.height);
            InstantiatePrefab("HUD", BuildHUD);   // solo objetivo y avisos: sin supervivencia se ocultan las barras
            InstantiatePrefab("GameUI", BuildGameUI);
            CreateEventSystem();

            // Efecto del viaje en el tiempo (anillos cian/violeta + destello)
            TimeTravelEffect effect = CreateTimeTravelEffect();

            // Vitrina del jade
            GameObject jade = map.Spawned('J').First();
            Light2D glow = PointLight(jade.transform, new Color(0.31f, 0.89f, 0.94f), 0f, 1f, new Vector3(0, 1f, 0));
            MuseumVitrina vitrina = jade.AddComponent<MuseumVitrina>();
            Set(vitrina, "channels", Ch);
            Set(vitrina, "spriteRenderer", jade.GetComponent<SpriteRenderer>());
            Set(vitrina, "litSprite", Sprite("Assets/Art/Sprites/World/VitrinaBrillo.png"));
            Set(vitrina, "glow", glow);
            Set(vitrina, "effect", effect);
            Set(vitrina, "shake", rig.shakeTrigger);
            Set(vitrina, "completesQuest", EcosStoryData.Quest("QS_Museo_Jade"));
            AddTarget(jade, "jade", new Vector3(0f, 2.1f, 0f));

            // La placa y el pensamiento de Emiliano al acercarse (viñeta 01)
            var placa = new GameObject("AreaPlaca");
            placa.transform.position = jade.transform.position + Vector3.down * 1.2f;
            var circle = placa.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = 2.2f;
            AreaDialogueTrigger area = placa.AddComponent<AreaDialogueTrigger>();
            Set(area, "channels", Ch);
            Set(area, "dialogue", EcosStoryData.Dialogue("DL_Museo_Placa"));

            // Visitantes
            ConfigureNpc(map.Spawned('M').First(), "Maestra", "DL_Museo_Maestra", null);
            ConfigureNpc(map.Spawned('N').First(), "Compañero", "DL_Museo_Companero", null);

            var director = new GameObject("Sistemas").AddComponent<PrologueDirector>();
            Set(director, "channels", Ch);
            Set(director, "playerStats", EcosDataSetup.PlayerStats);
            Set(director, "survival", EcosDataSetup.Survival);
            Set(director, "player", player.GetComponent<PlayerMovement2D>());
            Set(director, "intro", EcosStoryData.Dialogue("DL_Museo_Intro"));
            Set(director, "findJade", EcosStoryData.Quest("QS_Museo_Jade"));

            Save(scene, "Prologo_Museo");
        }

        // ───────────────── Escena 2–6 · Zona 1 (viñetas 04–12) ─────────────────

        public static void BuildZona1()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MapResult map = BuildMap(LoadMap("Zona1_Selva"), Theme.Jungle);

            CreateGlobalLight(new Color(1f, 0.97f, 0.9f), 1f);
            GameObject player = CreatePlayer(map.playerStart);
            CreateSystems(player, "", "");
            CreateCameraRig(player, map.width, map.height);
            InstantiatePrefab("HUD", BuildHUD);
            InstantiatePrefab("GameUI", BuildGameUI);
            CreateEventSystem();

            // Sak Nikte': encuentro en el cenote y guía hacia la aldea
            GameObject sak = map.Spawned('S').First();
            NPCDialogue sakDialogue = ConfigureNpc(sak, "Sak Nikte'", "DL_Sak_Encuentro", "DL_Sak_Recordatorio");
            Set(sakDialogue, "requiredItem", EcosDataSetup.Item("Jicara"));
            Set(sakDialogue, "missingItemDialogue", EcosStoryData.Dialogue("DL_Sak_SinJicara"));
            Rigidbody2D sakRb = sak.AddComponent<Rigidbody2D>();
            sakRb.bodyType = RigidbodyType2D.Kinematic;
            sakRb.interpolation = RigidbodyInterpolation2D.Interpolate;
            NPCWalker walker = sak.AddComponent<NPCWalker>();
            Transform route = new GameObject("RutaSakNikte").transform;
            Vector3 exitPos = map.exitCenter;
            Vector3[] points =
            {
                new(sak.transform.position.x, map.height - 1 - 12 + 0.6f),   // al sacbé del norte del cenote
                new(exitPos.x - 0.5f, map.height - 1 - 12 + 0.6f),
                new(exitPos.x - 0.5f, exitPos.y - 0.3f),                        // hacia la salida
            };
            var wps = new List<Object>();
            for (int i = 0; i < points.Length; i++)
            {
                var wp = new GameObject($"Punto{i + 1}").transform;
                wp.SetParent(route, false);
                wp.position = points[i];
                wps.Add(wp);
            }
            SetArray(walker, "waypoints", wps.ToArray());
            Set(walker, "animator", sak.GetComponent<Animator>());
            Set(walker, "waitFor", player.transform);

            // Pastizal: al entrar, Emiliano avisa ("Algo se mueve ahí…"); la serpiente solo asoma dentro de él
            GrassZone grass = null;
            if (map.grassBounds.size.sqrMagnitude > 0f)
            {
                Bounds gb = map.grassBounds;
                var zone = new GameObject("ZonaHierbaAlta");
                zone.transform.position = gb.center;
                BoxCollider2D box = zone.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.size = new Vector2(gb.size.x, gb.size.y);
                grass = zone.AddComponent<GrassZone>();
                AreaDialogueTrigger t = zone.AddComponent<AreaDialogueTrigger>();
                Set(t, "channels", Ch);
                Set(t, "dialogue", EcosStoryData.Dialogue("DL_HierbaAlta"));
            }

            // Serpientes en la hierba alta
            foreach (Vector3 pos in map.Markers('x')) CreateSnake(pos, grass);

            // Salida de la zona
            var exit = new GameObject("SalidaZona");
            exit.transform.position = exitPos;
            BoxCollider2D exitBox = exit.AddComponent<BoxCollider2D>();
            exitBox.isTrigger = true;
            exitBox.size = new Vector2(map.exitWidth, 1.6f);
            ZoneExit zoneExit = exit.AddComponent<ZoneExit>();
            Set(zoneExit, "channels", Ch);

            // Destinos del marcador de objetivo
            AddTarget(sak, "cenote", new Vector3(0f, 1.6f, 0f));
            AddTarget(map.Spawned('C').First(), "fogata", new Vector3(0f, 1.4f, 0f));
            AddTarget(exit, "salida", new Vector3(0f, -0.6f, 0f));

            // Guion de la zona
            Zona1Story story = GameObject.Find("Sistemas").AddComponent<Zona1Story>();
            Set(story, "channels", Ch);
            Set(story, "player", player.GetComponent<PlayerMovement2D>());
            Set(story, "playerVisual", player.transform.Find("Visual"));
            Set(story, "sak", sakDialogue);
            Set(story, "sakWalker", walker);
            Set(story, "exit", zoneExit);
            Set(story, "wakeUp", EcosStoryData.Dialogue("DL_Despertar"));
            Set(story, "thirsty", EcosStoryData.Dialogue("DL_Sed"));
            Set(story, "sakToVillage", EcosStoryData.Dialogue("DL_Sak_Aldea"));
            Set(story, "sakOnTheWay", EcosStoryData.Dialogue("DL_Sak_Camino"));
            Set(story, "findWater", EcosStoryData.Quest("QS_EncuentraAgua"));
            Set(story, "fillAndRest", EcosStoryData.Quest("QS_LlenaJicara"));
            Set(story, "followSak", EcosStoryData.Quest("QS_SigueSak"));

            Save(scene, "Zona1_Selva");
        }

        // ───────────────── Escena 7 · Zona 2 (aldea y milpa, GDD Acto 2) ─────────────────

        public static void BuildZona2()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MapResult map = BuildMap(LoadMap("Zona2_Aldea"), Theme.Village);

            Light2D sun = CreateGlobalLight(new Color(1f, 0.95f, 0.85f), 1f);
            var cycle = new GameObject("CicloDiaNoche").AddComponent<DayNightCycle>();
            Set(cycle, "channels", Ch);
            Set(cycle, "globalLight", sun);

            GameObject player = CreatePlayer(map.playerStart);
            CreateSystems(player, "Zona 2 · Aldea y milpa", "");
            CreateCameraRig(player, map.width, map.height);
            InstantiatePrefab("HUD", BuildHUD);
            InstantiatePrefab("GameUI", BuildGameUI);
            CreateEventSystem();

            // Sak Nikte' en la plaza y las personas de la aldea
            GameObject sak = map.Spawned('S').First();
            ConfigureNpc(sak, "Sak Nikte'", "DL_Z2_Sak", "DL_Z2_SakRepite");
            ConfigureNpc(map.Spawned('A').First(), "Abuela", "DL_Abuela_Metate", "DL_Abuela_Repite");
            ConfigureNpc(map.Spawned('Y').First(), "Comerciante", "DL_Comerciante_Cacao", "DL_Comerciante_Repite");
            NPCDialogue farmer = ConfigureNpc(map.Spawned('Q').First(), "Campesino", "DL_Campesino_Coa", "DL_Campesino_Recuerda");
            ConfigureNpc(map.Spawned('Z').First(), "Artesano", "DL_Artesano_Cuchillo", "DL_Artesano_Repite");

            // Destinos del marcador de objetivo
            AddTarget(farmer.gameObject, "campesino", new Vector3(0f, 1.6f, 0f));
            var milpa = new GameObject("CentroMilpa");
            milpa.transform.position = new Vector3(46.5f, map.height - 1 - 17.5f + 0.5f, 0f);
            AddTarget(milpa, "milpa", new Vector3(0f, 1.2f, 0f));

            // La milpa alta es escondite: agachado dentro, el jaguar no te ve
            var milpaZone = new GameObject("ZonaMilpa");
            milpaZone.transform.position = map.milpaBounds.center;
            BoxCollider2D milpaBox = milpaZone.AddComponent<BoxCollider2D>();
            milpaBox.isTrigger = true;
            milpaBox.size = new Vector2(map.milpaBounds.size.x, map.milpaBounds.size.y);
            milpaZone.AddComponent<HidingSpot>();

            // Salida al norte: el centro ceremonial (Zona 3, aún sin escena)
            var exit = new GameObject("SalidaZona");
            exit.transform.position = map.exitCenter;
            BoxCollider2D exitBox = exit.AddComponent<BoxCollider2D>();
            exitBox.isTrigger = true;
            exitBox.size = new Vector2(map.exitWidth, 1.6f);
            ZoneExit zoneExit = exit.AddComponent<ZoneExit>();
            Set(zoneExit, "channels", Ch);
            Set(zoneExit, "targetScene", "Zona3_Centro");
            Set(zoneExit, "titleCard", "Zona 3 · Centro ceremonial");
            Set(zoneExit, "lockedMessage", "Aún no es momento de ir al norte. Primero gánate la confianza de la aldea.");
            AddTarget(exit, "salida", new Vector3(0f, -0.6f, 0f));

            BakeNavMesh("Zona2_Aldea");

            // Guion de la zona
            Zona2Story story = GameObject.Find("Sistemas").AddComponent<Zona2Story>();
            Set(story, "channels", Ch);
            Set(story, "campesino", farmer);
            Set(story, "exit", zoneExit);
            Set(story, "camote", EcosDataSetup.Item("Camote"));
            Set(story, "campesinoFirst", EcosStoryData.Dialogue("DL_Campesino_Coa"));
            Set(story, "campesinoReward", EcosStoryData.Dialogue("DL_Campesino_Recompensa"));
            Set(story, "campesinoReminder", EcosStoryData.Dialogue("DL_Campesino_Recuerda"));
            Set(story, "confidence", EcosStoryData.Quest("QS_Confianza"));
            Set(story, "helpFarmer", EcosStoryData.Quest("QS_AyudaCampesino"));
            Set(story, "deliverCamotes", EcosStoryData.Quest("QS_EntregaCamotes"));
            Set(story, "takeJadeNorth", EcosStoryData.Quest("QS_LlevaJade"));

            Save(scene, "Zona2_Aldea");
        }

        // ───────────────── Mapa de texto → Tilemaps + objetos ─────────────────

        private enum Theme { Jungle, Museum, Village, Ceremonial }

        private static string CeremonialGround(char c, System.Random rnd) => c switch
        {
            'k' or '_' or '*' => "Tierra",          // piso de la cueva y del cenote (también bajo la cuerda y los fragmentos)
            '=' => "Sacbe",
            ',' => "Pasto_2",
            '#' or 'T' or 'B' or 'K' or 'R' => $"Pasto_{rnd.Next(2)}",
            _ => "Marmol",                          // plaza ceremonial
        };

        private static string VillageGround(char c, System.Random rnd) => c switch
        {
            'm' => "Surco",                         // milpa
            '=' => "Sacbe",                         // sacbé
            ',' => "Pasto_2",
            '#' or 'T' or 'B' or 'K' => $"Pasto_{rnd.Next(2)}",
            _ => "TierraAldea",                     // plaza de tierra apisonada
        };

        private class MapResult
        {
            public int width, height;
            public Transform grid, props;            // raíces del mapa (para mover un subnivel)
            public Vector3 playerStart = new(3f, 3f);
            public Vector3 exitCenter;
            public int exitWidth;
            public Bounds grassBounds;
            public Bounds milpaBounds;               // milpa alta: escondite (GDD §4)
            public Bounds caveBounds;                // piso de cueva o cenote: zona oscura
            public readonly Dictionary<char, List<Vector3>> markers = new();
            public readonly Dictionary<char, List<GameObject>> spawned = new();

            public IEnumerable<Vector3> Markers(char c) => markers.TryGetValue(c, out var l) ? l : Enumerable.Empty<Vector3>();
            public IEnumerable<GameObject> Spawned(char c) => spawned.TryGetValue(c, out var l) ? l : Enumerable.Empty<GameObject>();

            public void Add(char c, GameObject go)
            {
                if (!spawned.TryGetValue(c, out var l)) spawned[c] = l = new List<GameObject>();
                l.Add(go);
            }
        }

        private static string LoadMap(string name) =>
            AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/Data/Maps/{name}.txt").text;

        private static MapResult BuildMap(string text, Theme theme)
        {
            string[] rows = text.Replace("\r", "").Split('\n').Where(r => r.Length > 0).ToArray();
            int H = rows.Length, W = rows[0].Length;
            var rnd = new System.Random(1);
            var result = new MapResult { width = W, height = H };

            Grid grid = new GameObject("Grid").AddComponent<Grid>();
            Tilemap ground = CreateTilemap(grid.transform, "Suelo", -100, false);
            Tilemap solid = CreateTilemap(grid.transform, "Colision", -50, true);
            Transform props = new GameObject("Objetos").transform;
            result.grid = grid.transform;
            result.props = props;
            Sprite[] trees = Enumerable.Range(0, 3).Select(i => Sprite($"Assets/Art/Sprites/World/Arbol_{i}.png")).ToArray();
            bool grassFound = false;

            for (int row = 0; row < H; row++)
            for (int col = 0; col < W; col++)
            {
                char c = rows[row][col];
                var cell = new Vector3Int(col, H - 1 - row, 0);
                var foot = new Vector3(col + 0.5f, H - 1 - row + 0.2f, 0f);
                var center = new Vector3(col + 0.5f, H - 1 - row + 0.5f, 0f);
                if (!result.markers.TryGetValue(c, out var list)) result.markers[c] = list = new List<Vector3>();
                list.Add(foot);

                string groundTile = theme == Theme.Museum ? "Marmol" : theme == Theme.Village ? (OnPath(rows, col, row) ? "Sacbe" : VillageGround(c, rnd)) : theme == Theme.Ceremonial ? CeremonialGround(c, rnd) : c switch
                {
                    'g' or 'x' => $"HierbaAlta_{rnd.Next(2)}",
                    '=' => "Sacbe",
                    ',' => "Pasto_2",
                    _ when OnPath(rows, col, row) => "Sacbe",
                    _ => $"Pasto_{rnd.Next(2)}",
                };
                ground.SetTile(cell, EcosArtSetup.GetTile(groundTile));

                if (c == 'g' || c == 'x')
                {
                    var b = new Bounds(center, Vector3.one);
                    if (!grassFound) { result.grassBounds = b; grassFound = true; }
                    else result.grassBounds.Encapsulate(b);
                }
                if (c == 'k' || c == '_' || c == '*')
                {
                    var b = new Bounds(center, Vector3.one);
                    if (result.caveBounds.size == Vector3.zero) result.caveBounds = b;
                    else result.caveBounds.Encapsulate(b);
                }
                if (c == 'm' || c == 'c')
                {
                    var b = new Bounds(center, Vector3.one);
                    if (result.milpaBounds.size == Vector3.zero) result.milpaBounds = b;
                    else result.milpaBounds.Encapsulate(b);
                }

                GameObject go = null;
                switch (c)
                {
                    case 'W': solid.SetTile(cell, EcosArtSetup.GetTile("Agua")); break;
                    case 'R': solid.SetTile(cell, EcosArtSetup.GetTile("Roca")); break;
                    case '#': solid.SetTile(cell, EcosArtSetup.GetTile(theme == Theme.Museum ? "MuroMuseo" : "Follaje")); break;
                    case 'T': go = Prop("Arbol", trees[rnd.Next(trees.Length)], foot, props, new Vector2(0.6f, 0.4f), 0.2f); break;
                    case 'B': go = BushAt(foot, props); break;   // arbusto: también es escondite
                    case 'K': go = Prop("PiedraGrande", Sprite("Assets/Art/Sprites/World/Piedra.png"), foot, props, new Vector2(0.8f, 0.45f), 0.25f); break;
                    case 'F': go = FruitBush(foot, props); break;
                    case 'C': go = CampfireAt(foot, props); break;
                    case 'J' when theme == Theme.Museum:
                        go = Prop("VitrinaJade", Sprite("Assets/Art/Sprites/World/Vitrina.png"), foot, props, new Vector2(0.8f, 0.5f), 0.25f); break;
                    case 'J': go = PickupAt("Jicara", foot + Vector3.up * 0.1f, props, 0.55f, 0); break;
                    case 'V': go = Prop("Vitrina", Sprite("Assets/Art/Sprites/World/Vitrina.png"), foot, props, new Vector2(0.8f, 0.5f), 0.25f); break;
                    case 'D':
                    case 'L':
                        solid.SetTile(cell, EcosArtSetup.GetTile("MuroMuseo"));
                        go = WallDecor(c == 'L' ? "Letrero" : $"Mural_{rnd.Next(2)}", new Vector3(col + 0.5f, H - 1 - row + 0.1f), props);
                        break;
                    case 'b': go = Prop("Banca", Sprite("Assets/Art/Sprites/World/Banca.png"), foot, props, new Vector2(1.3f, 0.3f), 0.2f); break;
                    case 'p': go = Prop("Planta", Sprite("Assets/Art/Sprites/World/Planta.png"), foot, props, new Vector2(0.5f, 0.3f), 0.15f); break;
                    case 'o': go = PickupAt("Piedra", foot + Vector3.up * 0.1f, props, 0.45f, -1); break;
                    case 'S': go = NpcAt("SakNikte", foot, props); break;
                    case 'M': go = NpcAt("Maestra", foot, props); break;
                    case 'N': go = NpcAt("Companero", foot, props); break;
                    case 'w': go = WaterAt(center, props); break;
                    case 'P': result.playerStart = foot; break;
                    case 'g':
                    case 'x':
                        if (rnd.NextDouble() < 0.5) go = GrassTuft(foot, props);   // hierba que se mueve todo el tiempo
                        break;
                    // Zona 2 · aldea y milpa
                    case 'H': go = Prop("Palapa", Sprite("Assets/Art/Sprites/World/Palapa.png"), foot, props, new Vector2(1.8f, 0.8f), 0.4f); break;
                    case 'G': go = GlyphAt(new Vector3(col + 0.5f, H - 1 - row + 0.5f, 0f), props, "DL_Glifo_Hacha"); break;
                    case '%': go = GlyphAt(new Vector3(col + 0.5f, H - 1 - row + 0.5f, 0f), props, "DL_Glifo_Templo"); break;
                    case '|': go = CreateGate(foot, props, "Antorcha", "Está muy oscuro para entrar. Pide una antorcha al guardián, frente al templo."); break;
                    case '/': go = CreateGate(foot, props, "Cuerda", "Es muy hondo para bajar. Pide una cuerda al pescador, aquí junto al cenote."); break;
                    case '*': go = PickupAt("Jade", foot + Vector3.up * 0.1f, props, 0.55f, 0); break;   // fragmento de jade
                    case '^': go = RopePoint(foot, props, "Bajar con la cuerda", "Bajaste al fondo del cenote. Toma el jade y vuelve a la cuerda para subir.", true); break;
                    case '_': go = RopePoint(foot, props, "Subir con la cuerda", "Subiste al borde del cenote.", false); break;
                    case 'U': go = NpcAt("Guardian", foot, props); break;     // guardián del templo
                    case 'X': go = NpcAt("Pescador", foot, props); break;     // pescador del cenote
                    case 'I': go = NpcAt("Chan", foot, props); break;         // Chan, el cazador
                    case 'a': go = AltarAt(foot, props); break;               // altar de guardado (Zona 3)
                    case '!': go = CreateSoldier(foot, props); break;         // soldado español (la ruta se enlaza después)
                    case '?': go = CreateSoldier(foot, props); break;         // refuerzo del capitán (Zona 4, se activa al final)
                    case '~': go = SmokeAt(center, props); break;             // humo negro de casa quemada (Zona 4)
                    case '@': go = FinalAltarAt(foot, props); break;          // altar del cenote sagrado
                    case '&': go = GlyphAt(new Vector3(col + 0.5f, H - 1 - row + 0.5f, 0f), props, "DL_Glifo_Cenote"); break;
                    case 'm': if (theme == Theme.Village && rnd.NextDouble() < 0.45) go = MilpaPlant(foot, props); break;   // milpa alta
                    case 'O': go = NpcAt("AjKinBalam", foot, props); break;   // Aj K'in Balam
                    case 'c': go = DigSpot(foot + Vector3.up * 0.1f, props); break;                     // camote: se excava con la coa
                    case 'q': go = Prop("Metate", Sprite("Assets/Art/Sprites/World/MetateEscena.png"), foot, props, new Vector2(0.8f, 0.4f), 0.2f); break;
                    case 'h': go = PickupAt("Hacha", foot + Vector3.up * 0.1f, props, 0.6f, 0); break;   // hacha junto al glifo del taller
                    case 'A': go = NpcAt("Abuela", foot, props); break;
                    case 'Q': go = NpcAt("Campesino", foot, props); break;
                    case 'Z': go = NpcAt("Artesano", foot, props); break;
                    case 'Y': go = NpcAt("Comerciante", foot, props); break;  // comerciante de cacao
                    case 'j': go = CreateJaguar(foot, props); break;        // guarida del jaguar (solo de noche)
                }
                if (go != null) result.Add(c, go);
            }

            int[] exitCols = Enumerable.Range(0, W).Where(x => rows[0][x] == '=').ToArray();
            if (exitCols.Length > 0)
            {
                result.exitWidth = exitCols.Length;
                result.exitCenter = new Vector3((exitCols.First() + exitCols.Last() + 1) / 2f, H - 0.8f);
            }

            ground.CompressBounds();
            solid.CompressBounds();
            return result;
        }

        private static bool OnPath(string[] rows, int col, int row)
        {
            if (!"PJoSCwF".Contains(rows[row][col])) return false;
            bool At(int x, int y) => y >= 0 && y < rows.Length && x >= 0 && x < rows[y].Length && rows[y][x] == '=';
            return (At(col - 1, row) && At(col + 1, row)) || (At(col, row - 1) && At(col, row + 1));
        }

        private static Tilemap CreateTilemap(Transform grid, string name, int order, bool collide)
        {
            var go = new GameObject(name);
            go.transform.SetParent(grid, false);
            Tilemap tm = go.AddComponent<Tilemap>();
            TilemapRenderer tr = go.AddComponent<TilemapRenderer>();
            tr.sortingOrder = order;
            if (collide)
            {
                TilemapCollider2D tc = go.AddComponent<TilemapCollider2D>();
                tc.compositeOperation = Collider2D.CompositeOperation.Merge;
                Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Static;
                go.AddComponent<CompositeCollider2D>();
            }
            return tm;
        }

        private static GameObject Prop(string name, Sprite sprite, Vector3 pos, Transform parent, Vector2 colSize, float colY)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.AddComponent<SpriteRenderer>().sprite = sprite;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = colSize;
            box.offset = new Vector2(0f, colY - 0.15f);
            return go;
        }

        // Glifo en la pared del taller: al acercarse, identifica el hacha de pedernal (Códice).
        private static GameObject GlyphAt(Vector3 pos, Transform parent, string dialogue)
        {
            GameObject go = WallDecor("Letrero", pos, parent);
            var circle = go.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = 1.2f;
            AreaDialogueTrigger area = go.AddComponent<AreaDialogueTrigger>();
            Set(area, "channels", Ch);
            Set(area, "dialogue", EcosStoryData.Dialogue(dialogue));
            return go;
        }

        // Surco con un camote: solo se puede excavar con la coa (GDD §8: la coa excava camotes y raíces).
        private static GameObject DigSpot(Vector3 pos, Transform parent)
        {
            GameObject go = PickupAt("Camote", pos, parent, 0.5f, 0);
            PickupItem p = go.GetComponent<PickupItem>();
            Set(p, "requiredItem", EcosDataSetup.Item("Coa"));
            Set(p, "requiredMessage", "Necesitas una coa para excavar. Pídesela al campesino, junto a la milpa.");
            Set(p, "verb", "Excavar");
            return go;
        }

        // Extremo de la cuerda del cenote profundo: E baja o sube (el destino se enlaza en BuildZona3).
        private static GameObject RopePoint(Vector3 pos, Transform parent, string prompt, string arrival, bool onlyWithRope)
        {
            var go = new GameObject(onlyWithRope ? "CuerdaBorde" : "CuerdaFondo");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite("Assets/Art/Icons/Cuerda.png");
            sr.sortingOrder = 5;
            var circle = go.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = 0.6f;
            var rope = go.AddComponent<RopeDescent>();
            Set(rope, "channels", Ch);
            Set(rope, "rope", EcosDataSetup.Item("Cuerda"));
            Set(rope, "prompt", prompt);
            Set(rope, "arrivalMessage", arrival);
            Set(rope, "lockedMessage", "Es muy hondo para bajar. Pide una cuerda al pescador, aquí junto al cenote.");
            Set(rope, "ropeVisual", sr);
            Set(rope, "showOnlyWithRope", onlyWithRope);
            Set(rope, "goingDown", onlyWithRope);   // la del borde baja; la del fondo sube
            Set(rope, "transitionText", onlyWithRope ? "Bajando por la cuerda…" : "Subiendo por la cuerda…");
            return go;
        }

        // Puerta que se abre con un objeto (GDD Zona 3): la cueva con la antorcha, el cenote con la cuerda.
        private static GameObject CreateGate(Vector3 pos, Transform parent, string itemId, string lockedMessage)
        {
            var go = new GameObject($"Puerta_{itemId}");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite("Assets/Art/Sprites/World/Oscuridad.png");   // oscuridad que desaparece con el objeto
            sr.sortingOrder = 5;

            var blocker = go.AddComponent<BoxCollider2D>();    // bloquea el paso
            blocker.size = new Vector2(1f, 1f);
            var zone = go.AddComponent<BoxCollider2D>();       // detecta al jugador para avisar qué falta
            zone.isTrigger = true;
            zone.size = new Vector2(2.2f, 2.2f);

            var gate = go.AddComponent<ItemGate>();
            Set(gate, "channels", Ch);
            Set(gate, "requiredItem", EcosDataSetup.Item(itemId));
            Set(gate, "blocker", blocker);
            Set(gate, "visual", sr);
            Set(gate, "lockedMessage", lockedMessage);
            return go;
        }

        // Escena 7 · Zona 3 (centro ceremonial, GDD Acto 2 · segunda mitad)
        public static void BuildZona3()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MapResult map = BuildMap(LoadMap("Zona3_Centro"), Theme.Ceremonial);

            Light2D sun = CreateGlobalLight(new Color(1f, 0.93f, 0.8f), 0.9f);
            GameObject player = CreatePlayer(map.playerStart);
            CreateSystems(player, "Zona 3 · Centro ceremonial", "");
            CreateCameraRig(player, map.width, map.height);
            InstantiatePrefab("HUD", BuildHUD);
            InstantiatePrefab("GameUI", BuildGameUI);
            CreateEventSystem();

            // Personajes del templo y del cenote
            ConfigureNpc(map.Spawned('O').First(), "Aj K'in Balam", "DL_AjKin_Inicio", "DL_AjKin_Repite");
            NPCDialogue guardian = ConfigureNpc(map.Spawned('U').First(), "Guardián", "DL_Guardian_Antorcha", "DL_Guardian_Repite");
            NPCDialogue pescador = ConfigureNpc(map.Spawned('X').First(), "Pescador", "DL_Pescador_Cuerda", "DL_Pescador_Repite");
            ConfigureNpc(map.Spawned('I').First(), "Chan", "DL_Chan", "DL_Chan_Repite");

            // Destinos del marcador de objetivo (en el lugar de cada objetivo)
            AddTarget(map.Spawned('O').First(), "ajkin", new Vector3(0f, 1.6f, 0f));
            AddTarget(guardian.gameObject, "guardian", new Vector3(0f, 1.6f, 0f));
            AddTarget(pescador.gameObject, "pescador", new Vector3(0f, 1.6f, 0f));
            var cueva = new GameObject("CentroCueva");
            cueva.transform.position = new Vector3(6.5f, map.height - 1 - 23 + 0.5f, 0f);
            AddTarget(cueva, "cueva", new Vector3(0f, 1.2f, 0f));
            // Subnivel: el fondo del cenote profundo se construye aparte, a la derecha del mapa y fuera de la
            // vista. Solo se llega por la cuerda, y la cámara queda limitada a ese espacio mientras se está ahí.
            // Soldados: cada uno patrulla entre su punto y el marcador ';' más cercano (ruta fija, GDD §4)
            LinkSoldierRoutes(map);

            // Cueva oscura: la luz global baja al entrar; la antorcha ilumina alrededor de Emiliano
            CreateDarkZone("CuevaOscura", map.caveBounds, sun, 0.08f);

            // NavMesh de la zona (antes de construir el subnivel, para que solo tome el mapa principal)
            BakeNavMesh("Zona3_Centro");

            MapResult sub = BuildMap(LoadMap("Zona3_Cenote"), Theme.Ceremonial);
            Vector3 subOffset = new(map.width + 20f, 0f, 0f);
            sub.grid.name = "Grid_FondoCenote";
            sub.props.name = "Objetos_FondoCenote";
            sub.grid.position += subOffset;
            sub.props.position += subOffset;
            Bounds subDark = sub.caveBounds;
            subDark.center += subOffset;
            CreateDarkZone("FondoCenoteOscuro", subDark, sun, 0.4f);

            var subBoundsGo = new GameObject("LimitesFondoCenote");
            PolygonCollider2D subBounds = subBoundsGo.AddComponent<PolygonCollider2D>();
            subBounds.isTrigger = true;
            subBounds.points = new[]
            {
                new Vector2(subOffset.x, 0f), new Vector2(subOffset.x + sub.width, 0f),
                new Vector2(subOffset.x + sub.width, sub.height), new Vector2(subOffset.x, sub.height),
            };
            subBoundsGo.layer = LayerMask.NameToLayer("Ignore Raycast");
            PolygonCollider2D mainBounds = GameObject.Find("LimitesCamara").GetComponent<PolygonCollider2D>();

            // Cuerda: la del borde (plaza) lleva al fondo y la del fondo regresa al borde
            GameObject ropeTop = map.Spawned('^').First();
            GameObject ropeBottom = sub.Spawned('_').First();
            AddTarget(ropeTop, "cenote", new Vector3(0f, 1.2f, 0f));   // la flecha lleva a la cuerda del borde
            var landingBottom = new GameObject("LlegadaFondo").transform;
            landingBottom.position = ropeBottom.transform.position + Vector3.right;
            var landingTop = new GameObject("LlegadaBorde").transform;
            landingTop.position = ropeTop.transform.position + Vector3.left;
            RopeDescent down = ropeTop.GetComponent<RopeDescent>();
            Set(down, "landing", landingBottom);
            Set(down, "destinationBounds", subBounds);
            RopeDescent up = ropeBottom.GetComponent<RopeDescent>();
            Set(up, "landing", landingTop);
            Set(up, "destinationBounds", mainBounds);

            // Cada fragmento cumple su objetivo al recogerse
            Set(map.Spawned('*').First().GetComponent<PickupItem>(), "completesQuest", EcosStoryData.Quest("QS_FragCueva"));
            Set(sub.Spawned('*').First().GetComponent<PickupItem>(), "completesQuest", EcosStoryData.Quest("QS_FragCenote"));

            // Salida al norte: el cenote sagrado (Zona 4, aún sin escena)
            var exit = new GameObject("SalidaZona");
            exit.transform.position = map.exitCenter;
            BoxCollider2D exitBox = exit.AddComponent<BoxCollider2D>();
            exitBox.isTrigger = true;
            exitBox.size = new Vector2(map.exitWidth, 1.6f);
            ZoneExit zoneExit = exit.AddComponent<ZoneExit>();
            Set(zoneExit, "channels", Ch);
            Set(zoneExit, "targetScene", "Zona4_Huida");
            Set(zoneExit, "titleCard", "Zona 4 · La huida");
            Set(zoneExit, "lockedMessage", "Aj K'in Balam debe ver los tres fragmentos antes de partir.");
            AddTarget(exit, "salida", new Vector3(0f, -0.6f, 0f));

            // Guion de la zona
            Zona3Story story = GameObject.Find("Sistemas").AddComponent<Zona3Story>();
            Set(story, "channels", Ch);
            Set(story, "ajKin", map.Spawned('O').First().GetComponent<NPCDialogue>());
            Set(story, "exit", zoneExit);
            Set(story, "jade", EcosDataSetup.Item("Jade"));
            Set(story, "antorcha", EcosStoryData.Quest("QS_Antorcha"));
            Set(story, "ajKinTalk", EcosStoryData.Quest("QS_AjKin"));
            Set(story, "cuerda", EcosStoryData.Quest("QS_Cuerda"));
            Set(story, "fragCueva", EcosStoryData.Quest("QS_FragCueva"));
            Set(story, "fragCenote", EcosStoryData.Quest("QS_FragCenote"));
            Set(story, "ajFinal", EcosStoryData.Quest("QS_AjFinal"));
            Set(story, "ajFinalDialogue", EcosStoryData.Dialogue("DL_AjKin_Final"));
            Set(story, "ajRepeat", EcosStoryData.Dialogue("DL_AjKin_Repite"));

            Save(scene, "Zona3_Centro");
        }

        private static GameObject WallDecor(string sprite, Vector3 pos, Transform parent)
        {
            var go = new GameObject(sprite);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite($"Assets/Art/Sprites/World/{sprite}.png");
            sr.sortingOrder = -40;   // sobre el muro, detrás de personajes y objetos
            return go;
        }

        private static GameObject FruitBush(Vector3 pos, Transform parent)
        {
            GameObject go = Prop("ArbustoFrutos", Sprite("Assets/Art/Sprites/World/ArbustoFrutos.png"), pos, parent, new Vector2(0.8f, 0.4f), 0.2f);
            PickupItem p = go.AddComponent<PickupItem>();
            Set(p, "channels", Ch);
            Set(p, "item", EcosDataSetup.Item("Frutos"));
            Set(p, "amount", 2);
            Set(p, "respawnSeconds", 35f);
            Set(p, "pickupVisual", go.GetComponent<SpriteRenderer>());
            Set(p, "depletedSprite", Sprite("Assets/Art/Sprites/World/Arbusto.png"));
            return go;
        }

        private static GameObject CampfireAt(Vector3 pos, Transform parent)
        {
            GameObject go = Prop("Fogata", Sprite("Assets/Art/Sprites/World/Fogata_0.png"), pos, parent, new Vector2(0.7f, 0.35f), 0.2f);
            SpriteFrameAnimator anim = go.AddComponent<SpriteFrameAnimator>();
            SetArray(anim, "frames", Enumerable.Range(0, 3).Select(i => (Object)Sprite($"Assets/Art/Sprites/World/Fogata_{i}.png")).ToArray());
            Set(anim, "framesPerSecond", 6f);
            Campfire fire = go.AddComponent<Campfire>();
            Set(fire, "channels", Ch);
            PointLight(go.transform, new Color(1f, 0.62f, 0.3f), 0.7f, 3.5f, new Vector3(0f, 0.4f, 0f));
            return go;
        }

        private static Light2D PointLight(Transform parent, Color color, float intensity, float radius, Vector3 offset)
        {
            var lightGo = new GameObject("Luz");
            lightGo.transform.SetParent(parent, false);
            lightGo.transform.localPosition = offset;
            Light2D light = lightGo.AddComponent<Light2D>();
            Set(light, "m_LightType", 3);
            light.color = color;
            light.intensity = intensity;
            light.pointLightOuterRadius = radius;
            light.pointLightInnerRadius = radius * 0.15f;
            return light;
        }

        private static GameObject PickupAt(string itemId, Vector3 pos, Transform parent, float scale, int startCharges)
        {
            ItemDefinition item = EcosDataSetup.Item(itemId);
            var go = new GameObject($"Recogible_{itemId}");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * scale;
            go.AddComponent<SpriteRenderer>().sprite = item.icon;
            var circle = go.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = 0.6f;
            PickupItem p = go.AddComponent<PickupItem>();
            Set(p, "channels", Ch);
            Set(p, "item", item);
            Set(p, "startCharges", startCharges);
            return go;
        }

        private static GameObject NpcAt(string character, Vector3 pos, Transform parent)
        {
            GameObject go = Prop(character, Sprite($"Assets/Art/Sprites/Characters/{character}/{character}_down_0.png"),
                pos, parent, new Vector2(0.5f, 0.3f), 0.15f);
            go.AddComponent<Animator>().runtimeAnimatorController = EcosArtSetup.CharacterController(character);
            return go;
        }

        private static NPCDialogue ConfigureNpc(GameObject npc, string displayName, string first, string repeat)
        {
            NPCDialogue d = npc.AddComponent<NPCDialogue>();
            Set(d, "channels", Ch);
            Set(d, "displayName", displayName);
            Set(d, "firstDialogue", EcosStoryData.Dialogue(first));
            if (repeat != null) Set(d, "repeatDialogue", EcosStoryData.Dialogue(repeat));
            Set(d, "animator", npc.GetComponent<Animator>());
            return d;
        }

        private static GameObject WaterAt(Vector3 pos, Transform parent)
        {
            var go = new GameObject("OrillaCenote");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(1.2f, 3f);
            WaterSource water = go.AddComponent<WaterSource>();
            Set(water, "channels", Ch);
            Set(water, "jicara", EcosDataSetup.Item("Jicara"));
            return go;
        }

        // Mata de hierba que se mueve todo el tiempo (animación de 3 cuadros), sobre el suelo del pastizal.
        private static GameObject GrassTuft(Vector3 pos, Transform parent)
        {
            var go = new GameObject("HierbaViva");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.AddComponent<SpriteRenderer>().sprite = Sprite("Assets/Art/Sprites/Enemies/HierbaMovida_0.png");
            go.GetComponent<SpriteRenderer>().sortingOrder = -45;
            SpriteFrameAnimator anim = go.AddComponent<SpriteFrameAnimator>();
            SetArray(anim, "frames", Enumerable.Range(0, 3).Select(i => (Object)Sprite($"Assets/Art/Sprites/Enemies/HierbaMovida_{i}.png")).ToArray());
            Set(anim, "framesPerSecond", 4f);
            return go;
        }

        private static void CreateSnake(Vector3 pos, GrassZone grass)
        {
            var go = new GameObject("Serpiente");
            go.transform.position = pos;
            var hitbox = go.AddComponent<CircleCollider2D>();   // área para recibir golpes del jugador
            hitbox.isTrigger = true;
            hitbox.radius = 0.45f;
            hitbox.offset = new Vector2(0f, 0.3f);

            var eyes = new GameObject("Ojos");
            eyes.transform.SetParent(go.transform, false);
            eyes.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            SpriteRenderer esr = eyes.AddComponent<SpriteRenderer>();
            esr.sprite = Sprite("Assets/Art/Sprites/Enemies/OjosSerpiente.png");
            esr.sortingOrder = -44;

            var body = new GameObject("Cuerpo");
            body.transform.SetParent(go.transform, false);
            SpriteRenderer ssr = body.AddComponent<SpriteRenderer>();
            ssr.sprite = Sprite("Assets/Art/Sprites/Enemies/Serpiente_0.png");

            Snake snake = go.AddComponent<Snake>();
            Set(snake, "stats", AssetDatabase.LoadAssetAtPath<EnemyStats>($"{EcosDataSetup.Data}/Stats/ES_Serpiente.asset"));
            Set(snake, "channels", Ch);
            Set(snake, "snakeRenderer", ssr);
            SetArray(snake, "snakeFrames", new Object[] { Sprite("Assets/Art/Sprites/Enemies/Serpiente_0.png"), Sprite("Assets/Art/Sprites/Enemies/Serpiente_1.png") });
            Set(snake, "grassZone", grass);
            Set(snake, "eyesRenderer", esr);
        }

        private static void AddTarget(GameObject go, string id, Vector3 offset)
        {
            ObjectiveTarget t = go.AddComponent<ObjectiveTarget>();
            Set(t, "id", id);
            Set(t, "markerOffset", offset);
        }

        private static void AddTriggerBox(GameObject go, Vector2 worldCenter, Vector2 size)
        {
            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.offset = worldCenter - (Vector2)go.transform.position;
            box.size = size;
        }

        // ───────────────── Jugador y sistemas ─────────────────

        public static GameObject CreatePlayer(Vector3 position)
        {
            var go = new GameObject("Player") { tag = "Player" };
            go.transform.position = position;

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CapsuleCollider2D col = go.AddComponent<CapsuleCollider2D>();
            col.direction = CapsuleDirection2D.Horizontal;
            col.size = new Vector2(0.55f, 0.32f);
            col.offset = new Vector2(0f, 0.16f);

            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite("Assets/Art/Sprites/Characters/Emiliano/Emiliano_down_0.png");
            Animator animator = visual.AddComponent<Animator>();
            animator.runtimeAnimatorController = EcosArtSetup.CharacterController("Emiliano");

            var prompt = new GameObject("IconoE");
            prompt.transform.SetParent(go.transform, false);
            SpriteRenderer psr = prompt.AddComponent<SpriteRenderer>();
            psr.sprite = Sprite("Assets/Art/Icons/UI/TeclaE.png");
            psr.sortingOrder = 100;
            prompt.SetActive(false);

            var input = go.AddComponent<PlayerInputReader>();
            Set(input, "actions", AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputAssetPath));

            var move = go.AddComponent<PlayerMovement2D>();
            Set(move, "stats", EcosDataSetup.PlayerStats);
            Set(move, "input", input);
            Set(move, "animator", animator);
            Set(move, "visual", visual.transform);

            AudioSource playerAudio = go.AddComponent<AudioSource>();   // pasos, golpes y daño
            playerAudio.playOnAwake = false;

            var health = go.AddComponent<PlayerHealth>();
            Set(health, "audioSource", playerAudio);
            Set(health, "hurtClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/dano.wav"));
            Set(health, "stats", EcosDataSetup.PlayerStats);
            Set(health, "channels", Ch);
            Set(health, "spriteRenderer", sr);
            Set(health, "movement", move);

            var interactor = go.AddComponent<PlayerInteractor>();
            Set(interactor, "input", input);
            Set(interactor, "channels", Ch);
            Set(interactor, "promptIcon", prompt.transform);

            // Partículas de retroalimentación: impacto del golpe y polvo al caer la piedra
            ParticleSystem hitFx = CreateBurstParticles(go.transform, "ParticulasGolpe", new Color(1f, 0.92f, 0.55f), 3f, 0.14f);
            ParticleSystem dustFx = CreateBurstParticles(go.transform, "ParticulasPolvo", new Color(0.78f, 0.68f, 0.52f), 1.6f, 0.12f);

            // Clic izquierdo: golpe o arma equipada
            var attack = go.AddComponent<PlayerAttack>();
            Set(attack, "stats", EcosDataSetup.PlayerStats);
            Set(attack, "channels", Ch);
            Set(attack, "input", input);
            Set(attack, "movement", move);
            Set(attack, "visual", visual.transform);
            Set(attack, "hitParticles", hitFx);
            Set(attack, "audioSource", playerAudio);
            Set(attack, "swingClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/golpe_aire.wav"));
            Set(attack, "hitClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/golpe_impacto.wav"));

            var footsteps = go.AddComponent<PlayerFootsteps>();
            Set(footsteps, "movement", move);
            Set(footsteps, "source", playerAudio);
            SetArray(footsteps, "steps", Enumerable.Range(1, 4).Select(i => (Object)AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/paso_{i}.wav")).ToArray());

            // Clic derecho: lanzar piedra
            var thrower = go.AddComponent<PlayerThrow>();
            Set(thrower, "stats", EcosDataSetup.PlayerStats);
            Set(thrower, "channels", Ch);
            Set(thrower, "input", input);
            Set(thrower, "movement", move);
            Set(thrower, "stone", EcosDataSetup.Item("Piedra"));
            Set(thrower, "projectileSprite", Sprite("Assets/Art/Sprites/FX/PiedraLanzada.png"));
            Set(thrower, "dustParticles", dustFx);

            // Ctrl: agacharse y esconderse
            var stealth = go.AddComponent<PlayerStealth>();
            Set(stealth, "channels", Ch);
            Set(stealth, "movement", move);
            Set(stealth, "visual", sr);

            // Antorcha: luz cálida alrededor de Emiliano al equiparla o en lugares oscuros
            Light2D torchLight = PointLight(go.transform, new Color(1f, 0.72f, 0.38f), 1.1f, 4.5f, new Vector3(0f, 0.5f, 0f));
            torchLight.enabled = false;
            var torch = go.AddComponent<PlayerTorchLight>();
            Set(torch, "channels", Ch);
            Set(torch, "torch", EcosDataSetup.Item("Antorcha"));
            Set(torch, "torchLight", torchLight);

            EnsureFolder(PrefabsFolder);
            PrefabUtility.SaveAsPrefabAssetAndConnect(go, $"{PrefabsFolder}/Player.prefab", InteractionMode.AutomatedAction);
            return go;
        }

        private static void CreateSystems(GameObject player, string zoneTitle, string objective)
        {
            var go = new GameObject("Sistemas");
            var survival = go.AddComponent<SurvivalSystem>();
            Set(survival, "config", EcosDataSetup.Survival);
            Set(survival, "channels", Ch);
            Set(survival, "movement", player.GetComponent<PlayerMovement2D>());
            Set(survival, "health", player.GetComponent<PlayerHealth>());

            var lives = go.AddComponent<LivesSystem>();
            Set(lives, "channels", Ch);
            Set(lives, "player", player.GetComponent<PlayerHealth>());
            Set(lives, "movement", player.GetComponent<PlayerMovement2D>());

            // Sonido de fondo de la selva (día) y de la noche (Zona 2), en loop
            AudioSource daySound = go.AddComponent<AudioSource>();
            daySound.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/ambiente_selva_dia.mp3");
            daySound.loop = true;
            daySound.playOnAwake = false;
            AudioSource nightSound = go.AddComponent<AudioSource>();
            nightSound.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/ambiente_selva_noche.mp3");
            nightSound.loop = true;
            nightSound.playOnAwake = false;
            var ambient = go.AddComponent<AmbientAudio>();
            Set(ambient, "channels", Ch);
            Set(ambient, "daySource", daySound);
            Set(ambient, "nightSource", nightSound);

            var director = go.AddComponent<GameplayDirector>();
            Set(director, "channels", Ch);
            Set(director, "playerStats", EcosDataSetup.PlayerStats);
            Set(director, "survival", EcosDataSetup.Survival);
            Set(director, "zoneTitle", zoneTitle);
            Set(director, "initialObjective", objective);
        }

        // ───────────────── Cámara (Cinemachine + Pixel Perfect + Confiner 2D + Impulse) ─────────────────

        private struct CameraRig
        {
            public CameraShakerTrigger shakeTrigger;
        }

        private static CameraRig CreateCameraRig(GameObject player, int width, int height)
        {
            Vector3 start = new(player.transform.position.x, player.transform.position.y, -10f);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = start;
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = OrthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.2f, 0.12f);
            camGo.AddComponent<AudioListener>();
            AddPostProcessing(cam);
            camGo.AddComponent<CinemachineBrain>();
            PixelPerfectCamera ppc = camGo.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = EcosArtSetup.PPU;
            ppc.refResolutionX = RefWidth;
            ppc.refResolutionY = RefHeight;
            // Render a resolución fija y escalado: misma vista en cualquier ventana, sin la advertencia de resolución impar.
            ppc.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            ppc.cropFrame = PixelPerfectCamera.CropFrame.StretchFill;

            var bounds = new GameObject("LimitesCamara");
            PolygonCollider2D poly = bounds.AddComponent<PolygonCollider2D>();
            poly.isTrigger = true;
            poly.points = new[] { new Vector2(0, 0), new Vector2(width, 0), new Vector2(width, height), new Vector2(0, height) };
            bounds.layer = LayerMask.NameToLayer("Ignore Raycast");

            var vGo = new GameObject("CM Camara Jugador");
            vGo.transform.position = start;
            CinemachineVirtualCamera vcam = vGo.AddComponent<CinemachineVirtualCamera>();
            vcam.Follow = player.transform;
            vcam.m_Lens.OrthographicSize = OrthoSize;
            CinemachineFramingTransposer body = vcam.AddCinemachineComponent<CinemachineFramingTransposer>();
            body.m_XDamping = 0.5f;
            body.m_YDamping = 0.5f;
            body.m_DeadZoneWidth = 0.08f;
            body.m_DeadZoneHeight = 0.08f;
            body.m_CameraDistance = 10f;
            CinemachineConfiner2D confiner = vGo.AddComponent<CinemachineConfiner2D>();
            confiner.m_BoundingShape2D = poly;
            confiner.m_Damping = 0.3f;
            vGo.AddComponent<CinemachineImpulseListener>();
            vGo.AddComponent<CinemachinePixelPerfect>();

            var shaker = new GameObject("SacudidaCamara");
            shaker.AddComponent<CinemachineImpulseSource>();
            CameraShaker cs = shaker.AddComponent<CameraShaker>();
            Set(cs, "trigger", Ch.playerDamaged);
            Set(cs, "force", 0.45f);
            CameraShakerTrigger trigger = shaker.AddComponent<CameraShakerTrigger>();

            return new CameraRig { shakeTrigger = trigger };
        }

        // Ráfaga de partículas reutilizable: se coloca en el punto y se emite con Emit(n) (sin crear objetos).
        private static ParticleSystem CreateBurstParticles(Transform parent, string name, Color color, float speed, float size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 64;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 0f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.05f;

            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule colorLife = ps.colorOverLifetime;
            colorLife.enabled = true;
            colorLife.color = fade;
            ParticleSystem.SizeOverLifetimeModule sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            renderer.sortingOrder = 80;
            return ps;
        }

        // Arbusto con escondite alrededor (GDD §4: agachado junto a un arbusto, los enemigos no te ven).
        private static GameObject BushAt(Vector3 pos, Transform parent)
        {
            GameObject go = Prop("Arbusto", Sprite("Assets/Art/Sprites/World/Arbusto.png"), pos, parent, new Vector2(0.8f, 0.4f), 0.2f);
            var hide = new GameObject("Escondite");
            hide.transform.SetParent(go.transform, false);
            var area = hide.AddComponent<CircleCollider2D>();
            area.isTrigger = true;
            area.radius = 0.85f;
            area.offset = new Vector2(0f, 0.3f);
            hide.AddComponent<HidingSpot>();
            return go;
        }

        private static Light2D CreateGlobalLight(Color color, float intensity)
        {
            var go = new GameObject("Luz Global 2D");
            Light2D light = go.AddComponent<Light2D>();
            Set(light, "m_LightType", 4);
            light.color = color;
            light.intensity = intensity;
            return light;
        }


        // ───────────────── Post-processing (DE · pulido visual) ─────────────────

        private static VolumeProfile postProfile;

        // Perfil común: Bloom solo para lo que brilla (fuego, jade, antorchas), viñeta suave y color más vivo.
        private static VolumeProfile PostProfile()
        {
            if (postProfile != null) return postProfile;
            const string path = "Assets/Settings/PP_Ecos.asset";
            AssetDatabase.DeleteAsset(path);
            postProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(postProfile, path);

            Bloom bloom = postProfile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.65f);
            Vignette vignette = postProfile.Add<Vignette>(true);
            vignette.intensity.Override(0.28f);
            vignette.smoothness.Override(0.45f);
            vignette.color.Override(new Color(0.05f, 0.04f, 0.03f));
            ColorAdjustments color = postProfile.Add<ColorAdjustments>(true);
            color.saturation.Override(12f);
            color.contrast.Override(8f);

            foreach (VolumeComponent c in postProfile.components)
            {
                c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(c, postProfile);
            }
            EditorUtility.SetDirty(postProfile);
            AssetDatabase.SaveAssets();
            return postProfile;
        }

        // Activa el post-processing en la cámara y agrega el volumen global con la viñeta roja al recibir daño.
        private static void AddPostProcessing(Camera cam)
        {
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            var go = new GameObject("PostProcesado");
            Volume volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = PostProfile();
            PostFXFeedback feedback = go.AddComponent<PostFXFeedback>();
            Set(feedback, "channels", Ch);
        }

        // ───────────────── Intro narrada (estilo Deltarune) ─────────────────

        public static void BuildIntro()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.AddComponent<AudioListener>();
            AddPostProcessing(cam);

            GameObject root = MakeCanvas("Intro", 10);
            Image background = Img(root.transform, "Fondo", Pixel, Color.black);
            Stretch(background.rectTransform);

            // Ilustración arriba (320x180 escalada x3, sin suavizar) y narración abajo
            Image panel = Img(root.transform, "Cuadro", null, Color.white);
            panel.preserveAspect = true;
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(960f, 540f));
            CanvasGroup panelGroup = panel.gameObject.AddComponent<CanvasGroup>();

            TMP_Text narration = MakeText(root.transform, "Narracion", "", 40, new Color(0.95f, 0.93f, 0.86f), FontStyles.Normal, TextAlignmentOptions.TopLeft);
            Place(narration.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -310f), new Vector2(1300f, 230f));
            CanvasGroup textGroup = narration.gameObject.AddComponent<CanvasGroup>();

            TMP_Text help = MakeText(root.transform, "Ayuda", "E  continuar     Esc  saltar", 22, new Color(0.55f, 0.55f, 0.55f), FontStyles.Normal, TextAlignmentOptions.Right);
            Place(help.rectTransform, new Vector2(1f, 0f), new Vector2(-40f, 30f), new Vector2(600f, 40f));

            AudioSource music = root.AddComponent<AudioSource>();
            music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/musica_intro.wav");
            music.loop = true;
            music.playOnAwake = false;
            AudioSource tickSource = root.AddComponent<AudioSource>();
            tickSource.playOnAwake = false;

            IntroDirector intro = root.AddComponent<IntroDirector>();
            Set(intro, "actions", AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputAssetPath));
            Set(intro, "panel", panel);
            Set(intro, "panelGroup", panelGroup);
            Set(intro, "text", narration);
            Set(intro, "textGroup", textGroup);
            Set(intro, "music", music);
            Set(intro, "tickSource", tickSource);
            Set(intro, "tick", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/texto_tick.wav"));
            SetArray(intro, "panels", Enumerable.Range(1, 6).Select(i => (Object)Sprite($"Assets/Art/Intro/intro_{i}.png")).ToArray());
            string[] lines =
            {
                "Hace casi quinientos años, en el norte de la península de Yucatán, los mayas vivían entre la selva, la milpa y los cenotes.",
                "Sus sacerdotes tallaron un jade con el glifo del tiempo. Decían que el jade guardaba los ecos de quienes vivieron antes.",
                "Hacia 1540 llegaron los soldados extranjeros. Mientras las aldeas ardían, el sacerdote Aj K'in Balam le pidió al jade una sola cosa: que la memoria de su pueblo no se perdiera.",
                "El jade escuchó. Se partió en tres fragmentos que quedaron escondidos: en la tierra de una aldea, en una cueva oscura y en el fondo de un cenote. Solo el pedazo con el glifo del tiempo cruzó los siglos.",
                "Cinco siglos después, ese glifo esperaba en la vitrina de un museo... a alguien que no supiera de dónde viene su historia.",
                "Alguien como Emiliano. Para volver, tendrá que reunir los tres fragmentos... y aprender lo que ese pueblo sabía.",
            };
            SerializedObject so = new SerializedObject(intro);
            SerializedProperty arr = so.FindProperty("lines");
            arr.arraySize = lines.Length;
            for (int i = 0; i < lines.Length; i++) arr.GetArrayElementAtIndex(i).stringValue = lines[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            CreateEventSystem();
            Save(scene, "Intro");
        }

        // ───────────────── Zona 4 · La huida (GDD Actos 3 y 4) ─────────────────

        public static void BuildZona4()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            string text = LoadMap("Zona4_Huida");
            MapResult map = BuildMap(text, Theme.Village);

            CreateGlobalLight(new Color(1f, 0.72f, 0.5f), 0.78f);   // la Zona 4 ocurre al atardecer (GDD §7)
            GameObject player = CreatePlayer(map.playerStart);
            CreateSystems(player, "Zona 4 · La huida", "");
            CreateCameraRig(player, map.width, map.height);
            InstantiatePrefab("HUD", BuildHUD);
            InstantiatePrefab("GameUI", BuildGameUI);
            CreateEventSystem();
            TimeTravelEffect timeTravel = CreateTimeTravelEffect();

            // Sak Nikte' (aviso al inicio y espera en el cenote) y Aj K'in Balam
            List<GameObject> saks = map.Spawned('S').OrderBy(s => s.transform.position.x).ToList();
            ConfigureNpc(saks[0], "Sak Nikte'", "DL_Z4_SakAviso", "DL_Z4_SakAviso");
            ConfigureNpc(saks[1], "Sak Nikte'", "DL_Z4_SakCenote", "DL_Z4_SakCenote");
            GameObject aj = map.Spawned('O').First();
            ConfigureNpc(aj, "Aj K'in Balam", "DL_Z4_AjRepite", "DL_Z4_AjRepite");
            GameObject altarGo = map.Spawned('@').First();
            AddTarget(aj, "cenote_sagrado", new Vector3(0f, 1.6f, 0f));
            AddTarget(altarGo, "altar_final", new Vector3(0f, 1.4f, 0f));

            // Llegada al cenote: una franja antes del agua lanza el diálogo con Aj K'in Balam
            var arrival = new GameObject("LlegadaCenote");
            arrival.transform.position = new Vector3(66.5f, map.height / 2f, 0f);
            BoxCollider2D arrivalBox = arrival.AddComponent<BoxCollider2D>();
            arrivalBox.isTrigger = true;
            arrivalBox.size = new Vector2(1.5f, map.height - 4f);
            AreaDialogueTrigger arrivalTalk = arrival.AddComponent<AreaDialogueTrigger>();
            Set(arrivalTalk, "channels", Ch);
            Set(arrivalTalk, "dialogue", EcosStoryData.Dialogue("DL_Z4_Llegada"));

            // Patrullas, refuerzos del capitán, milpa alta como escondite y NavMesh
            LinkSoldierRoutes(map);
            var reinforcements = new List<Object>();
            int n = 0;
            foreach (GameObject r in map.Spawned('?'))
            {
                var routeRoot = new GameObject($"RutaRefuerzo{++n}").transform;
                var a = new GameObject("Punto1").transform; a.SetParent(routeRoot, false); a.position = r.transform.position;
                var b = new GameObject("Punto2").transform; b.SetParent(routeRoot, false); b.position = new Vector3(66.5f, r.transform.position.y, 0f);
                SetArray(r.GetComponent<Soldier>(), "route", new Object[] { a, b });
                reinforcements.Add(r);
            }
            CreateMilpaHiding(text);
            BakeNavMesh("Zona4_Huida");
            foreach (Object r in reinforcements) ((GameObject)r).SetActive(false);   // aparecen al llegar al cenote

            // Guion de la zona
            Zona4Story story = GameObject.Find("Sistemas").AddComponent<Zona4Story>();
            Set(story, "channels", Ch);
            Set(story, "sakStart", saks[0]);
            Set(story, "altar", altarGo.GetComponent<FinalAltar>());
            Set(story, "jade", EcosDataSetup.Item("Jade"));
            Set(story, "jicara", EcosDataSetup.Item("Jicara"));
            SetArray(story, "reinforcements", reinforcements.ToArray());
            Set(story, "timeTravel", timeTravel);
            Set(story, "sakWarning", EcosStoryData.Dialogue("DL_Z4_SakAviso"));
            Set(story, "arrival", EcosStoryData.Dialogue("DL_Z4_Llegada"));
            Set(story, "farewell", EcosStoryData.Dialogue("DL_Z4_Despedida"));
            Set(story, "escape", EcosStoryData.Quest("QS_Huida"));
            Set(story, "uniteFragments", EcosStoryData.Quest("QS_UneFragmentos"));

            Save(scene, "Zona4_Huida");
        }

        // ───────────────── Desenlace · museo en el presente (GDD §5) ─────────────────

        public static void BuildFinal()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MapResult map = BuildMap(LoadMap("Prologo_Museo"), Theme.Museum);

            CreateGlobalLight(new Color(1f, 0.98f, 0.95f), 1f);
            GameObject player = CreatePlayer(map.playerStart);
            CreateCameraRig(player, map.width, map.height);
            InstantiatePrefab("HUD", BuildHUD);      // sin sistemas de supervivencia: solo objetivo y avisos
            InstantiatePrefab("GameUI", BuildGameUI);
            CreateEventSystem();

            ConfigureNpc(map.Spawned('M').First(), "Maestra", "DL_Final_MaestraRepite", "DL_Final_MaestraRepite");
            ConfigureNpc(map.Spawned('N').First(), "Compañero", "DL_Final_Companero", null);

            // Vitrinas: la coa y el metate (abajo) y la jícara del siglo XVI (donde estaba el jade)
            List<GameObject> lower = map.Spawned('V').OrderBy(v => v.transform.position.y).ThenBy(v => v.transform.position.x).ToList();
            Showcase(lower[0], "DL_Final_Coa", "Coa");
            Showcase(lower[1], "DL_Final_Metate", "Metate");
            GameObject jicaraCase = map.Spawned('J').First();
            Showcase(jicaraCase, "DL_Final_Jicara", "Jicara");
            AddTarget(jicaraCase, "vitrina", new Vector3(0f, 2.1f, 0f));

            FinalStory story = new GameObject("Sistemas").AddComponent<FinalStory>();
            Set(story, "channels", Ch);
            Set(story, "wakeUp", EcosStoryData.Dialogue("DL_Final_Despertar"));
            Set(story, "jicaraShowcase", EcosStoryData.Dialogue("DL_Final_Jicara"));
            Set(story, "teacher", EcosStoryData.Dialogue("DL_Final_Maestra"));
            Set(story, "visitShowcases", EcosStoryData.Quest("QS_Final_Vitrinas"));

            Save(scene, "Final_Museo");
        }

        // Vitrina con el objeto dentro y su placa: al acercarse se lee (AreaDialogueTrigger).
        private static void Showcase(GameObject vitrina, string dialogue, string icon)
        {
            var item = new GameObject($"Objeto_{icon}");
            item.transform.SetParent(vitrina.transform, false);
            item.transform.localPosition = new Vector3(0f, 0.85f, 0f);
            item.transform.localScale = Vector3.one * 0.55f;
            var sr = item.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite($"Assets/Art/Icons/{icon}.png");
            sr.sortingOrder = 10;

            var area = new GameObject("AreaVitrina");
            area.transform.SetParent(vitrina.transform, false);
            var circle = area.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = 1.4f;
            AreaDialogueTrigger t = area.AddComponent<AreaDialogueTrigger>();
            Set(t, "channels", Ch);
            Set(t, "dialogue", EcosStoryData.Dialogue(dialogue));
        }

        private static TimeTravelEffect CreateTimeTravelEffect()
        {
            GameObject fxCanvas = MakeCanvas("ViajeEnElTiempo", 30);
            CanvasGroup fxGroup = fxCanvas.AddComponent<CanvasGroup>();
            fxGroup.blocksRaycasts = false;
            var rings = new List<Image>();
            for (int i = 0; i < 6; i++)
            {
                Image r = Img(fxCanvas.transform, $"Anillo{i}", Sprite("Assets/Art/Icons/UI/Anillo.png"), new Color(1, 1, 1, 0));
                Place(r.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(320, 320));
                rings.Add(r);
            }
            Image flash = Img(fxCanvas.transform, "Destello", Pixel, new Color(1, 1, 1, 0));
            Stretch(flash.rectTransform);
            TimeTravelEffect effect = fxCanvas.AddComponent<TimeTravelEffect>();
            Set(effect, "group", fxGroup);
            SetArray(effect, "rings", rings.ToArray());
            Set(effect, "flash", flash);
            Set(effect, "travelSound", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/viaje_tiempo.wav"));
            return effect;
        }

        // Cada soldado patrulla entre su punto y el marcador ';' más cercano (ruta fija, GDD §4).
        private static void LinkSoldierRoutes(MapResult map)
        {
            List<Vector3> routeMarks = map.Markers(';').ToList();
            int index = 0;
            foreach (GameObject soldier in map.Spawned('!'))
            {
                Vector3 start = soldier.transform.position;
                Vector3 end = routeMarks.OrderBy(m => (m - start).sqrMagnitude).First();
                var routeRoot = new GameObject($"RutaSoldado{++index}").transform;
                var a = new GameObject("Punto1").transform; a.SetParent(routeRoot, false); a.position = start;
                var b = new GameObject("Punto2").transform; b.SetParent(routeRoot, false); b.position = end;
                SetArray(soldier.GetComponent<Soldier>(), "route", new Object[] { a, b });
            }
        }

        // Escondites de la milpa: una franja por cada tramo seguido de milpa en cada fila (no un solo rectángulo,
        // para que los pasillos abiertos entre bloques de milpa no cuenten como escondite).
        private static void CreateMilpaHiding(string mapText)
        {
            string[] rows = mapText.Replace("\r", "").Split('\n').Where(r => r.Length > 0).ToArray();
            int height = rows.Length;
            var parent = new GameObject("EsconditesMilpa").transform;
            for (int row = 0; row < height; row++)
            {
                int col = 0;
                while (col < rows[row].Length)
                {
                    if (rows[row][col] != 'm' && rows[row][col] != 'c') { col++; continue; }
                    int start = col;
                    while (col < rows[row].Length && (rows[row][col] == 'm' || rows[row][col] == 'c')) col++;
                    var strip = new GameObject($"Milpa_{row}_{start}");
                    strip.transform.SetParent(parent, false);
                    strip.transform.position = new Vector3((start + col) / 2f, height - 1 - row + 0.5f, 0f);
                    BoxCollider2D box = strip.AddComponent<BoxCollider2D>();
                    box.isTrigger = true;
                    box.size = new Vector2(col - start, 1f);
                    strip.AddComponent<HidingSpot>();
                }
            }
        }

        private static GameObject MilpaPlant(Vector3 pos, Transform parent)
        {
            var go = new GameObject("MilpaAlta");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.AddComponent<SpriteRenderer>().sprite = Sprite("Assets/Art/Sprites/World/Milpa.png");
            return go;
        }

        // Humo negro de una casa quemada (GDD §5: "el humo negro de la Zona 4 anuncia el avance español").
        private static GameObject SmokeAt(Vector3 pos, Transform parent)
        {
            var go = new GameObject("HumoNegro");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 3.5f);
            main.startSpeed = 0.1f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.6f);
            main.startColor = new Color(0.12f, 0.11f, 0.12f, 0.75f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 40;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = 6f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.25f;
            ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0.1f, 0.35f);   // el viento lo inclina un poco
            velocity.y = new ParticleSystem.MinMaxCurve(0.7f, 1.1f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule colorLife = ps.colorOverLifetime;
            colorLife.enabled = true;
            colorLife.color = fade;
            ParticleSystem.SizeOverLifetimeModule sizeLife = ps.sizeOverLifetime;
            sizeLife.enabled = true;
            sizeLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 2.2f));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            renderer.sortingOrder = 90;
            ps.Play();
            return go;
        }

        // Altar del cenote sagrado: une los tres fragmentos de jade (FinalAltar).
        private static GameObject FinalAltarAt(Vector3 pos, Transform parent)
        {
            GameObject go = Prop("AltarSagrado", Sprite("Assets/Art/Sprites/World/Altar.png"), pos, parent, new Vector2(0.8f, 0.4f), 0.2f);
            go.transform.localScale = Vector3.one * 1.3f;
            FinalAltar altar = go.AddComponent<FinalAltar>();
            Set(altar, "channels", Ch);
            Set(altar, "jade", EcosDataSetup.Item("Jade"));
            PointLight(go.transform, new Color(0.31f, 0.89f, 0.94f), 0.9f, 3.5f, new Vector3(0f, 0.5f, 0f));
            return go;
        }

        // ───────────────── Zona 3: altar, soldado y zona oscura ─────────────────

        // Altar de guardado (GDD Zona 3: "dos altares de guardado"): funciona como la fogata, con luz de jade.
        private static GameObject AltarAt(Vector3 pos, Transform parent)
        {
            GameObject go = Prop("Altar", Sprite("Assets/Art/Sprites/World/Altar.png"), pos, parent, new Vector2(0.8f, 0.4f), 0.2f);
            Campfire altar = go.AddComponent<Campfire>();
            Set(altar, "channels", Ch);
            Set(altar, "promptFirst", "Rezar en el altar (guardar)");
            Set(altar, "promptRest", "Descansar en el altar");
            PointLight(go.transform, new Color(0.45f, 0.95f, 0.8f), 0.6f, 2.6f, new Vector3(0f, 0.4f, 0f));
            return go;
        }

        // Soldado español: sprite animado, NavMeshAgent, cono de visión en el suelo e indicador ? / !.
        private static GameObject CreateSoldier(Vector3 pos, Transform parent)
        {
            GameObject go = NpcAt("Soldado", pos, parent);   // sprite y Animator del soldado
            Object.DestroyImmediate(go.GetComponent<BoxCollider2D>());
            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.3f;
            col.offset = new Vector2(0f, 0.2f);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;

            NavMeshAgent agent = go.AddComponent<NavMeshAgent>();
            agent.agentTypeID = NavMesh.GetSettingsByIndex(0).agentTypeID;
            agent.radius = 0.3f;
            agent.height = 0.6f;
            agent.updateRotation = false;
            agent.updateUpAxis = false;

            // Cono de visión: malla en el suelo (amarillo patrulla, naranja sospecha, rojo persecución)
            var cone = new GameObject("ConoVision");
            cone.transform.SetParent(go.transform, false);
            cone.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            MeshFilter filter = cone.AddComponent<MeshFilter>();
            MeshRenderer coneRenderer = cone.AddComponent<MeshRenderer>();
            coneRenderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
            coneRenderer.sortingOrder = -30;

            var icon = new GameObject("Alerta");
            icon.transform.SetParent(go.transform, false);
            icon.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            TextMeshPro text = icon.AddComponent<TextMeshPro>();
            text.text = string.Empty;
            text.fontSize = 7f;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.rectTransform.sizeDelta = new Vector2(2f, 1f);
            text.sortingOrder = 120;

            Soldier soldier = go.AddComponent<Soldier>();
            Set(soldier, "stats", AssetDatabase.LoadAssetAtPath<EnemyStats>($"{EcosDataSetup.Data}/Stats/ES_Soldado.asset"));
            Set(soldier, "channels", Ch);
            Set(soldier, "animator", go.GetComponent<Animator>());
            Set(soldier, "body", go.GetComponent<SpriteRenderer>());
            Set(soldier, "coneFilter", filter);
            Set(soldier, "coneRenderer", coneRenderer);
            Set(soldier, "alertIcon", text);
            return go;
        }

        // Zona oscura (cueva, fondo del cenote): al entrar baja la luz global; la antorcha ilumina alrededor.
        private static void CreateDarkZone(string name, Bounds bounds, Light2D globalLight, float intensity)
        {
            if (bounds.size == Vector3.zero) return;
            var go = new GameObject(name);
            go.transform.position = bounds.center;
            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(bounds.size.x, bounds.size.y);
            DarkZone zone = go.AddComponent<DarkZone>();
            Set(zone, "globalLight", globalLight);
            Set(zone, "darkIntensity", intensity);
        }

        // ───────────────── Jaguar y NavMesh 2D (Zona 2) ─────────────────

        private static GameObject CreateJaguar(Vector3 pos, Transform parent)
        {
            var go = new GameObject("Jaguar");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Sprite("Assets/Art/Sprites/Enemies/Jaguar_right_0.png");
            sr.sortingOrder = 5;

            NavMeshAgent agent = go.AddComponent<NavMeshAgent>();
            agent.agentTypeID = NavMesh.GetSettingsByIndex(0).agentTypeID;
            agent.radius = 0.3f;
            agent.height = 0.6f;
            agent.updateRotation = false;
            agent.updateUpAxis = false;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;
            var col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.3f;

            var jaguar = go.AddComponent<Jaguar>();
            Set(jaguar, "stats", AssetDatabase.LoadAssetAtPath<EnemyStats>($"{EcosDataSetup.Data}/Stats/ES_Jaguar.asset"));
            Set(jaguar, "channels", Ch);
            Set(jaguar, "spriteRenderer", sr);
            SetArray(jaguar, "rightFrames", Enumerable.Range(0, 4).Select(i => (Object)Sprite($"Assets/Art/Sprites/Enemies/Jaguar_right_{i}.png")).ToArray());
            SetArray(jaguar, "leftFrames", Enumerable.Range(0, 4).Select(i => (Object)Sprite($"Assets/Art/Sprites/Enemies/Jaguar_left_{i}.png")).ToArray());
            return go;
        }

        // Hornea la NavMesh 2D de la zona. Por defecto todo es no caminable (área 1); el suelo se marca
        // caminable (área 0) y los objetos sólidos quedan como obstáculos (área 1) sobre el suelo.
        private const int WalkableArea = 0;
        private const int NotWalkableArea = 1;

        private static void BakeNavMesh(string zoneName)
        {
            GameObject ground = GameObject.Find("Suelo");
            var walkable = ground.AddComponent<NavMeshModifier>();
            walkable.overrideArea = true;
            walkable.area = WalkableArea;

            // Muros, agua y follaje (tiles de colisión): no caminables
            var solidTiles = GameObject.Find("Colision").AddComponent<NavMeshModifier>();
            solidTiles.overrideArea = true;
            solidTiles.area = NotWalkableArea;

            GameObject props = GameObject.Find("Objetos");
            foreach (Collider2D col in props.GetComponentsInChildren<Collider2D>())
            {
                if (col.isTrigger) continue;
                var obstacle = col.gameObject.AddComponent<NavMeshModifier>();
                obstacle.overrideArea = true;
                obstacle.area = NotWalkableArea;
            }

            var surfaceGo = new GameObject("NavMesh Surface");
            surfaceGo.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);   // NavMeshPlus 2D: superficie en el plano XY
            NavMeshSurface surface = surfaceGo.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.agentTypeID = NavMesh.GetSettingsByIndex(0).agentTypeID;
            surface.defaultArea = NotWalkableArea;
            surfaceGo.AddComponent<CollectSources2d>();
            RootSources2d roots = surfaceGo.AddComponent<RootSources2d>();
            roots.RootSources = new List<GameObject> { GameObject.Find("Grid"), props };

            surface.BuildNavMesh();
            if (surface.navMeshData == null) throw new System.InvalidOperationException($"El horneado de la NavMesh de {zoneName} no generó datos.");

            string path = $"{ScenesFolder}/{zoneName}_NavMesh.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(surface.navMeshData, path);
            int triangles = NavMesh.CalculateTriangulation().indices.Length / 3;
            Debug.Log($"[Ecos] NavMesh 2D de {zoneName} horneada: {triangles} triángulos, límites {surface.navMeshData.sourceBounds} → {path}");

            // Verificación: el suelo de la guarida del jaguar debe ser transitable y un muro de la selva no.
            NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
            Vector3 vmin = Vector3.positiveInfinity, vmax = Vector3.negativeInfinity;
            foreach (Vector3 v in tri.vertices) { vmin = Vector3.Min(vmin, v); vmax = Vector3.Max(vmax, v); }
            Debug.Log($"[Ecos] NavMesh vértices: min {vmin} max {vmax}");
        }

        // ───────────────── Prefabs de interfaz ─────────────────

        private static void InstantiatePrefab(string name, System.Func<GameObject> build)
        {
            string path = $"{PrefabsFolder}/{name}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab != null)
            {
                PrefabUtility.InstantiatePrefab(prefab);
                return;
            }
            GameObject go = build();
            PrefabUtility.SaveAsPrefabAssetAndConnect(go, path, InteractionMode.AutomatedAction);
        }

        /// <summary>Elimina los prefabs de interfaz para que se reconstruyan con la versión actual.</summary>
        public static void ResetUIPrefabs()
        {
            AssetDatabase.DeleteAsset($"{PrefabsFolder}/HUD.prefab");
            AssetDatabase.DeleteAsset($"{PrefabsFolder}/GameUI.prefab");
        }

        private static GameObject BuildHUD()
        {
            GameObject root = MakeCanvas("HUD", 10);
            CanvasGroup rootGroup = root.AddComponent<CanvasGroup>();
            rootGroup.blocksRaycasts = false;
            Transform t = root.transform;

            Image vignette = Img(t, "VinietaDano", Sprite("Assets/Art/Icons/UI/Vinieta.png"), new Color(0.75f, 0f, 0f, 0f));
            Stretch(vignette.rectTransform);

            RectTransform bars = Panel(t, "Barras", new Vector2(0, 1), new Vector2(30, -30), new Vector2(470, 160), new Color(0f, 0f, 0f, 0.4f));
            Image health = Bar(bars, "Vida", 0, new Color(0.85f, 0.22f, 0.2f));
            Image hunger = Bar(bars, "Hambre", 1, new Color(0.93f, 0.68f, 0.2f));
            Image thirst = Bar(bars, "Sed", 2, new Color(0.3f, 0.7f, 0.9f));

            RectTransform stats = Panel(t, "Progreso", new Vector2(1, 1), new Vector2(-30, -30), new Vector2(360, 160), new Color(0f, 0f, 0f, 0.4f));
            Label(stats, "EtiquetaPuntos", "PUNTOS", 24, new Vector2(20, -14), new Vector2(320, 30), new Color(1f, 0.85f, 0.5f));
            TMP_Text score = Label(stats, "Puntos", "0", 46, new Vector2(20, -42), new Vector2(320, 56), Color.white, FontStyles.Bold);
            Icon(stats, "IconoIntentos", Sprite("Assets/Art/Icons/UI/Intento.png"), new Vector2(22, -110));
            TMP_Text lives = Label(stats, "Intentos", "x 3", 32, new Vector2(66, -104), new Vector2(110, 44), Color.white, FontStyles.Bold);
            Icon(stats, "IconoJade", Sprite("Assets/Art/Icons/Jade.png"), new Vector2(190, -110));
            TMP_Text jade = Label(stats, "Jade", "0/3", 32, new Vector2(234, -104), new Vector2(110, 44), new Color(0.55f, 0.9f, 0.7f), FontStyles.Bold);

            RectTransform objPanel = Panel(t, "Objetivo", new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(980, 84), new Color(0f, 0f, 0f, 0.5f));
            Label(objPanel, "EtiquetaObjetivo", "OBJETIVO", 20, new Vector2(24, -8), new Vector2(300, 26), new Color(0.55f, 0.9f, 0.7f));
            TMP_Text objective = Label(objPanel, "TextoObjetivo", "", 32, new Vector2(24, -34), new Vector2(930, 44), Color.white);
            objective.enableAutoSizing = true;   // las instrucciones largas se ajustan en vez de salirse del panel
            objective.fontSizeMin = 20;
            objective.fontSizeMax = 32;

            RectTransform promptPanel = Panel(t, "Interaccion", new Vector2(0.5f, 0), new Vector2(0, 140), new Vector2(620, 60), new Color(0.95f, 0.9f, 0.78f, 0.92f));
            CanvasGroup promptGroup = promptPanel.gameObject.AddComponent<CanvasGroup>();
            TMP_Text prompt = MakeText(promptPanel, "TextoInteraccion", "", 30, new Color(0.17f, 0.11f, 0.09f));
            Stretch(prompt.rectTransform);

            RectTransform toastPanel = Panel(t, "Aviso", new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(1000, 70), new Color(0f, 0f, 0f, 0.6f));
            CanvasGroup toastGroup = toastPanel.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            TMP_Text toast = MakeText(toastPanel, "TextoAviso", "", 32, Color.white);
            Stretch(toast.rectTransform);

            HUDController hud = root.AddComponent<HUDController>();
            Set(hud, "channels", Ch);
            Set(hud, "rootGroup", rootGroup);
            Set(hud, "healthFill", health); Set(hud, "hungerFill", hunger); Set(hud, "thirstFill", thirst);
            Set(hud, "scoreText", score); Set(hud, "livesText", lives); Set(hud, "jadeText", jade);
            Set(hud, "objectiveText", objective);
            Set(hud, "promptText", prompt); Set(hud, "promptGroup", promptGroup);
            Set(hud, "toastText", toast); Set(hud, "toastGroup", toastGroup);
            Set(hud, "damageVignette", vignette);
            SetArray(hud, "survivalPanels", new Object[] { bars.gameObject, stats.gameObject });
            return root;
        }

        private static Image Bar(RectTransform parent, string name, int row, Color color)
        {
            float y = -22 - row * 46;
            Icon(parent, $"Icono{name}", Sprite($"Assets/Art/Icons/UI/{name}.png"), new Vector2(18, y - 2));
            Image bg = Img(parent, $"Fondo{name}", Pixel, new Color(0.08f, 0.07f, 0.06f, 0.85f));
            Place(bg.rectTransform, new Vector2(0, 1), new Vector2(70, y), new Vector2(380, 26));
            Image fill = Img(bg.transform, $"Barra{name}", Pixel, color);
            Stretch(fill.rectTransform, 3f);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 1f;
            return fill;
        }

        private static void Icon(Transform parent, string name, Sprite sprite, Vector2 pos)
        {
            Image img = Img(parent, name, sprite, Color.white);
            img.preserveAspect = true;
            Place(img.rectTransform, new Vector2(0, 1), pos, new Vector2(40, 40));
        }

        private static TMP_Text Label(Transform parent, string name, string text, float size, Vector2 pos, Vector2 box,
            Color color, FontStyles style = FontStyles.Normal)
        {
            TMP_Text tmp = MakeText(parent, name, text, size, color, style, TextAlignmentOptions.Left);
            Place(tmp.rectTransform, new Vector2(0, 1), pos, box);
            return tmp;
        }

        // ───────────────── Guardado y Build Profile ─────────────────

        private static void Save(Scene scene, string name)
        {
            string path = $"{ScenesFolder}/{name}.unity";
            EditorSceneManager.SaveScene(scene, path);
            Debug.Log($"[Ecos] Escena construida: {path}");
        }

        /// <summary>Orden del juego: menú → museo → selva (y las siguientes zonas cuando existan).</summary>
        public static void ConfigureBuildScenes()
        {
            string[] order = { "MainMenu", "Intro", "Prologo_Museo", "Zona1_Selva", "Zona2_Aldea", "Zona3_Centro", "Zona4_Huida", "Final_Museo", "GameOver" };
            EditorBuildSettings.scenes = order
                .Select(n => $"{ScenesFolder}/{n}.unity")
                .Where(p => System.IO.File.Exists(p))
                .Select(p => new EditorBuildSettingsScene(p, true))
                .ToArray();
            AssetDatabase.DeleteAsset($"{ScenesFolder}/SampleScene.unity");
        }
    }
}
