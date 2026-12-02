using System.Linq;
using Ecos.Core;
using Ecos.Data;
using UnityEditor;
using UnityEngine;
using static Ecos.EditorTools.EcosEditorUtil;

namespace Ecos.EditorTools
{
    /// <summary>
    /// Contenido narrativo como datos: diálogos del Guion técnico, objetivos y las 10 entradas del Códice (GDD §8).
    /// </summary>
    public static class EcosStoryData
    {
        private const string D = EcosDataSetup.Data;

        public static DialogueData Dialogue(string name) => AssetDatabase.LoadAssetAtPath<DialogueData>($"{D}/Dialogues/{name}.asset");
        public static QuestData Quest(string name) => AssetDatabase.LoadAssetAtPath<QuestData>($"{D}/Quests/{name}.asset");

        public static void CreateAll()
        {
            GameChannels ch = EcosDataSetup.Channels;

            // Canales nuevos
            ch.dialogueRequested = LoadOrCreate<DialogueEvent>($"{D}/Events/DE_DialogoSolicitado.asset");
            ch.dialogueFinished = LoadOrCreate<DialogueEvent>($"{D}/Events/DE_DialogoTerminado.asset");
            ch.tutorial = LoadOrCreate<StringEvent>($"{D}/Events/SE_Tutorial.asset");
            ch.hudVisible = LoadOrCreate<BoolEvent>($"{D}/Events/BE_HUDVisible.asset");
            ch.nightChanged = LoadOrCreate<BoolEvent>($"{D}/Events/BE_Noche.asset");
            ch.quests = LoadOrCreate<QuestState>($"{D}/ST_Objetivos.asset");
            Set(ch.quests, "channels", ch);

            CreateCodex(ch);
            CreateItems();

            // Objetivos
            QuestAsset("QS_Museo_Jade", "museo_jade", "Ve a la vitrina del fondo a la derecha y examina el jade (E)", 100, "jade");
            QuestData findWater = QuestAsset("QS_EncuentraAgua", "encuentra_agua", "Encuentra agua: sigue el sacbé (camino blanco) al este, hasta el cenote", 150, "cenote");
            QuestData fillRest = QuestAsset("QS_LlenaJicara", "llena_jicara", "Llena la jícara en la orilla del cenote (E) y guarda en la fogata (E)", 150, "fogata");
            QuestAsset("QS_SigueSak", "sigue_sak", "Sigue a Sak Nikte' por el sacbé del norte hasta la aldea", 200, "salida");

            // Zona 2 · objetivos (GDD §7, Zona 2)
            QuestData confianza = QuestAsset("QS_Confianza", "confianza_aldea", "Gánate la confianza: habla con el campesino, junto a la milpa (este)", 100, "campesino");
            QuestData ayudaCampesino = QuestAsset("QS_AyudaCampesino", "ayuda_campesino", "Excava 3 camotes en los surcos de la milpa con la coa (E)", 150, "milpa");
            QuestData entregaCamotes = QuestAsset("QS_EntregaCamotes", "entrega_camotes", "Lleva los 3 camotes al campesino, en la orilla de la milpa", 100, "campesino");
            QuestData llevaJade = QuestAsset("QS_LlevaJade", "lleva_jade", "Sigue el sacbé al norte hasta el centro ceremonial", 200, "salida");

            // Zona 3 · objetivos (GDD §7, Zona 3 y Acto 2)
            QuestData antorchaQ = QuestAsset("QS_Antorcha", "pide_antorcha", "Pide una antorcha al guardián, frente a la entrada del templo", 80, "guardian");
            QuestData ajKinQ = QuestAsset("QS_AjKin", "habla_ajkin", "Entra al templo (centro) y habla con Aj K'in Balam", 100, "ajkin");
            QuestData cuerdaQ = QuestAsset("QS_Cuerda", "pide_cuerda", "Pide una cuerda al pescador, junto al cenote profundo (este)", 80, "pescador");
            QuestData fragCueva = QuestAsset("QS_FragCueva", "frag_cueva", "Entra a la cueva oscura (oeste) con la antorcha y toma el jade", 150, "cueva");
            QuestData fragCenote = QuestAsset("QS_FragCenote", "frag_cenote", "Usa la cuerda en el borde del cenote profundo (E) y toma el jade del fondo", 150, "cenote");
            QuestData ajFinal = QuestAsset("QS_AjFinal", "ajkin_final", "Lleva los tres fragmentos a Aj K'in Balam, dentro del templo", 200, "ajkin");

            // Zona 4 · objetivos (GDD §7, Zona 4 y Actos 3-4) y desenlace
            QuestAsset("QS_Huida", "huida", "Cruza la milpa hacia el este hasta el cenote sagrado sin que te atrapen", 250, "cenote_sagrado");
            QuestAsset("QS_UneFragmentos", "une_fragmentos", "Une los tres fragmentos en el altar del cenote sagrado (E)", 300, "altar_final");
            QuestAsset("QS_Final_Vitrinas", "final_vitrinas", "Recorre las vitrinas de la sala maya", 100, "vitrina");

            CodexEntry jicara = AssetDatabase.LoadAssetAtPath<CodexEntry>($"{D}/Codex/CX_Jicara.asset");

            // ESCENA 1 · Museo
            DialogueAsset("DL_Museo_Intro", null, null, null, null,
                L("Maestra", "Muy bien, grupo: tienen diez minutos para recorrer la sala maya."),
                L("Maestra", "Emiliano, para tu tarea te toca el fragmento de jade con glifo. Está al fondo de la sala, a la derecha."),
                L("Emiliano", "Al fondo a la derecha… vamos a ver qué tiene de especial.", true));
            DialogueAsset("DL_Museo_Placa", null, null, null, null,
                L("Placa", "Fragmento de jade con glifo. Procedencia: Yucatán."),
                L("Emiliano", "Tarea de historia: describir tres objetos mayas… ¿y esto qué es?", true));
            DialogueAsset("DL_Museo_Maestra", null, null, null, null,
                L("Maestra", "Emiliano, recuerda: necesitas describir tres objetos mayas para la tarea."),
                L("Maestra", "Y por favor, nada de tocar las vitrinas."));
            DialogueAsset("DL_Museo_Companero", null, null, null, null,
                L("Compañero", "¿Ya viste el jade del fondo? Dicen que el glifo brilla raro…"),
                L("Emiliano", "Seguro es la luz de la vitrina.", true));

            // ESCENA 2 · Despertar (viñetas 04–05)
            DialogueAsset("DL_Despertar", null, null, null, null, L("Emiliano", "¿Dónde… estoy? Esto no es el museo."));
            DialogueAsset("DL_Sed", null, null, null, null,
                L("Emiliano", "Tengo mucha sed."),
                L("Emiliano", "Escucho agua… creo que viene del este. Seguiré ese camino blanco.", true));

            // ESCENA 4 · Hierba alta (viñeta 08)
            DialogueAsset("DL_HierbaAlta", null, null, null, null, L("Emiliano", "Algo se mueve ahí… mejor lo rodeo.", true));

            // ESCENA 5 · Primera identificación (viñetas 09–11)
            DialogueAsset("DL_Sak_Encuentro", jicara, null, findWater, fillRest,
                L("Sak Nikte'", "Ba'ax ka wa'alik? ¿De dónde vienes con esa ropa tan extraña?"),
                L("Emiliano", "Yo… no sé cómo llegué aquí."),
                L("Sak Nikte'", "Eso que cargas es un luch, una jícara. Sirve para llevar agua. Mira, así se llena."));
            DialogueAsset("DL_Sak_SinJicara", null, null, null, null,
                L("Sak Nikte'", "Ba'ax ka wa'alik? ¿De dónde vienes con esa ropa tan extraña?"),
                L("Emiliano", "Yo… no sé cómo llegué aquí."),
                L("Sak Nikte'", "Tienes sed, se nota. Vi algo tirado en el sacbé, el camino blanco. Tráelo y te enseño a usarlo."));
            DialogueAsset("DL_Sak_Recordatorio", null, null, null, null,
                L("Sak Nikte'", "Llena el luch en la orilla del cenote y descansa junto al fuego. Después te llevo con mi gente."));
            DialogueAsset("DL_Sak_Aldea", null, null, null, null,
                L("Sak Nikte'", "Ven, te llevo a la aldea. Ahí sabrán qué hacer contigo."));
            DialogueAsset("DL_Sak_Camino", null, null, null, null,
                L("Sak Nikte'", "Sígueme por el sacbé y no te alejes. La selva no perdona a los distraídos."));

            // ZONA 2 · Aldea y milpa (Acto 2, primera mitad)
            DialogueAsset("DL_Z2_Sak", null, null, null, null,
                L("Sak Nikte'", "Esta es nuestra aldea. Mi gente no sabe de dónde vienes, pero aquí nadie se queda sin comida."),
                L("Emiliano", "Gracias… no sé cómo pagarles esto.", true));
            DialogueAsset("DL_Z2_SakRepite", null, null, null, null,
                L("Sak Nikte'", "Ve con la abuela, el comerciante o el campesino. Ellos te enseñarán lo que necesitas."));
            DialogueAsset("DL_Abuela_Metate", Entry("CX_Metate"), null, null, null,
                L("Abuela", "Esa piedra que tengo aquí a mi lado es un metate. Con la mano se muele el maíz hasta hacer masa, y con ella se prepara el waaj."),
                L("Emiliano", "Parece una piedra plana… pero ya entiendo para qué sirve.", true));
            DialogueAsset("DL_Abuela_Repite", null, null, null, null,
                L("Abuela", "¿Ya probaste el waaj? Se come mejor cuando está caliente."));
            DialogueAsset("DL_Comerciante_Cacao", Entry("CX_Cacao"), EcosDataSetup.Item("Cacao"), null, null,
                L("Comerciante", "Estas son semillas de cacao. Sirven como moneda: con ellas se compra casi todo en el mercado."),
                L("Comerciante", "Toma una. Eres nuevo en la aldea; te la regalo."));
            DialogueAsset("DL_Comerciante_Repite", null, null, null, null,
                L("Comerciante", "Cuida tus semillas. Valen mucho más de lo que parecen."));
            DialogueAsset("DL_Campesino_Coa", Entry("CX_Coa"), EcosDataSetup.Item("Coa"), null, ayudaCampesino,
                L("Campesino", "Esta es la coa. Con ella abrimos la tierra y sacamos camotes y raíces. Toma, te la presto."),
                L("Campesino", "En los surcos de la milpa, aquí al este, hay camotes. Acércate a cada uno y pulsa E para excavar."),
                L("Campesino", "Tráeme tres. Así sabré que puedo confiar en ti."));
            DialogueAsset("DL_Campesino_Recuerda", null, null, null, null,
                L("Campesino", "Los camotes están en los surcos de la milpa. Excava con cuidado."));
            DialogueAsset("DL_Campesino_Recompensa", null, EcosDataSetup.Item("Jade"), entregaCamotes, null,
                L("Campesino", "Tres camotes… cumpliste. Ahora la aldea te debe algo."),
                L("Campesino", "Este jade lo encontramos en la tierra de nuestros abuelos. Guárdalo bien."),
                L("Emiliano", "Jade… la piedra verde del museo. Entonces sí es importante.", true));
            DialogueAsset("DL_Glifo_Hacha", Entry("CX_Hacha"), null, null, null,
                L("Placa", "Glifo del taller: un hacha de pedernal con mango de madera."),
                L("Emiliano", "Es un hacha tallada en piedra; con eso se corta leña. Hay una justo aquí, junto al glifo: pulsa E para tomarla.", true));
            DialogueAsset("DL_Artesano_Cuchillo", Entry("CX_Cuchillo"), EcosDataSetup.Item("Cuchillo"), null, null,
                L("Artesano", "Este es un cuchillo de obsidiana. Viene de tierras lejanas; es muy filoso."),
                L("Artesano", "Quédatelo. Sirve para cortar lianas, pero con cuidado."));
            DialogueAsset("DL_Artesano_Repite", null, null, null, null,
                L("Artesano", "No te cortes. La obsidiana no perdona."));

            // ZONA 3 · Centro ceremonial (Acto 2, segunda mitad)
            DialogueAsset("DL_Guardian_Antorcha", Entry("CX_Antorcha"), EcosDataSetup.Item("Antorcha"), antorchaQ, fragCueva,
                L("Guardián", "Esta es una antorcha de ocote. Ilumina las cuevas y ahuyenta al jaguar."),
                L("Guardián", "La cueva oscura está al oeste del templo. Entra con luz, y no te alejes del fuego.", false));
            DialogueAsset("DL_Guardian_Repite", null, null, null, null,
                L("Guardián", "La cueva está al oeste del templo. No entres sin luz."));
            DialogueAsset("DL_Pescador_Cuerda", Entry("CX_Cuerda"), EcosDataSetup.Item("Cuerda"), cuerdaQ, fragCenote,
                L("Pescador", "Esta cuerda es de henequén. Sirve para bajar al cenote y volver a subir."),
                L("Pescador", "Al fondo del cenote profundo hay algo que brilla. Ve por él con cuidado."),
                L("Pescador", "Amárrala en el borde, ahí al norte de donde estoy, y pulsa E para bajar. Abajo, vuelve a la cuerda y pulsa E para subir."));
            DialogueAsset("DL_Pescador_Repite", null, null, null, null,
                L("Pescador", "El agua del cenote profundo está fría. No te confíes."));
            DialogueAsset("DL_AjKin_Inicio", Entry("CX_Jade"), null, ajKinQ, null,
                L("Aj K'in Balam", "Ese jade es un fragmento de un objeto que se rompió. Con sus tres partes se activa el regreso en el cenote sagrado."),
                L("Aj K'in Balam", "Busca los otros dos: uno en la cueva oscura, al oeste, y otro al fondo del cenote profundo, al este."),
                L("Aj K'in Balam", "Para la cueva necesitas la antorcha del guardián; para el cenote, la cuerda del pescador."));
            DialogueAsset("DL_AjKin_Repite", null, null, null, null,
                L("Aj K'in Balam", "El jade te guiará de vuelta. Busca los fragmentos que faltan."));
            DialogueAsset("DL_AjKin_Final", null, null, ajFinal, null,
                L("Aj K'in Balam", "Tienes los tres fragmentos. El regreso se activa en el cenote sagrado, al norte."),
                L("Aj K'in Balam", "Ve con cuidado: los soldados ya están en la selva.", true));
            DialogueData chan = DialogueAsset("DL_Chan", Entry("CX_Hulche"), EcosDataSetup.Item("Piedra"), null, null,
                L("Chan", "Soy Chan, cazador. Los soldados extranjeros ya vigilan los caminos del centro ceremonial."),
                L("Chan", "¿Ves la sombra amarilla frente a ellos? Es lo que alcanzan a ver. Si se pone roja, te descubrieron."),
                L("Chan", "Agáchate con Ctrl junto a un arbusto y no te verán. Si te estorban, lanza una piedra con clic derecho: irán a revisar el ruido."),
                L("Chan", "Toma estas piedras. Esto es un hul'che: lanza dardos lejos. Pronto te enseñaré a usarlo."));
            chan.givesAmount = 3;
            DialogueAsset("DL_Chan_Repite", null, null, null, null,
                L("Chan", "Agachado junto a los arbustos, los soldados no te ven. Una piedra los distrae."));
            DialogueAsset("DL_Glifo_Templo", null, null, null, null,
                L("Placa", "Glifo del templo: un ciclo de tiempo sobre el jade y el maíz."),
                L("Emiliano", "Los mayas contaban el tiempo con esos símbolos…", true));

            // ZONA 4 · La huida (Acto 3) y el cenote sagrado (Acto 4)
            DialogueAsset("DL_Z4_SakAviso", null, null, null, null,
                L("Sak Nikte'", "¡Emiliano! Los soldados del capitán Gonzalo de Arévalo llegaron a la aldea. La gente huyó al monte."),
                L("Sak Nikte'", "Tenemos que llegar al cenote sagrado, al este. Ve por la milpa y agáchate entre las plantas: ahí no te ven."),
                L("Sak Nikte'", "Yo me adelanto por el monte. Te espero en el cenote. ¡No dejes que te atrapen!"));
            DialogueAsset("DL_Z4_Llegada", null, null, null, null,
                L("Aj K'in Balam", "Llegaste. Los últimos de la aldea defendemos el cenote sagrado, pero ellos son muchos."),
                L("Emiliano", "No podemos ganar… La conquista ya está en los libros de historia. No puedo cambiarla.", true),
                L("Aj K'in Balam", "Une los tres fragmentos en el altar, junto al agua. Vete mientras aún hay tiempo."));
            DialogueAsset("DL_Z4_Despedida", null, null, null, null,
                L("Sak Nikte'", "Así que esto es adiós."),
                L("Emiliano", "Quédate con esto. Es tu luch, la jícara con la que me enseñaste a llevar agua."),
                L("Sak Nikte'", "La guardaré siempre. Que el jade te lleve a casa, Emiliano."));
            DialogueAsset("DL_Z4_SakCenote", null, null, null, null,
                L("Sak Nikte'", "Une los fragmentos en el altar, Emiliano. No hay tiempo."));
            DialogueAsset("DL_Z4_AjRepite", null, null, null, null,
                L("Aj K'in Balam", "El altar está junto al agua. Une ahí los tres fragmentos de jade."));
            DialogueAsset("DL_Glifo_Cenote", null, null, null, null,
                L("Placa", "Glifo del cenote sagrado: tres piezas de jade unidas sobre el agua."),
                L("Emiliano", "Los tres fragmentos… aquí es donde se activa el regreso.", true));

            // DESENLACE · Museo en el presente
            DialogueAsset("DL_Final_Despertar", null, null, null, null,
                L("Emiliano", "Estoy… otra vez en el museo. ¿Fue un sueño?", true),
                L("Emiliano", "Voy a ver las vitrinas una vez más.", true));
            DialogueAsset("DL_Final_Coa", null, null, null, null,
                L("Placa", "Coa. Palo plantador de madera. Yucatán."),
                L("Emiliano", "Con una como esta saqué camotes para el campesino.", true));
            DialogueAsset("DL_Final_Metate", null, null, null, null,
                L("Placa", "Metate y mano. Piedras para moler maíz."),
                L("Emiliano", "La abuela molía el maíz para el waaj en uno igual.", true));
            DialogueAsset("DL_Final_Jicara", null, null, null, null,
                L("Placa", "Jícara (luch). Siglo XVI. Procedencia: Yucatán."),
                L("Emiliano", "Es… la jícara que le dejé a Sak Nikte'. La guardó todo este tiempo.", true));
            DialogueAsset("DL_Final_Maestra", null, null, null, null,
                L("Maestra", "Emiliano, ¿ya tienes tus tres objetos para la tarea?"),
                L("Emiliano", "Sí, maestra. Y creo que ahora sí entiendo lo que significan."),
                L("Emiliano", "Conocer la historia de quienes vivieron aquí es la forma de no perderla.", true));
            DialogueAsset("DL_Final_MaestraRepite", null, null, null, null,
                L("Maestra", "Revisa bien las vitrinas antes de irnos."));
            DialogueAsset("DL_Final_Companero", null, null, null, null,
                L("Compañero", "¿Dónde estabas? Te perdiste un buen rato."),
                L("Emiliano", "Créeme… no me lo creerías.", true));

            EditorUtility.SetDirty(ch);
            AssetDatabase.SaveAssets();
            Debug.Log("[Ecos] Historia creada: diálogos del guion técnico, objetivos y Códice (10 entradas).");
        }

        // ───────────────── Códice (GDD §8, tabla de herramientas) ─────────────────

        private static void CreateCodex(GameChannels ch)
        {
            (string file, string id, string title, string usage, string note, string icon)[] entries =
            {
                ("CX_Jicara", "jicara", "Jícara (luch)", "Cargar agua: 3 tragos de +30 de sed.",
                    "El luch es el fruto seco y vaciado del jícaro. Ligero y resistente, se usaba como vasija para beber agua, servir atole y cacao o guardar semillas. Aún hoy, en comunidades mayas de Yucatán, las jícaras se usan en la vida diaria y en ofrendas.", "Jicara"),
                ("CX_Coa", "coa", "Coa", "Excavar camotes y raíces.",
                    "La coa es un palo plantador de madera con la punta endurecida al fuego. Con ella se abrían agujeros en la tierra para sembrar maíz, frijol y calabaza en la milpa, y también se sacaban raíces y tubérculos. Es una herramienta sencilla que todavía se usa en el campo.", "Coa"),
                ("CX_Metate", "metate", "Metate y mano", "Moler maíz para preparar waaj.",
                    "El metate es una piedra plana y la mano, otra piedra alargada para moler sobre ella. Con ellos se molía el maíz para hacer la masa del waaj, la tortilla, y de otras comidas. Moler era un trabajo diario y pesado en cada hogar maya.", "Metate"),
                ("CX_Cacao", "cacao", "Semillas de cacao", "Moneda de intercambio.",
                    "Las semillas de cacao eran muy valiosas: con ellas se preparaba una bebida espumosa para ocasiones importantes y también se usaban como moneda para intercambiar productos en los mercados. Tener cacao era una señal de riqueza.", "Cacao"),
                ("CX_Hacha", "hacha", "Hacha de pedernal", "Cortar leña y abrir paso en la selva.",
                    "El pedernal es una piedra dura que, al tallarse, deja filos cortantes. Unida a un mango de madera formaba un hacha para cortar ramas y leña. Los mayas no usaban metal en sus herramientas de todos los días: la piedra tallada era su tecnología.", "Hacha"),
                ("CX_Cuchillo", "cuchillo", "Cuchillo de obsidiana", "Cortar lianas; ataque mejorado.",
                    "La obsidiana es un vidrio volcánico de filo muy agudo. No existe en Yucatán: llegaba por comercio desde tierras altas lejanas, por eso era valiosa. Con ella se hacían navajas y cuchillos para cortar, tallar y preparar alimentos.", "Cuchillo"),
                ("CX_Antorcha", "antorcha", "Antorcha de ocote", "Iluminar cuevas; ahuyentar jaguares.",
                    "El ocote es madera de pino rica en resina, que arde con facilidad y durante mucho tiempo. Con astillas de ocote se hacían antorchas para iluminar caminos de noche, casas y cuevas. Por su valor, también se intercambiaba entre regiones.", "Antorcha"),
                ("CX_Cuerda", "cuerda", "Cuerda de henequén", "Bajar al cenote y subir desniveles.",
                    "El henequén es un agave de Yucatán. De sus hojas se sacan fibras resistentes con las que se hacían cuerdas, redes, bolsas y hamacas. Siglos después, el henequén se convirtió en una de las industrias más importantes de la península.", "Cuerda"),
                ("CX_Hulche", "hulche", "Hul'che (lanzadardos)", "Cazar y defenderse a distancia.",
                    "El hul'che es un propulsor de madera: alarga el brazo y permite lanzar dardos con más fuerza y a mayor distancia. Es una de las armas de caza más antiguas de Mesoamérica, anterior incluso al arco.", null),
                ("CX_Jade", "jade", "Fragmento de jade", "Pista del viaje; avanza la historia.",
                    "Para los mayas, el jade era la piedra más preciosa: su color verde se asociaba con el agua, el maíz y la vida. Se tallaba en cuentas, collares, máscaras y ofrendas, y se colocaba en los entierros de gobernantes.", "Jade"),
            };

            ch.codex.allEntries.Clear();
            foreach (var e in entries)
            {
                CodexEntry c = LoadOrCreate<CodexEntry>($"{D}/Codex/{e.file}.asset");
                c.id = e.id; c.title = e.title; c.usage = e.usage; c.culturalNote = e.note;
                c.illustration = e.icon != null ? Sprite($"Assets/Art/Icons/{e.icon}.png") : null;
                EditorUtility.SetDirty(c);
                ch.codex.allEntries.Add(c);
            }
            EditorUtility.SetDirty(ch.codex);
        }

        private static void CreateItems()
        {
            ItemDefinition jicara = EcosDataSetup.Item("Jicara");
            jicara.codexEntry = AssetDatabase.LoadAssetAtPath<CodexEntry>($"{D}/Codex/CX_Jicara.asset");
            EditorUtility.SetDirty(jicara);

            // Se muestran como "???" hasta que el Códice los identifica
            ItemDefinition cuchillo = EcosDataSetup.Item("Cuchillo");
            cuchillo.codexEntry = Entry("CX_Cuchillo");
            EditorUtility.SetDirty(cuchillo);
            ItemDefinition coa = EcosDataSetup.Item("Coa");
            coa.codexEntry = Entry("CX_Coa");
            EditorUtility.SetDirty(coa);
            ItemDefinition hacha = EcosDataSetup.Item("Hacha");
            hacha.codexEntry = Entry("CX_Hacha");
            EditorUtility.SetDirty(hacha);
            ItemDefinition antorcha = EcosDataSetup.Item("Antorcha");
            antorcha.codexEntry = Entry("CX_Antorcha");
            EditorUtility.SetDirty(antorcha);
            ItemDefinition cuerda = EcosDataSetup.Item("Cuerda");
            cuerda.codexEntry = Entry("CX_Cuerda");
            EditorUtility.SetDirty(cuerda);
            ItemDefinition jade = EcosDataSetup.Item("Jade");
            jade.codexEntry = Entry("CX_Jade");
            EditorUtility.SetDirty(jade);
        }

        // ───────────────── Utilidades ─────────────────

        private static CodexEntry Entry(string file) => AssetDatabase.LoadAssetAtPath<CodexEntry>($"{D}/Codex/{file}.asset");

        private static DialogueLine L(string speaker, string text, bool thought = false) =>
            new() { speaker = speaker == "Placa" ? "" : speaker, text = text, thought = thought };

        private static DialogueData DialogueAsset(string name, CodexEntry identifies, ItemDefinition gives,
            QuestData completes, QuestData starts, params DialogueLine[] lines)
        {
            DialogueData d = LoadOrCreate<DialogueData>($"{D}/Dialogues/{name}.asset");
            d.lines = lines.ToArray();
            d.identifies = identifies;
            d.givesItem = gives;
            d.completesQuest = completes;
            d.startsQuest = starts;
            EditorUtility.SetDirty(d);
            return d;
        }

        private static QuestData QuestAsset(string file, string id, string description, int score, string target)
        {
            QuestData q = LoadOrCreate<QuestData>($"{D}/Quests/{file}.asset");
            q.id = id; q.description = description; q.scoreOnComplete = score; q.targetId = target;
            EditorUtility.SetDirty(q);
            return q;
        }
    }
}
