using OurLiberty.Core;
using OurLiberty.Dialogue;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace OurLiberty.Editor
{
    // The bounded piece of colonial Quito reached through the outer gate: one street running east, a plaza with
    // its church, townsfolk and royalist rounds to overhear, and the patriot safe house that closes the demo.
    // The tension drops here: warm dawn light, no enemies, city ambience.
    internal static class QuitoSceneBuilder
    {
        private static readonly Color Lantern = new Color(1f, 0.72f, 0.42f);

        public static string Build()
        {
            var level = new LevelBuilder(GameSession.QuitoScene, new LocalizedText("Quito · Santo Domingo quarter", "Quito · Barrio de Santo Domingo"),
                new Vector3(1f, 0.1f, 0.5f), "amb_quito_loop");
            level.Lighting(new Color(1f, 0.82f, 0.6f), 1.25f, new Vector3(24f, -40f, 0f), new Color(0.56f, 0.5f, 0.45f), new Color(0.43f, 0.35f, 0.28f),
                new Color(0.2f, 0.16f, 0.12f), new Color(0.78f, 0.65f, 0.52f), 0.006f, AssetFactory.Profile("Quito", profile =>
                {
                    profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
                    profile.Add<Bloom>(true).intensity.Override(0.5f);
                    profile.Add<ColorAdjustments>(true).colorFilter.Override(new Color(1f, 0.96f, 0.9f));
                    profile.Add<Vignette>(true).intensity.Override(0.2f);
                }));

            Street(level);
            Plaza(level);
            Transform contact = People(level);

            level.MapZone("town", 33f, 13f, 84f, 44f, isBackdrop: true);
            level.MapZone("church", 36f, 30f, 16f, 12f, isBackdrop: true);
            level.MapZone("street", 33f, 1f, 74f, 8f, "Calle de la Ronda", "Calle de la Ronda");
            level.MapZone("plaza", 36f, 14f, 24f, 18f, "Plaza de Santo Domingo", "Plaza de Santo Domingo");
            level.Objective(Flags.ContactReached, "Find Doña Inés, the patriot contact, past the plaza.",
                "Encuentra a doña Inés, el contacto patriota, pasando la plaza.", contact,
                "M opens the map · E listens to the townsfolk", "M abre el mapa · E escucha a los vecinos");

            // Arriving in the city: the game is saved and the camera pulls back over the quarter.
            level.Checkpoint("quito_arrival", new Vector3(1f, 0f, 0.5f), new Vector3(4f, 2.5f, 6f));
            level.Reveal("quito_arrival", new Vector3(1f, 0f, 0.5f), new Vector3(4f, 3f, 6f), new Vector3(30f, 15f, -20f), new Vector3(24f, 0f, 0f), 55f, 3.5f);
            level.CameraZone("Plaza", 24f, 48f, 5f, 23f, 26f, 17f, 45f);
            return level.Finish();
        }

        private static void Street(LevelBuilder level)
        {
            Transform g = level.Geometry;
            Material plaster = Kit.Mat("Plaster");
            Kit.Floor("Floor_Street", g, -4f, 70f, -3f, 5f, Kit.Mat("Cobble"));
            Kit.Barrier(g, -4f, -3f, 70f, -3f);
            Kit.Barrier(g, 70f, -3f, 70f, 5f);
            // Behind Sombra: the prison wall he just left, with the outer gate shut again.
            Kit.Block("PrisonWall", g, new Vector3(-7f, 3.5f, 1f), new Vector3(6f, 7f, 14f), Kit.Mat("StoneDark"));
            Kit.Block("PrisonGate", g, new Vector3(-3.95f, 2.5f, 0.5f), new Vector3(0.2f, 5f, 6f), Kit.Mat("Wood"), 0f, false);

            foreach (float x in new[] { -4f, 4f, 12f, 48f, 56f })
            {
                House(g, x, 8f, plaster);
            }
            Kit.Block("SafeHouse", g, new Vector3(67f, 3.5f, 8f), new Vector3(6f, 7f, 6f), plaster);
            Kit.Block("SafeHouseRoof", g, new Vector3(67f, 7.25f, 7.8f), new Vector3(6.6f, 0.5f, 6.8f), Kit.Mat("Terracotta"), 0f, false);
            Kit.Block("SafeHouseDoor", g, new Vector3(66f, 1.2f, 4.95f), new Vector3(1.4f, 2.4f, 0.1f), Kit.Mat("Interactable"), 0f, false);
            Kit.Block("StreetEnd", g, new Vector3(73f, 3.5f, 1f), new Vector3(6f, 7f, 14f), plaster);

            foreach (float x in new[] { 6f, 20f, 34f, 48f, 62f })
            {
                Kit.Block("LampPost", g, new Vector3(x, 1.6f, -2.6f), new Vector3(0.14f, 3.2f, 0.14f), Kit.Mat("Iron"), 0f, false);
                Kit.PointLight("Lantern", g, new Vector3(x, 3.2f, -2.4f), Lantern, 2f, 8f);
            }
            level.ForegroundColumns(-6.4f, 14f, 42f);
            Kit.Block("Foreground_Cart", g, new Vector3(27f, 0.8f, -6f), new Vector3(3.2f, 1.6f, 1.5f), Kit.Mat("Foreground"), 0f, false);
            level.FloorArrow(36f, 4.4f);
        }

        // Two-storey colonial house: plaster block, tile roof, wooden balcony and door on the street side.
        private static void House(Transform parent, float x, float width, Material plaster)
        {
            Material wood = Kit.Mat("Wood");
            float centre = x + width * 0.5f;
            Kit.Block("House", parent, new Vector3(centre, 3.5f, 8f), new Vector3(width - 0.2f, 7f, 6f), plaster);
            Kit.Block("Roof", parent, new Vector3(centre, 7.25f, 7.8f), new Vector3(width + 0.4f, 0.5f, 6.8f), Kit.Mat("Terracotta"), 0f, false);
            Kit.Block("Balcony", parent, new Vector3(centre, 3.6f, 4.6f), new Vector3(width * 0.55f, 0.15f, 0.8f), wood, 0f, false);
            Kit.Block("BalconyRail", parent, new Vector3(centre, 4.1f, 4.22f), new Vector3(width * 0.55f, 0.9f, 0.06f), wood, 0f, false);
            Kit.Block("Door", parent, new Vector3(x + 1.8f, 1.2f, 4.95f), new Vector3(1.3f, 2.4f, 0.1f), wood, 0f, false);
        }

        private static void Plaza(LevelBuilder level)
        {
            Transform g = level.Geometry;
            Material plaster = Kit.Mat("Plaster");
            Kit.Floor("Floor_Plaza", g, 24f, 48f, 5f, 23f, Kit.Mat("Cobble"));
            Kit.Barrier(g, 24f, 23f, 48f, 23f);
            Kit.Block("PlazaWest", g, new Vector3(22f, 3.5f, 14f), new Vector3(4f, 7f, 18f), plaster);
            Kit.Block("PlazaEast", g, new Vector3(50f, 3.5f, 17f), new Vector3(4f, 7f, 12f), plaster);
            // Arcade (soportales) along the west side.
            for (float z = 7f; z <= 22f; z += 3f)
            {
                Kit.Block("ArcadeColumn", g, new Vector3(25.4f, 1.8f, z), new Vector3(0.5f, 3.6f, 0.5f), plaster);
            }
            Kit.Block("ArcadeRoof", g, new Vector3(25f, 3.8f, 14.5f), new Vector3(2.4f, 0.3f, 17f), Kit.Mat("Terracotta"), 0f, false);

            Kit.Block("Church", g, new Vector3(36f, 7f, 30f), new Vector3(14f, 14f, 14f), plaster);
            Kit.Block("ChurchTowerWest", g, new Vector3(29.5f, 11f, 24.5f), new Vector3(3.5f, 22f, 3.5f), plaster);
            Kit.Block("ChurchTowerEast", g, new Vector3(42.5f, 11f, 24.5f), new Vector3(3.5f, 22f, 3.5f), plaster);
            Kit.Primitive(PrimitiveType.Sphere, "ChurchDome", g, new Vector3(36f, 15f, 32f), new Vector3(8f, 6f, 8f), Kit.Mat("Terracotta"), false);
            Kit.Block("ChurchDoor", g, new Vector3(36f, 2f, 22.95f), new Vector3(3f, 4f, 0.1f), Kit.Mat("Wood"), 0f, false);
            Kit.Block("Fountain", g, new Vector3(36f, 0.4f, 13f), new Vector3(3f, 0.8f, 3f), Kit.Mat("Stone"));
            Kit.PointLight("ChurchLantern", g, new Vector3(36f, 4.5f, 22f), Lantern, 2.5f, 11f);
            Kit.Primitive(PrimitiveType.Sphere, "Pichincha", g, new Vector3(30f, -30f, 210f), new Vector3(320f, 160f, 60f), Kit.Mat("Silhouette"), false);
        }

        private static Transform People(LevelBuilder level)
        {
            level.Ambient("vendor", "CitizenA", new Vector3(28f, 0f, 9f), "Bread seller", "Panadera", null,
                new LocalizedText("Fresh bread, still warm!", "¡Pan fresco, todavía caliente!"),
                new LocalizedText("They say a prisoner got out of the panopticon last night...", "Dicen que anoche un preso salió del panóptico..."));
            AmbientNpc muleteer = level.Ambient("muleteer", "CitizenB", new Vector3(10f, 0f, 2f), "Muleteer", "Arriero", null,
                new LocalizedText("The rounds have doubled since the bells.", "Las rondas se duplicaron desde las campanas."),
                new LocalizedText("Keep your head down, friend. The walls have ears here.", "Agacha la cabeza, amigo. Aquí las paredes oyen."));
            level.Walk(muleteer, 1.1f, new Vector3(8f, 0f, 2f), new Vector3(20f, 0f, 2.6f));
            level.Ambient("sentry", "Soldier", new Vector3(52f, 0f, 3.6f), "Royalist soldier", "Soldado realista", null,
                new LocalizedText("Papers! ...Bah. Move along.", "¡Papeles! ...Bah. Circula."),
                new LocalizedText("Any trace of the fugitive goes straight to the barracks.", "Cualquier rastro del fugitivo, directo al cuartel."));
            AmbientNpc round = level.Ambient("round", "Soldier", new Vector3(30f, 0f, 20f), "Royalist round", "Ronda realista", null,
                new LocalizedText("Nothing in the plaza. Check the alleys.", "Nada en la plaza. Revisen los callejones."));
            level.Walk(round, 1.3f, new Vector3(28f, 0f, 20f), new Vector3(44f, 0f, 20f));

            Kit.PointLight("SafeHouseLamp", level.Geometry, new Vector3(66f, 2.6f, 4.2f), Lantern, 2.4f, 7f);
            return level.Talker("ines", "Ines", new Vector3(64.6f, 0f, 4f), "Doña Inés", "Doña Inés", "Dialogue_ContactAbandoned", null,
                (Flags.PrisonersFreed, "Dialogue_ContactFreed")).transform;
        }
    }
}
