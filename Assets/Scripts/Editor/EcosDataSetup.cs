using Ecos.Core;
using Ecos.Data;
using UnityEditor;
using UnityEngine;
using static Ecos.EditorTools.EcosEditorUtil;

namespace Ecos.EditorTools
{
    /// <summary>Crea los assets de datos (ScriptableObjects) con los valores del GDD.</summary>
    public static class EcosDataSetup
    {
        public const string Data = "Assets/Data";

        public static GameChannels Channels => AssetDatabase.LoadAssetAtPath<GameChannels>($"{Data}/GC_Canales.asset");
        public static CharacterStats PlayerStats => AssetDatabase.LoadAssetAtPath<CharacterStats>($"{Data}/Stats/CS_Emiliano.asset");
        public static SurvivalConfig Survival => AssetDatabase.LoadAssetAtPath<SurvivalConfig>($"{Data}/Stats/SC_Supervivencia.asset");
        public static ItemDefinition Item(string id) => AssetDatabase.LoadAssetAtPath<ItemDefinition>($"{Data}/Items/IT_{id}.asset");

        public static void CreateAll()
        {
            // Variables observadas por el HUD
            FloatVariable health = FloatVar("FV_Vida", 100f);
            FloatVariable hunger = FloatVar("FV_Hambre", 95f);
            FloatVariable thirst = FloatVar("FV_Sed", 70f);
            IntVariable score = IntVar("IV_Puntaje", 0, 0, 999999);
            IntVariable lives = IntVar("IV_Intentos", 3, 0, 9);
            IntVariable jade = IntVar("IV_FragmentosJade", 0, 0, 3);

            // Canales de evento
            GameChannels ch = LoadOrCreate<GameChannels>($"{Data}/GC_Canales.asset");
            ch.health = health; ch.hunger = hunger; ch.thirst = thirst;
            ch.score = score; ch.lives = lives; ch.jadeFragments = jade;
            ch.playerDamaged = LoadOrCreate<GameEvent>($"{Data}/Events/GE_JugadorDanado.asset");
            ch.playerDied = LoadOrCreate<GameEvent>($"{Data}/Events/GE_JugadorMuerto.asset");
            ch.gameOver = LoadOrCreate<GameEvent>($"{Data}/Events/GE_GameOver.asset");
            ch.checkpointReached = LoadOrCreate<Vector2Event>($"{Data}/Events/VE_Checkpoint.asset");
            ch.noiseMade = LoadOrCreate<Vector2Event>($"{Data}/Events/VE_Ruido.asset");
            ch.toast = LoadOrCreate<StringEvent>($"{Data}/Events/SE_Aviso.asset");
            ch.objective = LoadOrCreate<StringEvent>($"{Data}/Events/SE_Objetivo.asset");
            ch.interactPrompt = LoadOrCreate<StringEvent>($"{Data}/Events/SE_Interaccion.asset");
            ch.inventory = LoadOrCreate<InventoryState>($"{Data}/ST_Inventario.asset");
            ch.codex = LoadOrCreate<CodexState>($"{Data}/ST_Codice.asset");

            // Estadísticas y reglas (GDD §4 y §8)
            CharacterStats stats = LoadOrCreate<CharacterStats>($"{Data}/Stats/CS_Emiliano.asset");
            LoadOrCreate<SurvivalConfig>($"{Data}/Stats/SC_Supervivencia.asset");
            Enemy("ES_Serpiente", "Serpiente", 15f, 10f, 1.4f, true, DefeatBehaviour.Flee, 40);
            Enemy("ES_Jaguar", "Jaguar", 40f, 20f, 4f, false, DefeatBehaviour.Flee, 120);
            EnemyStats soldado = Enemy("ES_Soldado", "Soldado", 80f, 25f, 5f, false, DefeatBehaviour.Stun, 200);
            // GDD §4: cono de visión, alerta de 1.5 s (0.75 corriendo); §8: aturdido 10 s
            soldado.visionAngle = 70f; soldado.alertTime = 1.5f; soldado.loseSightTime = 2.5f;
            soldado.patrolSpeed = 1.5f; soldado.chaseSpeed = 3.3f; soldado.attackRange = 0.9f;
            soldado.attackCooldown = 1.2f; soldado.stunDuration = 10f; soldado.waypointWait = 1.2f;
            EditorUtility.SetDirty(soldado);

            // Códice y objetos de la Zona 1
            CodexEntry jicaraEntry = Codex("CX_Jicara", "jicara", "Jícara (luch)",
                "Cargar agua: 3 tragos de +30 de sed.",
                "El luch es el fruto seco y vaciado del jícaro. Ligero y resistente, se usaba como vasija " +
                "para beber agua, servir atole y cacao o guardar semillas. Aún hoy, en comunidades mayas de " +
                "Yucatán, las jícaras se usan en la vida diaria y en ofrendas.",
                "Assets/Art/Icons/Jicara.png");
            ch.codex.allEntries.RemoveAll(e => e == null);
            if (!ch.codex.allEntries.Contains(jicaraEntry)) ch.codex.allEntries.Add(jicaraEntry);

            ItemDefinition jicara = ItemDef("Jicara", "Jícara (luch)", "Jicara", ItemUse.Drink, 30f, 3, 1, 20);
            jicara.codexEntry = jicaraEntry;
            ItemDef("Frutos", "Frutos silvestres", "Frutos", ItemUse.Eat, 10f, 0, 10, 5);
            ItemDef("Piedra", "Piedra", "Piedra", ItemUse.None, 0f, 0, 10, 0);

            // Objetos de la Zona 2 (aldea y milpa)
            ItemDef("Camote", "Camote", "Camote", ItemUse.Eat, 15f, 0, 10, 5);
            ItemDef("Cacao", "Semillas de cacao", "Cacao", ItemUse.Currency, 0f, 0, 10, 0);
            ItemDef("Cuchillo", "Cuchillo de obsidiana", "Cuchillo", ItemUse.Weapon, 12f, 0, 1, 20);
            ItemDef("Jade", "Fragmento de jade", "Jade", ItemUse.KeyItem, 0f, 0, 1, 100);

            ItemDef("Coa", "Coa", "Coa", ItemUse.Tool, 0f, 0, 1, 20);
            ItemDef("Hacha", "Hacha de pedernal", "Hacha", ItemUse.Tool, 0f, 0, 1, 20);

            // Objetos de la Zona 3 (centro ceremonial)
            ItemDef("Antorcha", "Antorcha de ocote", "Antorcha", ItemUse.Weapon, 8f, 0, 1, 30);   // GDD §8: 8 de daño y ahuyenta al jaguar
            ItemDef("Cuerda", "Cuerda de henequén", "Cuerda", ItemUse.Tool, 0f, 0, 1, 30);

            foreach (Object o in new Object[] { ch, ch.codex, jicara, stats }) EditorUtility.SetDirty(o);
            AssetDatabase.SaveAssets();
            Debug.Log("[Ecos] Datos creados: variables, canales, estadísticas, Códice y objetos.");
        }

        private static FloatVariable FloatVar(string name, float initial, float min = 0f, float max = 100f)
        {
            FloatVariable v = LoadOrCreate<FloatVariable>($"{Data}/Variables/{name}.asset");
            Set(v, "initialValue", initial); Set(v, "minValue", min); Set(v, "maxValue", max);
            return v;
        }

        private static IntVariable IntVar(string name, int initial, int min, int max)
        {
            IntVariable v = LoadOrCreate<IntVariable>($"{Data}/Variables/{name}.asset");
            Set(v, "initialValue", initial); Set(v, "minValue", min); Set(v, "maxValue", max);
            return v;
        }

        private static EnemyStats Enemy(string file, string display, float hp, float dmg, float detect,
            bool stationary, DefeatBehaviour defeat, int score)
        {
            EnemyStats e = LoadOrCreate<EnemyStats>($"{Data}/Stats/{file}.asset");
            e.displayName = display; e.maxHealth = hp; e.damage = dmg; e.detectionRadius = detect;
            e.stationary = stationary; e.onDefeat = defeat; e.scoreOnDefeat = score;
            EditorUtility.SetDirty(e);
            return e;
        }

        private static CodexEntry Codex(string file, string id, string title, string usage, string note, string icon)
        {
            CodexEntry c = LoadOrCreate<CodexEntry>($"{Data}/Codex/{file}.asset");
            c.id = id; c.title = title; c.usage = usage; c.culturalNote = note;
            c.illustration = Sprite(icon);
            EditorUtility.SetDirty(c);
            return c;
        }

        private static ItemDefinition ItemDef(string id, string display, string icon, ItemUse use, float amount,
            int charges, int maxStack, int score)
        {
            ItemDefinition it = LoadOrCreate<ItemDefinition>($"{Data}/Items/IT_{id}.asset");
            it.id = id.ToLowerInvariant(); it.displayName = display; it.use = use; it.amount = amount;
            it.charges = charges; it.maxStack = maxStack; it.scoreOnPickup = score;
            it.icon = Sprite($"Assets/Art/Icons/{icon}.png");
            it.silhouette = Sprite($"Assets/Art/Icons/{icon}_silueta.png");
            EditorUtility.SetDirty(it);
            return it;
        }
    }
}
