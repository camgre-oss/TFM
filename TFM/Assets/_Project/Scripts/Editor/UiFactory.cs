using System.Collections.Generic;
using OurLiberty.Core;
using OurLiberty.Map;
using OurLiberty.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace OurLiberty.Editor
{
    // Builds the two UI prefabs with uGUI + TextMeshPro. Look: aged paper, ink, leather and muted red
    // (cream, dark brown, black, gold accents), laid out for 1920x1080 and scaled with the screen.
    internal static class UiFactory
    {
        private static readonly Color Cream = new Color32(232, 220, 192, 255);
        private static readonly Color Brown = new Color32(59, 42, 30, 255);
        private static readonly Color Ink = new Color32(26, 20, 16, 255);
        private static readonly Color Red = new Color32(142, 59, 50, 255);
        private static readonly Color Gold = new Color32(201, 164, 92, 255);
        private static readonly Color Dim = new Color(0.05f, 0.04f, 0.03f, 0.8f);

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        private static readonly Vector2 TopRight = new Vector2(1f, 1f);
        private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);

        private static Sprite Box => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        private static Sprite Knob => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        private static Sprite Frame => Kit.LoadSprite("UI/HUD/T_PanelFrame");
        private static Sprite Parchment => Kit.LoadSprite("UI/HUD/T_Parchment");
        private static Sprite KeyCap => Kit.LoadSprite("UI/Prompts/T_KeyCap");

        public static void BuildGameplayUi()
        {
            InputReader input = AssetFactory.LoadInput();
            GameObject canvas = Canvas("UI_Gameplay");
            Hud(canvas.transform);
            Prompt(canvas.transform);
            Dialogue(canvas.transform);
            Document(canvas.transform, input);
            Map(canvas.transform, input);
            Pause(canvas.transform, input);
            End(canvas.transform, input);
            Kit.SavePrefab(canvas, "UI/UI_Gameplay");
        }

        public static void BuildMainMenuUi()
        {
            InputReader input = AssetFactory.LoadInput();
            GameObject canvas = Canvas("UI_MainMenu");
            Image(Stretch("Backdrop", canvas.transform), null, new Color(0.05f, 0.04f, 0.03f, 0.55f));
            RectTransform page = Stretch("MainPage", canvas.transform);
            Text("Title", page, TopCenter, TopCenter, new Vector2(0f, -150f), new Vector2(1500f, 150f), 120f, Cream, TextAlignmentOptions.Center,
                new LocalizedText("OUR LIBERTY", "OUR LIBERTY")).characterSpacing = 12f;
            Text("Subtitle", page, TopCenter, TopCenter, new Vector2(0f, -310f), new Vector2(1500f, 60f), 34f, Gold, TextAlignmentOptions.Center,
                new LocalizedText("The Escape · playable demo", "La fuga · demo jugable"));
            Button play = Button("PlayButton", page, new Vector2(0f, -40f), new Vector2(440f, 66f), new LocalizedText("New game", "Nueva partida"));
            Button options = Button("OptionsButton", page, new Vector2(0f, -122f), new Vector2(440f, 66f), new LocalizedText("Options", "Opciones"));
            Button quit = Button("QuitButton", page, new Vector2(0f, -204f), new Vector2(440f, 66f), new LocalizedText("Quit", "Salir"));
            Text("Credits", page, BottomCenter, BottomCenter, new Vector2(0f, 32f), new Vector2(1500f, 40f), 20f, new Color(0.91f, 0.86f, 0.75f, 0.6f),
                TextAlignmentOptions.Center, new LocalizedText("TFM · Byron Freire, Carlos Llatas, Johnson Olaya", "TFM · Byron Freire, Carlos Llatas, Johnson Olaya"));
            OptionsMenu optionsMenu = Options(canvas.transform, input);
            Kit.Wire(canvas.AddComponent<MainMenu>(), ("input", input), ("mainPage", page.gameObject), ("options", optionsMenu),
                ("playButton", play), ("optionsButton", options), ("quitButton", quit));
            Kit.SavePrefab(canvas, "UI/UI_MainMenu");
        }

        // One per scene. Saved with no actions on purpose: the module then takes the Input System's stock UI
        // actions (pointer, arrows, Enter) when it is enabled at runtime.
        public static void CreateEventSystem()
        {
            new GameObject("EventSystem", typeof(EventSystem)).AddComponent<InputSystemUIInputModule>().UnassignActions();
        }

        private static void Hud(Transform canvas)
        {
            RectTransform hud = Stretch("HUD", canvas);
            CanvasGroup root = Group(hud);

            RectTransform vignetteRect = Stretch("DamageVignette", hud);
            CanvasGroup vignette = Group(vignetteRect);
            Image(vignetteRect, Kit.LoadSprite("UI/HUD/T_Vignette"), new Color(0.75f, 0.06f, 0.04f));

            Text("Name", hud, TopLeft, TopLeft, new Vector2(42f, -14f), new Vector2(300f, 28f), 20f, Cream, TextAlignmentOptions.MidlineLeft,
                new LocalizedText("Sombra", "Sombra"));
            RectTransform healthFrame = Rect("Health", hud, TopLeft, TopLeft, new Vector2(40f, -44f), new Vector2(340f, 28f));
            Image(healthFrame, Box, new Color(0.1f, 0.08f, 0.06f, 0.88f), true);
            Image trail = Filled(Rect("Trail", healthFrame, Center, Center, Vector2.zero, new Vector2(332f, 20f)), Box, Gold);
            Image fill = Filled(Rect("Fill", healthFrame, Center, Center, Vector2.zero, new Vector2(332f, 20f)), Box, Red);
            TextMeshProUGUI healthLabel = Text("Value", healthFrame, Center, Center, Vector2.zero, new Vector2(332f, 28f), 17f, Cream, TextAlignmentOptions.Center);
            healthLabel.fontStyle = FontStyles.Bold;

            // Quick bar: slot 1 is the bandage, the only consumable of the demo.
            RectTransform slot = Rect("QuickSlot", hud, TopLeft, TopLeft, new Vector2(40f, -82f), new Vector2(150f, 40f));
            Image(slot, KeyCap, new Color(1f, 1f, 1f, 0.92f), true);
            Text("Key", slot, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(70f, 36f), 19f, Brown,
                TextAlignmentOptions.MidlineLeft, new LocalizedText("<b>[R]</b>", "<b>[R]</b>"));
            Image(Rect("Icon", slot, new Vector2(0f, 0.5f), Center, new Vector2(72f, 0f), new Vector2(22f, 22f)), Box, new Color(0.93f, 0.9f, 0.84f), true);
            TextMeshProUGUI bandages = Text("Count", slot, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(60f, 36f), 22f, Ink,
                TextAlignmentOptions.MidlineRight);
            bandages.fontStyle = FontStyles.Bold;

            RectTransform sweep = Rect("Sweep", hud, TopLeft, TopLeft, new Vector2(202f, -78f), new Vector2(48f, 48f));
            CanvasGroup sweepGroup = Group(sweep);
            Image(Rect("Back", sweep, Center, Center, Vector2.zero, new Vector2(48f, 48f)), Knob, new Color(0.1f, 0.08f, 0.06f, 0.88f));
            Image sweepFill = Filled(Rect("Fill", sweep, Center, Center, Vector2.zero, new Vector2(40f, 40f)), Knob, Gold);
            sweepFill.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360;
            Text("Key", sweep, Center, Center, Vector2.zero, new Vector2(48f, 48f), 22f, Ink, TextAlignmentOptions.Center, new LocalizedText("<b>Q</b>", "<b>Q</b>"));

            // Persistent objective, top right.
            RectTransform objective = Rect("CurrentObjective", hud, TopRight, TopRight, new Vector2(-36f, -32f), new Vector2(470f, 112f));
            CanvasGroup objectiveGroup = Group(objective);
            Image(objective, Frame, new Color(1f, 1f, 1f, 0.95f), true);
            TextMeshProUGUI header = Text("Header", objective, TopLeft, TopLeft, new Vector2(24f, -14f), new Vector2(420f, 26f), 17f, Red,
                TextAlignmentOptions.MidlineLeft, new LocalizedText("CURRENT OBJECTIVE", "OBJETIVO ACTUAL"));
            header.fontStyle = FontStyles.Bold;
            header.characterSpacing = 6f;
            TextMeshProUGUI objectiveLabel = Text("Label", objective, TopLeft, TopLeft, new Vector2(24f, -42f), new Vector2(424f, 58f), 21f, Ink,
                TextAlignmentOptions.TopLeft);

            RectTransform notification = Rect("Notification", hud, BottomCenter, BottomCenter, new Vector2(0f, 190f), new Vector2(1040f, 88f));
            CanvasGroup notificationGroup = Group(notification);
            Image(notification, Box, Dim, true);
            TextMeshProUGUI notificationLabel = Text("Label", notification, Center, Center, Vector2.zero, new Vector2(1000f, 80f), 23f, Cream, TextAlignmentOptions.Center);

            RectTransform zone = Rect("ZoneName", hud, TopCenter, TopCenter, new Vector2(0f, -150f), new Vector2(1200f, 80f));
            CanvasGroup zoneGroup = Group(zone);
            TextMeshProUGUI zoneLabel = Text("Label", zone, Center, Center, Vector2.zero, new Vector2(1200f, 80f), 46f, Cream, TextAlignmentOptions.Center);
            zoneLabel.fontStyle = FontStyles.SmallCaps;
            zoneLabel.characterSpacing = 8f;

            RectTransform distance = Rect("ObjectiveDistance", hud, Vector2.zero, Center, Vector2.zero, new Vector2(140f, 72f));
            Image(Rect("Star", distance, TopCenter, TopCenter, Vector2.zero, new Vector2(36f, 36f)), Kit.LoadSprite("UI/Map/T_MarkerObjective"), Color.white);
            TextMeshProUGUI distanceLabel = Text("Meters", distance, BottomCenter, BottomCenter, Vector2.zero, new Vector2(140f, 32f), 22f, Gold, TextAlignmentOptions.Center);
            distanceLabel.fontStyle = FontStyles.Bold;

            Kit.Wire(hud.gameObject.AddComponent<Hud>(), ("root", root), ("healthFill", fill), ("healthTrail", trail), ("healthLabel", healthLabel),
                ("bandageLabel", bandages), ("objectiveGroup", objectiveGroup), ("objectiveLabel", objectiveLabel),
                ("sweepGroup", sweepGroup), ("sweepFill", sweepFill), ("damageVignette", vignette),
                ("notificationGroup", notificationGroup), ("notificationLabel", notificationLabel),
                ("zoneGroup", zoneGroup), ("zoneLabel", zoneLabel), ("distanceMarker", distance), ("distanceLabel", distanceLabel));
        }

        private static void Prompt(Transform canvas)
        {
            RectTransform host = Stretch("InteractionPrompt", canvas);
            RectTransform root = Stretch("Root", host);
            RectTransform line = Rect("Line", root, Vector2.zero, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(100f, 2f));
            Image(line, Box, Cream);
            RectTransform tag = Rect("Tag", root, Vector2.zero, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(260f, 46f));
            Image(tag, KeyCap, Color.white, true);
            TextMeshProUGUI label = Text("Label", tag, Center, Center, Vector2.zero, new Vector2(240f, 40f), 22f, Ink, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.sizeDelta = Vector2.zero;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            RectTransform dot = Rect("Dot", root, Vector2.zero, Center, Vector2.zero, new Vector2(14f, 14f));
            Image(dot, Kit.LoadSprite("UI/Prompts/T_PromptDot"), Gold);
            Kit.Wire(host.gameObject.AddComponent<InteractionPrompt>(), ("root", root), ("dot", dot), ("line", line), ("tagPanel", tag), ("tagLabel", label));
        }

        private static void Dialogue(Transform canvas)
        {
            RectTransform panel = Rect("Dialogue", canvas, BottomCenter, BottomCenter, new Vector2(0f, 30f), new Vector2(1520f, 310f));
            CanvasGroup group = Group(panel);
            Image background = Image(panel, Parchment, Color.white);
            TextMeshProUGUI speaker = Text("Speaker", panel, TopLeft, TopLeft, new Vector2(44f, -24f), new Vector2(760f, 44f), 30f, Red, TextAlignmentOptions.MidlineLeft);
            speaker.fontStyle = FontStyles.Bold;
            TextMeshProUGUI body = Text("Body", panel, TopLeft, TopLeft, new Vector2(44f, -78f), new Vector2(860f, 200f), 27f, Ink, TextAlignmentOptions.TopLeft);
            GameObject hint = Text("ContinueHint", panel, Vector2.zero, Vector2.zero, new Vector2(700f, 18f), new Vector2(210f, 32f), 20f, Brown,
                TextAlignmentOptions.MidlineRight, new LocalizedText("<b>[Space]</b> continue", "<b>[Espacio]</b> continuar")).gameObject;

            // Options on a cross that mirrors the keys. Slot order follows DialogueDirection: Up, Down, Left, Right.
            RectTransform cross = Rect("Options", panel, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(560f, 290f));
            string[] keys = { "W", "S", "A", "D" };
            Vector2[] offsets = { new Vector2(0f, 98f), new Vector2(0f, -98f), new Vector2(-148f, 0f), new Vector2(148f, 0f) };
            var slots = new GameObject[4];
            var labels = new TextMeshProUGUI[4];
            for (int i = 0; i < 4; i++)
            {
                RectTransform slot = Rect("Option_" + keys[i], cross, Center, Center, offsets[i], new Vector2(264f, 84f));
                Image(slot, Box, new Color(0.23f, 0.16f, 0.12f, 0.92f), true);
                RectTransform cap = Rect("Key", slot, TopCenter, Center, Vector2.zero, new Vector2(38f, 38f));
                Image(cap, KeyCap, Color.white, true);
                Text("Letter", cap, Center, Center, Vector2.zero, new Vector2(38f, 38f), 22f, Ink, TextAlignmentOptions.Center,
                    new LocalizedText($"<b>{keys[i]}</b>", $"<b>{keys[i]}</b>"));
                labels[i] = Text("Label", slot, Center, Center, new Vector2(0f, -8f), new Vector2(246f, 60f), 20f, Cream, TextAlignmentOptions.Center);
                slots[i] = slot.gameObject;
            }
            Kit.Wire(panel.gameObject.AddComponent<DialogueView>(), ("panel", group), ("background", background), ("speakerLabel", speaker),
                ("bodyLabel", body), ("continueHint", hint), ("optionSlots", slots), ("optionLabels", labels));
        }

        private static void Document(Transform canvas, InputReader input)
        {
            RectTransform host = Stretch("Document", canvas);
            CanvasGroup group = Group(host);
            Image(host, null, Dim);
            RectTransform paper = Rect("Paper", host, Center, Center, Vector2.zero, new Vector2(900f, 720f));
            Image(paper, Parchment, Color.white);
            TextMeshProUGUI title = Text("Title", paper, TopCenter, TopCenter, new Vector2(0f, -56f), new Vector2(780f, 60f), 38f, Red, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.Bold;
            TextMeshProUGUI body = Text("Body", paper, TopCenter, TopCenter, new Vector2(0f, -140f), new Vector2(740f, 480f), 27f, Ink, TextAlignmentOptions.TopLeft);
            body.fontStyle = FontStyles.Italic;
            Text("Hint", paper, BottomCenter, BottomCenter, new Vector2(0f, 34f), new Vector2(760f, 36f), 20f, Brown, TextAlignmentOptions.Center,
                new LocalizedText("<b>[E]</b> / <b>[Esc]</b> close", "<b>[E]</b> / <b>[Esc]</b> cerrar"));
            Kit.Wire(host.gameObject.AddComponent<DocumentView>(), ("input", input), ("panel", group), ("titleLabel", title), ("bodyLabel", body));
        }

        private static void Map(Transform canvas, InputReader input)
        {
            RectTransform host = Stretch("ActiveMap", canvas);
            CanvasGroup group = Group(host);
            Image(host, null, Dim);
            RectTransform paper = Rect("Parchment", host, Center, Center, Vector2.zero, new Vector2(1520f, 980f));
            Image(paper, Kit.LoadSprite("UI/Map/T_MapParchment"), Color.white);
            TextMeshProUGUI title = Text("Title", paper, TopCenter, TopCenter, new Vector2(0f, -38f), new Vector2(1200f, 60f), 42f, Ink, TextAlignmentOptions.Center);
            title.fontStyle = FontStyles.SmallCaps | FontStyles.Bold;
            RectTransform area = Rect("DrawingArea", paper, Center, Center, new Vector2(0f, -6f), new Vector2(1340f, 740f));
            TextMeshProUGUI objective = Text("Objective", paper, BottomCenter, BottomCenter, new Vector2(0f, 62f), new Vector2(1200f, 40f), 25f, Red, TextAlignmentOptions.Center);
            objective.fontStyle = FontStyles.Bold;
            Text("Legend", paper, BottomCenter, BottomCenter, new Vector2(0f, 28f), new Vector2(1200f, 32f), 19f, Brown, TextAlignmentOptions.Center,
                new LocalizedText(
                    "Doors:  <color=#54804D>open</color>  ·  <color=#8E3B32>locked</color>  ·  <color=#B08A3C>mechanism</color>      <b>[M]</b> close",
                    "Puertas:  <color=#54804D>abierta</color>  ·  <color=#8E3B32>cerrada</color>  ·  <color=#B08A3C>mecanismo</color>      <b>[M]</b> cerrar"));
            RectTransform objectiveMarker = Rect("ObjectiveMarker", area, Center, Center, Vector2.zero, new Vector2(34f, 34f));
            Image(objectiveMarker, Kit.LoadSprite("UI/Map/T_MarkerObjective"), Color.white);
            RectTransform playerMarker = Rect("PlayerMarker", area, Center, Center, Vector2.zero, new Vector2(30f, 30f));
            Image(playerMarker, Kit.LoadSprite("UI/Map/T_MarkerPlayer"), Color.white);
            Kit.Wire(host.gameObject.AddComponent<ActiveMapController>(), ("input", input), ("panel", group), ("drawingArea", area),
                ("titleLabel", title), ("objectiveLabel", objective), ("playerMarker", playerMarker), ("objectiveMarker", objectiveMarker),
                ("doorSprite", Kit.LoadSprite("UI/Map/T_MarkerDoor")));
        }

        private static void Pause(Transform canvas, InputReader input)
        {
            RectTransform host = Stretch("PauseMenu", canvas);
            RectTransform root = Stretch("Root", host);
            Image(root, null, Dim).raycastTarget = true;
            RectTransform page = Stretch("MainPage", root);
            Text("Title", page, Center, Center, new Vector2(0f, 230f), new Vector2(800f, 90f), 66f, Cream, TextAlignmentOptions.Center, new LocalizedText("Paused", "Pausa"));
            Button resume = Button("ContinueButton", page, new Vector2(0f, 90f), new Vector2(480f, 64f), new LocalizedText("Continue", "Continuar"));
            Button options = Button("OptionsButton", page, new Vector2(0f, 8f), new Vector2(480f, 64f), new LocalizedText("Options", "Opciones"));
            Button restart = Button("RestartButton", page, new Vector2(0f, -74f), new Vector2(480f, 64f),
                new LocalizedText("Restart from checkpoint", "Reiniciar desde el punto de control"));
            Button menu = Button("MainMenuButton", page, new Vector2(0f, -156f), new Vector2(480f, 64f),
                new LocalizedText("Back to main menu", "Volver al menú principal"));
            OptionsMenu optionsMenu = Options(root, input);
            Kit.Wire(host.gameObject.AddComponent<PauseMenu>(), ("input", input), ("root", root.gameObject), ("mainPage", page.gameObject),
                ("options", optionsMenu), ("continueButton", resume), ("optionsButton", options), ("restartButton", restart), ("mainMenuButton", menu));
        }

        private static void End(Transform canvas, InputReader input)
        {
            RectTransform host = Stretch("EndScreen", canvas);
            RectTransform root = Stretch("Root", host);
            Image(root, null, new Color(0.05f, 0.04f, 0.03f, 0.93f)).raycastTarget = true;
            Text("Title", root, Center, Center, new Vector2(0f, 170f), new Vector2(1300f, 100f), 72f, Gold, TextAlignmentOptions.Center,
                new LocalizedText("End of the demo", "Fin de la demo"));
            TextMeshProUGUI summary = Text("Summary", root, Center, Center, new Vector2(0f, 20f), new Vector2(1100f, 170f), 31f, Cream, TextAlignmentOptions.Center);
            Button menu = Button("MainMenuButton", root, new Vector2(0f, -160f), new Vector2(480f, 64f), new LocalizedText("Back to main menu", "Volver al menú principal"));
            Kit.Wire(host.gameObject.AddComponent<EndScreen>(), ("input", input), ("root", root.gameObject), ("summaryLabel", summary), ("mainMenuButton", menu),
                ("freedSummary", new LocalizedText(
                    "You opened every cell. Quito will remember the night the prison emptied.",
                    "Abriste todas las celdas. Quito recordará la noche en que se vació el penal.")),
                ("abandonedSummary", new LocalizedText(
                    "You escaped alone. Behind you, the cells are still locked.",
                    "Escapaste solo. A tus espaldas, las celdas siguen cerradas.")));
        }

        // Shared by the main menu and the pause menu: settings page plus the read-only controls page.
        private static OptionsMenu Options(Transform parent, InputReader input)
        {
            RectTransform panel = Rect("OptionsPage", parent, Center, Center, Vector2.zero, new Vector2(920f, 880f));
            Image(panel, Box, new Color(0.1f, 0.08f, 0.06f, 0.96f), true).raycastTarget = true;

            RectTransform settings = Stretch("Settings", panel);
            Text("Title", settings, TopCenter, TopCenter, new Vector2(0f, -30f), new Vector2(800f, 70f), 48f, Cream, TextAlignmentOptions.Center, new LocalizedText("Options", "Opciones"));
            var sliders = new[]
            {
                Slider("MasterVolume", settings, 290f, new LocalizedText("Master volume", "Volumen general")),
                Slider("MusicVolume", settings, 232f, new LocalizedText("Music and ambience", "Música y ambiente")),
                Slider("SfxVolume", settings, 174f, new LocalizedText("Effects", "Efectos")),
                Slider("DialogueVolume", settings, 116f, new LocalizedText("Dialogue", "Diálogos")),
                Slider("CameraShake", settings, 58f, new LocalizedText("Camera shake", "Vibración de cámara")),
                Slider("SubtitleOpacity", settings, 0f, new LocalizedText("Subtitle box opacity", "Opacidad de la caja de subtítulos"))
            };
            Text("LanguageLabel", settings, Center, Center, new Vector2(-190f, -76f), new Vector2(380f, 44f), 24f, Cream, TextAlignmentOptions.MidlineLeft,
                new LocalizedText("Language", "Idioma"));
            Button english = Button("EnglishButton", settings, new Vector2(95f, -76f), new Vector2(175f, 50f), new LocalizedText("English", "English"));
            Button spanish = Button("SpanishButton", settings, new Vector2(285f, -76f), new Vector2(175f, 50f), new LocalizedText("Español", "Español"));
            Text("QualityLabel", settings, Center, Center, new Vector2(-190f, -142f), new Vector2(380f, 44f), 24f, Cream, TextAlignmentOptions.MidlineLeft,
                new LocalizedText("Graphics", "Gráficos"));
            Button low = Button("LowQualityButton", settings, new Vector2(95f, -142f), new Vector2(175f, 50f), new LocalizedText("Low", "Bajo"));
            Button high = Button("HighQualityButton", settings, new Vector2(285f, -142f), new Vector2(175f, 50f), new LocalizedText("High", "Alto"));
            Button controls = Button("ControlsButton", settings, new Vector2(0f, -240f), new Vector2(380f, 58f), new LocalizedText("View controls", "Ver controles"));
            Button back = Button("BackButton", settings, new Vector2(0f, -340f), new Vector2(380f, 60f), new LocalizedText("Back", "Volver"));

            RectTransform controlsPage = Stretch("Controls", panel);
            Text("Title", controlsPage, TopCenter, TopCenter, new Vector2(0f, -30f), new Vector2(800f, 70f), 48f, Cream, TextAlignmentOptions.Center,
                new LocalizedText("Controls", "Controles"));
            TextMeshProUGUI actions = Text("Actions", controlsPage, TopCenter, TopRight, new Vector2(-24f, -124f), new Vector2(410f, 610f), 23f, Cream, TextAlignmentOptions.TopRight);
            TextMeshProUGUI keys = Text("Keys", controlsPage, TopCenter, TopLeft, new Vector2(24f, -124f), new Vector2(410f, 610f), 23f, Gold, TextAlignmentOptions.TopLeft);
            actions.lineSpacing = 14f;
            keys.lineSpacing = 14f;
            keys.fontStyle = FontStyles.Bold;
            Button controlsBack = Button("BackButton", controlsPage, new Vector2(0f, -340f), new Vector2(380f, 60f), new LocalizedText("Back", "Volver"));
            controlsPage.gameObject.SetActive(false);

            var rows = new List<ControlRow>
            {
                Row("Gameplay/Move", "Move (sideways / depth)", "Moverse (lateral / profundidad)", "A D  /  W S"),
                Row("Gameplay/Sprint", "Run", "Correr"),
                Row("Gameplay/Interact", "Interact", "Interactuar"),
                Row("Gameplay/Scan", "Sombra's instinct (observe)", "Instinto de Sombra (observar)"),
                Row("Gameplay/Attack", "Attack", "Atacar"),
                Row("Gameplay/Block", "Block", "Defender"),
                Row("Gameplay/Sweep", "Sweep", "Barrido"),
                Row("Gameplay/Dodge", "Dodge", "Esquivar"),
                Row("Gameplay/UseBandage", "Use bandage", "Usar vendaje"),
                Row("Gameplay/QuickSlot", "Quick items", "Objetos rápidos", "1 - 9"),
                Row("Gameplay/ToggleMap", "Map", "Mapa"),
                Row("Dialogue/OptionUp", "Dialogue options", "Opciones de diálogo", "W A S D"),
                Row("Dialogue/Advance", "Advance dialogue", "Avanzar diálogo"),
                Row("Gameplay/Pause", "Pause", "Pausa")
            };
            OptionsMenu menu = Kit.Wire(panel.gameObject.AddComponent<OptionsMenu>(), ("sliders", sliders), ("englishButton", english),
                ("spanishButton", spanish), ("lowQualityButton", low), ("highQualityButton", high), ("controlsButton", controls), ("backButton", back),
                ("input", input), ("settingsPage", settings.gameObject), ("controlsPage", controlsPage.gameObject),
                ("controlsBackButton", controlsBack), ("actionsColumn", actions), ("keysColumn", keys), ("controls", rows));
            panel.gameObject.SetActive(false);
            return menu;
        }

        private static ControlRow Row(string actionPath, string en, string es, string keysOverride = "") => new ControlRow
        {
            actionPath = actionPath,
            label = new LocalizedText(en, es),
            keysOverride = keysOverride
        };

        private static GameObject Canvas(string name)
        {
            var canvasObject = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)) { layer = 5 };
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvasObject;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)) { layer = 5 }.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static RectTransform Stretch(string name, Transform parent)
        {
            RectTransform rect = Rect(name, parent, Vector2.zero, Center, Vector2.zero, Vector2.zero);
            rect.anchorMax = Vector2.one;
            return rect;
        }

        private static Image Image(RectTransform rect, Sprite sprite, Color color, bool isSliced = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.type = isSliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            image.raycastTarget = false;
            return image;
        }

        private static Image Filled(RectTransform rect, Sprite sprite, Color color)
        {
            Image image = Image(rect, sprite, color);
            image.type = UnityEngine.UI.Image.Type.Filled;
            image.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            return image;
        }

        private static CanvasGroup Group(RectTransform rect)
        {
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            return group;
        }

        // Pass fixedText for labels that never change at runtime: they get a LocalizedLabel.
        private static TextMeshProUGUI Text(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size,
            float fontSize, Color color, TextAlignmentOptions alignment, LocalizedText? fixedText = null)
        {
            var label = Rect(name, parent, anchor, pivot, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            label.fontSize = fontSize;
            label.color = color;
            label.alignment = alignment;
            label.raycastTarget = false;
            if (fixedText.HasValue)
            {
                label.text = fixedText.Value.en;
                Kit.Wire(label.gameObject.AddComponent<LocalizedLabel>(), ("text", fixedText.Value));
            }
            return label;
        }

        private static Button Button(string name, Transform parent, Vector2 position, Vector2 size, LocalizedText label)
        {
            GameObject buttonObject = TMP_DefaultControls.CreateButton(new TMP_DefaultControls.Resources { standard = Box });
            buttonObject.name = name;
            var rect = buttonObject.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            buttonObject.GetComponent<Image>().color = Brown;
            var button = buttonObject.GetComponent<Button>();
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.3f, 1.2f, 1f);
            colors.selectedColor = new Color(1.45f, 1.3f, 1f);
            colors.pressedColor = new Color(0.8f, 0.75f, 0.7f);
            colors.disabledColor = new Color(1.6f, 1.3f, 0.75f, 1f);
            button.colors = colors;
            var text = buttonObject.GetComponentInChildren<TextMeshProUGUI>();
            text.fontSize = 26f;
            text.color = Cream;
            text.text = label.en;
            Kit.Wire(text.gameObject.AddComponent<LocalizedLabel>(), ("text", label));
            return button;
        }

        private static Slider Slider(string name, Transform parent, float y, LocalizedText label)
        {
            RectTransform row = Rect(name, parent, Center, Center, new Vector2(0f, y), new Vector2(780f, 46f));
            Text("Label", row, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(420f, 46f), 24f, Cream, TextAlignmentOptions.MidlineLeft, label);
            GameObject sliderObject = DefaultControls.CreateSlider(new DefaultControls.Resources
            {
                standard = Box,
                background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
                knob = Knob
            });
            sliderObject.name = "Slider";
            var rect = sliderObject.GetComponent<RectTransform>();
            rect.SetParent(row, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(340f, 22f);
            sliderObject.transform.Find("Fill Area/Fill").GetComponent<Image>().color = Gold;
            return sliderObject.GetComponent<Slider>();
        }
    }
}
