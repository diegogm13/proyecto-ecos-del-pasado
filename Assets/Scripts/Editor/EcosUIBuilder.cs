using System.Collections.Generic;
using Ecos.Data;
using Ecos.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static Ecos.EditorTools.EcosEditorUtil;

namespace Ecos.EditorTools
{
    /// <summary>Construye la interfaz: HUD, GameUI (diálogo, Códice, inventario, pausa, tutorial) y menú principal.</summary>
    public static class EcosUIBuilder
    {
        public const string InputAssetPath = "Assets/Settings/Input/EcosControls.inputactions";

        private static readonly Color Dark = new(0.07f, 0.06f, 0.05f, 0.92f);
        private static readonly Color Jade = new(0.35f, 0.82f, 0.6f);
        private static readonly Color Parchment = new(0.94f, 0.88f, 0.74f, 1f);
        private static readonly Color Ink = new(0.2f, 0.13f, 0.09f);
        private static readonly Color ButtonColor = new(0.25f, 0.42f, 0.33f, 1f);

        public static Sprite Pixel => Sprite("Assets/Art/Icons/UI/Pixel.png");
        private static GameChannels Ch => EcosDataSetup.Channels;
        private static InputActionAsset Actions => AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputAssetPath);

        // ───────────────── Lienzos ─────────────────

        public static GameObject MakeCanvas(string name, int order)
        {
            var root = new GameObject(name, typeof(RectTransform));
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();
            return root;
        }

        public static void CreateEventSystem()
        {
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        // ───────────────── GameUI ─────────────────

        public static GameObject BuildGameUI()
        {
            GameObject root = MakeCanvas("GameUI", 20);
            Transform t = root.transform;

            // Tutorial (arriba)
            RectTransform tut = Panel(t, "Tutorial", new Vector2(0.5f, 1f), new Vector2(0, -130), new Vector2(1150, 64), new Color(0.95f, 0.9f, 0.78f, 0.93f));
            CanvasGroup tutGroup = tut.gameObject.AddComponent<CanvasGroup>();
            TMP_Text tutText = MakeText(tut, "Texto", "", 30, Ink);
            Stretch(tutText.rectTransform, 8f);
            TutorialUI tutorial = root.AddComponent<TutorialUI>();
            Set(tutorial, "channels", Ch); Set(tutorial, "group", tutGroup); Set(tutorial, "text", tutText);

            BuildDialogue(root);
            BuildCodexPopup(root);
            InventoryUI inventory = BuildInventory(root);
            BuildPause(root, inventory);
            BuildObjectiveMarker(root);
            return root;
        }

        private static void BuildDialogue(GameObject root)
        {
            RectTransform box = Panel(root.transform, "Dialogo", new Vector2(0.5f, 0f), new Vector2(0, 36), new Vector2(1500, 250), Dark);
            CanvasGroup group = box.gameObject.AddComponent<CanvasGroup>();
            Image border = Img(box, "Borde", Pixel, new Color(Jade.r, Jade.g, Jade.b, 0.9f));
            Place(border.rectTransform, new Vector2(0, 1), new Vector2(0, 0), new Vector2(1500, 5));

            Image frame = Img(box, "MarcoRetrato", Pixel, new Color(0.18f, 0.15f, 0.12f, 1f));
            Place(frame.rectTransform, new Vector2(0, 1), new Vector2(28, -30), new Vector2(190, 190));
            Image portrait = Img(frame.transform, "Retrato", null, Color.white);
            portrait.preserveAspect = true;
            Stretch(portrait.rectTransform, 6f);

            TMP_Text speaker = MakeText(box, "Nombre", "", 36, Jade, FontStyles.Bold, TextAlignmentOptions.TopLeft);
            Place(speaker.rectTransform, new Vector2(0, 1), new Vector2(250, -24), new Vector2(1000, 50));
            TMP_Text body = MakeText(box, "Texto", "", 33, Color.white, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            Place(body.rectTransform, new Vector2(0, 1), new Vector2(250, -78), new Vector2(1210, 150));
            TMP_Text hint = MakeText(box, "Continuar", "[E]", 28, Jade, FontStyles.Bold, TextAlignmentOptions.Right);
            Place(hint.rectTransform, new Vector2(1, 0), new Vector2(-28, 18), new Vector2(160, 40));

            DialogueUI ui = root.AddComponent<DialogueUI>();
            Set(ui, "channels", Ch); Set(ui, "actions", Actions); Set(ui, "group", group);
            Set(ui, "speakerText", speaker); Set(ui, "bodyText", body); Set(ui, "portraitImage", portrait);
            Set(ui, "continueHint", hint.gameObject);

            // Voces: sílabas cortas mientras aparece el texto (el mismo audio con un tono por personaje)
            AudioSource voice = root.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            Set(ui, "voiceSource", voice);
            SetArray(ui, "voiceClips", new Object[]
            {
                LoadVoiceClip("Assets/Audio/voz_humana_1.mp3"),   // voces humanas sin palabras (Pixabay)
                LoadVoiceClip("Assets/Audio/voz_humana_2.mp3"),
            });

            var portraits = new List<(string speaker, string sprite, float pitch)>
            {
                ("Emiliano", "Emiliano/Emiliano_down_0", 1.0f), ("Sak Nikte'", "SakNikte/SakNikte_down_0", 1.16f),
                ("Maestra", "Maestra/Maestra_down_0", 1.1f), ("Compañero", "Companero/Companero_down_0", 1.06f),
                ("Aj K'in Balam", "AjKinBalam/AjKinBalam_down_0", 0.82f), ("Abuela", "Abuela/Abuela_down_0", 1.04f),
                ("Campesino", "Campesino/Campesino_down_0", 0.9f), ("Artesano", "Artesano/Artesano_down_0", 0.93f),
                ("Comerciante", "Comerciante/Comerciante_down_0", 0.97f), ("Guardián", "Guardian/Guardian_down_0", 0.86f),
                ("Pescador", "Pescador/Pescador_down_0", 0.92f), ("Chan", "Chan/Chan_down_0", 0.95f),
            };
            var so = new SerializedObject(ui);
            SerializedProperty arr = so.FindProperty("portraits");
            arr.arraySize = portraits.Count;
            for (int i = 0; i < portraits.Count; i++)
            {
                SerializedProperty e = arr.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("speaker").stringValue = portraits[i].speaker;
                e.FindPropertyRelative("sprite").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/Sprites/Characters/{portraits[i].sprite}.png");
                e.FindPropertyRelative("voicePitch").floatValue = portraits[i].pitch;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Las voces se analizan en el juego para recortar sílabas: se importan descomprimidas en memoria.
        private static AudioClip LoadVoiceClip(string path)
        {
            if (AssetImporter.GetAtPath(path) is AudioImporter importer)
            {
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                if (settings.loadType != AudioClipLoadType.DecompressOnLoad)
                {
                    settings.loadType = AudioClipLoadType.DecompressOnLoad;
                    importer.defaultSampleSettings = settings;
                    importer.SaveAndReimport();
                }
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        private static void BuildCodexPopup(GameObject root)
        {
            RectTransform dim = Panel(root.transform, "Codice", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1920, 1080), new Color(0, 0, 0, 0.55f));
            Stretch(dim);
            CanvasGroup group = dim.gameObject.AddComponent<CanvasGroup>();
            // Se dibuja encima de la pausa y del inventario (BUG-021): canvas propio con orden mayor.
            Canvas overlay = dim.gameObject.AddComponent<Canvas>();
            overlay.overrideSorting = true;
            overlay.sortingOrder = 25;
            dim.gameObject.AddComponent<GraphicRaycaster>();

            RectTransform page = Panel(dim, "Pagina", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1040, 660), Parchment);
            Image band = Img(page, "Franja", Pixel, Jade);
            Place(band.rectTransform, new Vector2(0, 1), Vector2.zero, new Vector2(1040, 70));
            TMP_Text header = MakeText(band.transform, "Encabezado", "NUEVA ENTRADA EN EL CÓDICE", 32, Color.white, FontStyles.Bold);
            Stretch(header.rectTransform);

            Image ill = Img(page, "Ilustracion", null, Color.white);
            ill.preserveAspect = true;
            Place(ill.rectTransform, new Vector2(0, 1), new Vector2(50, -110), new Vector2(200, 200));
            TMP_Text title = MakeText(page, "Titulo", "", 52, Ink, FontStyles.Bold, TextAlignmentOptions.TopLeft);
            Place(title.rectTransform, new Vector2(0, 1), new Vector2(290, -110), new Vector2(700, 70));
            TMP_Text usage = MakeText(page, "Uso", "", 32, Ink, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            Place(usage.rectTransform, new Vector2(0, 1), new Vector2(290, -190), new Vector2(700, 110));
            TMP_Text note = MakeText(page, "Ficha", "", 30, Ink, FontStyles.Italic, TextAlignmentOptions.TopLeft);
            Place(note.rectTransform, new Vector2(0, 1), new Vector2(50, -340), new Vector2(940, 230));
            TMP_Text progress = MakeText(page, "Progreso", "", 28, new Color(0.25f, 0.5f, 0.38f), FontStyles.Bold, TextAlignmentOptions.Left);
            Place(progress.rectTransform, new Vector2(0, 0), new Vector2(50, 24), new Vector2(400, 40));
            TMP_Text hint = MakeText(page, "Continuar", "E para continuar", 26, Ink, FontStyles.Normal, TextAlignmentOptions.Right);
            Place(hint.rectTransform, new Vector2(1, 0), new Vector2(-40, 24), new Vector2(400, 40));

            CodexPopupUI ui = root.AddComponent<CodexPopupUI>();
            Set(ui, "channels", Ch); Set(ui, "actions", Actions); Set(ui, "group", group); Set(ui, "page", page);
            Set(ui, "titleText", title); Set(ui, "usageText", usage); Set(ui, "noteText", note);
            Set(ui, "progressText", progress); Set(ui, "illustration", ill);
        }

        private static InventoryUI BuildInventory(GameObject root)
        {
            RectTransform dim = Panel(root.transform, "Inventario", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.5f));
            Stretch(dim);
            CanvasGroup group = dim.gameObject.AddComponent<CanvasGroup>();
            RectTransform panel = Panel(dim, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1340, 720), Dark);
            TMP_Text title = MakeText(panel, "Titulo", "INVENTARIO", 40, Jade, FontStyles.Bold, TextAlignmentOptions.TopLeft);
            Place(title.rectTransform, new Vector2(0, 1), new Vector2(40, -26), new Vector2(500, 50));

            var slots = new Button[12];
            for (int i = 0; i < 12; i++)
            {
                int col = i % 4, row = i / 4;
                Image bg = Img(panel, $"Casilla{i + 1}", Pixel, new Color(0.2f, 0.17f, 0.14f, 1f));
                bg.raycastTarget = true;
                Place(bg.rectTransform, new Vector2(0, 1), new Vector2(40 + col * 150, -100 - row * 150), new Vector2(134, 134));
                Button b = bg.gameObject.AddComponent<Button>();
                b.targetGraphic = bg;
                ColorBlock cb = b.colors;
                cb.highlightedColor = new Color(1.4f, 1.4f, 1.2f);
                cb.pressedColor = new Color(0.7f, 0.9f, 0.8f);
                b.colors = cb;
                Image icon = Img(bg.transform, "Icono", null, Color.white);
                icon.preserveAspect = true;
                Stretch(icon.rectTransform, 14f);
                TMP_Text count = MakeText(bg.transform, "Cantidad", "", 26, Color.white, FontStyles.Bold, TextAlignmentOptions.BottomRight);
                Stretch(count.rectTransform, 8f);
                slots[i] = b;
            }

            TMP_Text dTitle = MakeText(panel, "DetalleTitulo", "", 36, Color.white, FontStyles.Bold, TextAlignmentOptions.TopLeft);
            Place(dTitle.rectTransform, new Vector2(0, 1), new Vector2(680, -100), new Vector2(620, 50));
            TMP_Text dBody = MakeText(panel, "DetalleTexto", "", 28, new Color(0.85f, 0.85f, 0.8f), FontStyles.Normal, TextAlignmentOptions.TopLeft);
            Place(dBody.rectTransform, new Vector2(0, 1), new Vector2(680, -160), new Vector2(620, 150));
            TMP_Text cProg = MakeText(panel, "CodiceProgreso", "", 30, Jade, FontStyles.Bold, TextAlignmentOptions.TopLeft);
            Place(cProg.rectTransform, new Vector2(0, 1), new Vector2(680, -330), new Vector2(620, 44));
            TMP_Text cList = MakeText(panel, "CodiceLista", "", 22, Color.white, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            cList.lineSpacing = -8f;
            Place(cList.rectTransform, new Vector2(0, 1), new Vector2(680, -376), new Vector2(620, 320));

            InventoryUI ui = root.AddComponent<InventoryUI>();
            Set(ui, "channels", Ch); Set(ui, "actions", Actions); Set(ui, "group", group);
            SetArray(ui, "slotButtons", slots);
            Set(ui, "detailTitle", dTitle); Set(ui, "detailBody", dBody);
            Set(ui, "codexList", cList); Set(ui, "codexProgress", cProg);
            return ui;
        }

        private static void BuildObjectiveMarker(GameObject root)
        {
            Image arrow = Img(root.transform, "FlechaObjetivo", Sprite("Assets/Art/Icons/UI/FlechaBorde.png"), Color.white);
            Place(arrow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(64, 64));
            TMP_Text dist = MakeText(arrow.transform, "Distancia", "", 26, new Color(1f, 0.85f, 0.35f), FontStyles.Bold);
            Place(dist.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, -52), new Vector2(160, 36));

            ObjectiveMarker marker = root.AddComponent<ObjectiveMarker>();   // en la raíz: la flecha se oculta sin desactivar el script
            Set(marker, "channels", Ch);
            Set(marker, "worldMarkerSprite", Sprite("Assets/Art/Icons/UI/Marcador.png"));
            Set(marker, "edgeArrow", arrow.rectTransform);
            Set(marker, "edgeDistance", dist);
        }

        private static void BuildPause(GameObject root, InventoryUI inventory)
        {
            RectTransform dim = Panel(root.transform, "Pausa", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.6f));
            Stretch(dim);
            CanvasGroup group = dim.gameObject.AddComponent<CanvasGroup>();
            RectTransform panel = Panel(dim, "Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620, 520), Dark);
            TMP_Text title = MakeText(panel, "Titulo", "PAUSA", 60, Jade, FontStyles.Bold);
            Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(500, 80));
            Button resume = MakeButton(panel, "Reanudar", "Reanudar", new Vector2(0, -170));
            Button menu = MakeButton(panel, "MenuPrincipal", "Menú principal", new Vector2(0, -280));
            Button quit = MakeButton(panel, "Salir", "Salir del juego", new Vector2(0, -390));

            PauseMenuUI ui = root.AddComponent<PauseMenuUI>();
            Set(ui, "actions", Actions); Set(ui, "group", group);
            Set(ui, "resumeButton", resume); Set(ui, "menuButton", menu); Set(ui, "quitButton", quit);
            Set(ui, "inventory", inventory);
        }

        // ───────────────── Menú principal ─────────────────

        public static void BuildMainMenuCanvas()
        {
            GameObject root = MakeCanvas("MenuPrincipal", 10);
            Transform t = root.transform;

            Image bg = Img(t, "Fondo", Sprite("Assets/Art/Icons/UI/TituloFondo.png"), Color.white);
            Stretch(bg.rectTransform);
            AspectRatioFitter fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 400f / 225f;
            Image shade = Img(t, "Sombra", Pixel, new Color(0f, 0f, 0f, 0.35f));
            Stretch(shade.rectTransform);

            // Panel principal
            RectTransform main = Group(t, "PanelPrincipal");
            TMP_Text shadowTitle = MakeText(main, "TituloSombra", "ECOS DEL PASADO", 132, new Color(0, 0, 0, 0.6f), FontStyles.Bold);
            Place(shadowTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(6, -126), new Vector2(1600, 170));
            TMP_Text title = MakeText(main, "Titulo", "ECOS DEL PASADO", 132, new Color(0.98f, 0.93f, 0.78f), FontStyles.Bold);
            Place(title.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -120), new Vector2(1600, 170));
            TMP_Text sub = MakeText(main, "Subtitulo", "Una aventura en el mundo maya del siglo XVI", 38, new Color(0.6f, 0.95f, 0.85f), FontStyles.Italic);
            Place(sub.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -290), new Vector2(1400, 60));
            Button start = MakeButton(main, "IniciarHistoria", "Iniciar historia", new Vector2(0, -470), true);
            Button howTo = MakeButton(main, "ComoJugar", "Cómo jugar", new Vector2(0, -580), true);
            Button credits = MakeButton(main, "Creditos", "Créditos", new Vector2(0, -690), true);
            Button quit = MakeButton(main, "Salir", "Salir", new Vector2(0, -800), true);
            TMP_Text version = MakeText(main, "Version", "Versión beta · Creación de Videojuegos", 24, new Color(1, 1, 1, 0.7f));
            Place(version.rectTransform, new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(900, 40));

            // Cómo jugar
            RectTransform how = Group(t, "PanelComoJugar");
            RectTransform howBox = Panel(how, "Caja", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1300, 820), Dark);
            TMP_Text howTitle = MakeText(howBox, "Titulo", "CÓMO JUGAR", 56, Jade, FontStyles.Bold);
            Place(howTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(1000, 80));
            TMP_Text howText = MakeText(howBox, "Texto",
                "<b>W A S D</b>  Moverse          <b>Shift</b>  Correr (la sed baja al doble)\n" +
                "<b>Ctrl</b>  Agacharse y esconderse          <b>E</b>  Interactuar / hablar / avanzar diálogo\n" +
                "<b>Clic izquierdo</b>  Golpear          <b>Clic derecho</b>  Lanzar piedra (distrae)\n" +
                "<b>Tab</b>  Inventario y Códice          <b>Esc</b>  Pausa\n\n" +
                "Sobrevive vigilando tu <color=#E05A50>vida</color>, tu <color=#EDB04A>hambre</color> y tu <color=#5AB4E0>sed</color>.\n" +
                "Los objetos que no conoces aparecen como <b>???</b>: habla con los mayas para aprender qué son.\n" +
                "Descansa en las fogatas para guardar. Tienes <b>3 intentos</b>: si los pierdes todos, la expedición termina.\n" +
                "Gana puntos al descubrir entradas del Códice, recoger objetos y cumplir objetivos.",
                30, Color.white, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            Place(howText.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(1180, 520));
            Button back1 = MakeButton(howBox, "Volver", "Volver", new Vector2(0, -700));

            // Créditos
            RectTransform cred = Group(t, "PanelCreditos");
            RectTransform credBox = Panel(cred, "Caja", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1200, 820), Dark);
            TMP_Text credTitle = MakeText(credBox, "Titulo", "CRÉDITOS", 56, Jade, FontStyles.Bold);
            Place(credTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(1000, 80));
            TMP_Text credText = MakeText(credBox, "Texto",
                "<b>Ecos del Pasado</b>\n\n" +
                "Israel Gomez Bonilla\nDavid Eduardo Quiroz Rivera\nDiego Garcia Martinez\n\n" +
                "Docente: Gerardo Ramírez Villarreal\nAsignatura: Creación de Videojuegos\n\n" +
                "<size=80%>Hecho con Unity 6 · URP 2D · Cinemachine · AI Navigation · Input System · TextMeshPro\n" +
                "Pixel art original generado por el equipo. Los nombres mayas y las fichas culturales\n" +
                "son propuestas del equipo y se revisarán con fuentes especializadas.</size>",
                32, Color.white);
            Place(credText.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -140), new Vector2(1100, 520));
            Button back2 = MakeButton(credBox, "Volver", "Volver", new Vector2(0, -700));

            MainMenuUI ui = root.AddComponent<MainMenuUI>();
            Set(ui, "channels", Ch);
            Set(ui, "playerStats", EcosDataSetup.PlayerStats);
            Set(ui, "survival", EcosDataSetup.Survival);
            Set(ui, "startButton", start); Set(ui, "howToButton", howTo);
            Set(ui, "creditsButton", credits); Set(ui, "quitButton", quit);
            Set(ui, "mainPanel", main.GetComponent<CanvasGroup>());
            Set(ui, "howToPanel", how.GetComponent<CanvasGroup>());
            Set(ui, "creditsPanel", cred.GetComponent<CanvasGroup>());
            SetArray(ui, "backButtons", new Object[] { back1, back2 });
        }

        // ───────────────── Primitivas ─────────────────

        private static RectTransform Group(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.AddComponent<CanvasGroup>();
            var rt = (RectTransform)go.transform;
            Stretch(rt);
            return rt;
        }

        public static Button MakeButton(Transform parent, string name, string label, Vector2 pos, bool big = false)
        {
            Image img = Img(parent, $"Boton{name}", Pixel, Color.white);
            img.raycastTarget = true;
            Place(img.rectTransform, new Vector2(0.5f, 1), pos, big ? new Vector2(520, 88) : new Vector2(440, 80));
            Button b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ColorBlock cb = b.colors;
            cb.normalColor = ButtonColor;
            cb.highlightedColor = new Color(0.35f, 0.62f, 0.47f);
            cb.selectedColor = new Color(0.35f, 0.62f, 0.47f);
            cb.pressedColor = new Color(0.18f, 0.3f, 0.24f);
            b.colors = cb;
            TMP_Text t = MakeText(img.transform, "Texto", label, big ? 40 : 34, Color.white, FontStyles.Bold);
            Stretch(t.rectTransform);
            return b;
        }

        public static RectTransform Panel(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
        {
            Image img = Img(parent, name, Pixel, color);
            Place(img.rectTransform, anchor, pos, size);
            return img.rectTransform;
        }

        public static Image Img(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static TMP_Text MakeText(Transform parent, string name, string text, float size, Color color,
            FontStyles style = FontStyles.Normal, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        public static void Stretch(RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }
    }
}
