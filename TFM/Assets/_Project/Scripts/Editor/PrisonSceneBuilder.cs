using OurLiberty.AI;
using OurLiberty.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace OurLiberty.Editor
{
    // Graybox of "La fuga" in the Quito panopticon (Penal García Moreno): a rotunda with radial wings.
    // The route crosses the building west to east and then heads north (into the screen):
    //   1 Sombra's cell and 2 first corridor (west wing)  >  3 guard post (the rotunda itself)  >
    //   4 prisoner block and 5 confiscated goods (east wing)  >  6 service corridor (depth)  >
    //   7 inner courtyard, with the central route and the east gallery  >  8 outer gate, and Quito beyond.
    // Units are metres, the rotunda centre is the origin, +X is east and +Z is north.
    internal static class PrisonSceneBuilder
    {
        private const float WallHeight = 3.6f;
        private const float BarsHeight = 2.8f;

        private static readonly Color Torch = new Color(1f, 0.58f, 0.28f);
        private static readonly Color Candle = new Color(1f, 0.74f, 0.45f);
        private static readonly Color Moon = new Color(0.55f, 0.66f, 0.95f);
        private static readonly Color Dawn = new Color(1f, 0.8f, 0.48f);

        public static string Build()
        {
            var level = new LevelBuilder(GameSession.PrisonScene, new LocalizedText("Penal García Moreno · Quito", "Penal García Moreno · Quito"),
                new Vector3(-42f, 0.1f, 4.2f), "amb_prison_loop");
            // Cold and dark overall; warm torches and lamps pull the eye to doors, objects and routes.
            level.Lighting(Moon, 0.6f, new Vector3(42f, -32f, 0f), new Color(0.24f, 0.28f, 0.4f), new Color(0.15f, 0.16f, 0.22f),
                new Color(0.07f, 0.07f, 0.08f), new Color(0.055f, 0.065f, 0.1f), 0.015f, AssetFactory.Profile("Prison", profile =>
                {
                    profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
                    profile.Add<Bloom>(true).intensity.Override(0.45f);
                    var grade = profile.Add<ColorAdjustments>(true);
                    grade.saturation.Override(-12f);
                    grade.colorFilter.Override(new Color(0.93f, 0.96f, 1f));
                    profile.Add<Vignette>(true).intensity.Override(0.32f);
                }));

            Backdrop(level);
            Transform cellDoor = WestWing(level);
            Transform keys = GuardPost(level);
            Transform tomas = PrisonerBlock(level, out GameObject prisonersInCells);
            Transform blade = ConfiscatedGoods(level);
            Transform courtyardLever = ServiceCorridor(level);
            Courtyard(level, prisonersInCells);
            OuterGate(level, out Transform warden, out Transform gateLever, out Transform exit);
            MapZones(level);

            level.Objective(Flags.CellEscaped, "Find a way to open your cell.", "Encuentra la forma de abrir tu celda.", cellDoor,
                "A / D move · W / S depth · E interact · Tab observe", "A / D moverse · W / S profundidad · E interactuar · Tab observar");
            level.Objective(Flags.KeysTaken, "Get the block keys from the guard post without being seen.",
                "Consigue las llaves del bloque en el puesto de guardia sin que te vean.", keys,
                "Guards see what is in front of them and hear you run (Shift). The open cells hide you.",
                "Los guardias ven lo que tienen delante y te oyen correr (Shift). Las celdas abiertas te ocultan.");
            level.Objective(Flags.DecisionMade, "Open the prisoner block and decide the prisoners' fate.",
                "Abre el bloque de prisioneros y decide la suerte de los presos.", tomas);
            level.Objective(Flags.WeaponRecovered, "Recover your blade among the confiscated goods.",
                "Recupera tu arma entre los objetos confiscados.", blade);
            level.Objective(Flags.CourtyardOpened, "Open the way to the courtyard from the service corridor.",
                "Abre el paso al patio desde el corredor de servicio.", courtyardLever);
            level.Objective(Flags.BossDefeated, "Cross the courtyard and defeat the warden of the gate.",
                "Cruza el patio y derrota al responsable de la salida.", warden);
            level.Objective(Flags.ExitOpened, "Work the gate mechanism.", "Acciona el mecanismo de la puerta.", gateLever);
            level.Objective(Flags.ReachedQuito, "Escape into Quito.", "Escapa hacia Quito.", exit);
            return level.Finish();
        }

        // Zones 1 and 2. A row of six cells behind bars; Sombra is alone in the isolation wing.
        // Two cells stand open (hiding places from the patrol) and the last one leads behind the guard post.
        private static Transform WestWing(LevelBuilder level)
        {
            Transform g = level.Geometry;
            Material dark = Kit.Mat("StoneDark");
            Kit.Floor("Floor_WestWing", g, -44f, -7.4f, -2f, 6.5f, Kit.Mat("FloorStone"));
            Kit.Wall(g, -44f, 6.5f, -8f, 6.5f, WallHeight, dark);
            Kit.Wall(g, -44f, -2f, -44f, 6.5f, WallHeight, dark);
            for (float x = -38f; x <= -14f; x += 6f)
            {
                Kit.Wall(g, x, 2f, x, 6.5f, WallHeight, dark);
                Kit.PointLight("CellMoonlight", g, new Vector3(x - 3f, 2.6f, 5.4f), Moon, 0.7f, 5f);
            }
            // East wall of the last cell, with the gap into the gallery behind the guard post shelves.
            Kit.Wall(g, -8f, 1f, -8f, 3.8f, WallHeight, dark);
            Kit.Wall(g, -8f, 5.6f, -8f, 6.5f, WallHeight, dark);
            Kit.Barrier(g, -44f, -2f, -7.4f, -2f);

            // Cell fronts along z = 2: closed bars, or bars with a 2 m opening.
            level.BarsWall(-44f, -42f, 2f, BarsHeight);
            level.BarsWall(-40f, -32f, 2f, BarsHeight);
            level.BarsWall(-32f, -30f, 2f, BarsHeight);
            level.BarsWall(-28f, -18f, 2f, BarsHeight);
            level.BarsWall(-16f, -14f, 2f, BarsHeight);
            level.BarsWall(-12f, -8f, 2f, BarsHeight);

            // Zone 1: Sombra's cell.
            Kit.Block("Cot", g, new Vector3(-42.6f, 0.25f, 5.7f), new Vector3(2.2f, 0.5f, 0.9f), Kit.Mat("Wood"));
            Kit.Block("Bucket", g, new Vector3(-38.6f, 0.25f, 3f), new Vector3(0.4f, 0.5f, 0.4f), Kit.Mat("Wood"));
            Kit.Block("WindowSlit", g, new Vector3(-41f, 2.9f, 6.35f), new Vector3(0.9f, 0.35f, 0.15f), Kit.Mat("Silhouette"), 0f, false);
            Kit.PointLight("Candle", g, new Vector3(-39.2f, 1.2f, 5.2f), Candle, 2.2f, 6f);
            level.Pickup("metal_fragment", new Vector3(-38.8f, 0f, 5.8f), "MetalFragment");
            level.Document("transfer_order", new Vector3(-42.6f, 0.52f, 5.6f), Story.TransferOrder);
            Transform cellDoor = level.Door("cell", new Vector3(-41f, 0f, 2f), 2f, BarsHeight, 0f, true, "Cell door", "Reja de la celda",
                "MetalFragment", true, "", Flags.CellEscaped,
                new LocalizedText("The lock is old and crude. Something thin and hard could force it.",
                    "La cerradura es vieja y tosca. Algo fino y duro podría forzarla.")).transform;
            level.CameraZone("Cell", -44f, -38f, 2.2f, 6.5f, 14f, 8f, 34f);
            level.Checkpoint("cell_escape", new Vector3(-41f, 0f, 0f), new Vector3(4f, 2.5f, 3f));

            // Zone 2: the corridor and its patrol. He turns around past the second open cell.
            level.Enemy("Enemy_Guard", "west_corridor", new Vector3(-12f, 0.05f, 0f), -1f, null, new Vector3(-24f, 0f, 0f), new Vector3(-10f, 0f, 0f));
            level.Document("watch_roster", new Vector3(-15.4f, 0f, 5.4f), Story.WatchRoster);
            foreach (float x in new[] { -35f, -23f, -11f })
            {
                level.Torch(x, 2.7f, 1.7f, Torch);
            }
            level.FloorArrow(-29f, 2f);
            level.FloorArrow(-17f, 2f);
            level.FloorArrow(-13f, 2f);
            level.ForegroundColumns(-4.4f, -34.5f, -22.5f);
            level.CameraZone("WestCorridor", -44f, -8f, -2f, 2.2f, 23f, 12.5f, 40f);
            return cellDoor;
        }

        // Zone 3: the guard post under the cupola. The guard watches the corridor door; the gallery behind
        // the shelves (reached through the last cell) is the secondary route to the keys and the block gate.
        private static Transform GuardPost(LevelBuilder level)
        {
            Transform g = level.Geometry;
            Material stone = Kit.Mat("Stone");
            Kit.Floor("Floor_GuardPost", g, -7.4f, 8f, -5f, 7f, Kit.Mat("Wood"));
            Kit.Wall(g, -8f, -5f, -8f, -1f, WallHeight, stone);
            Kit.Wall(g, -8f, 6.5f, -8f, 7f, WallHeight, stone);
            Kit.Wall(g, -8f, 7f, 8f, 7f, 5.2f, stone);
            Kit.Wall(g, 8f, -5f, 8f, -1f, WallHeight, stone);
            Kit.Wall(g, 8f, 1f, 8f, 7f, WallHeight, stone);
            Kit.Barrier(g, -8f, -5f, 8f, -5f);
            for (float x = -7f; x <= 3f; x += 2f)
            {
                Kit.Block("Shelf", g, new Vector3(x, 1.3f, 3f), new Vector3(2f, 2.6f, 0.5f), Kit.Mat("Wood"));
            }
            Kit.Block("Desk", g, new Vector3(6f, 0.45f, 5.6f), new Vector3(2.4f, 0.9f, 1f), Kit.Mat("Wood"));
            Kit.Block("Stool", g, new Vector3(-1.2f, 0.3f, -1.6f), new Vector3(0.6f, 0.6f, 0.6f), Kit.Mat("Wood"));
            Kit.PointLight("Chandelier", g, new Vector3(0f, 3.6f, 0f), Candle, 3f, 13f);
            Kit.PointLight("DeskLamp", g, new Vector3(6f, 1.7f, 5.2f), Candle, 1.6f, 5f);
            Kit.PointLight("GalleryLamp", g, new Vector3(-3f, 2.2f, 5.2f), Candle, 0.8f, 5f);

            level.Enemy("Enemy_Guard", "guard_post", new Vector3(-2.5f, 0.05f, -1f), -1f);
            Transform keys = level.Pickup("block_keys", new Vector3(6f, 0.9f, 5.6f), "BlockKeys", Flags.KeysTaken).transform;
            level.FloorArrow(5.8f, 3.4f, 180f);
            level.ForegroundColumns(-7.6f, -6f, 4f);
            level.CameraZone("GuardPost", -8f, 8f, -5f, 7f, 27f, 14.5f, 42f);
            return keys;
        }

        // Zone 4: the narrative room. Seven cells with prisoners; Tomás puts the decision to Sombra.
        private static Transform PrisonerBlock(LevelBuilder level, out GameObject prisonersInCells)
        {
            Transform g = level.Geometry;
            Material dark = Kit.Mat("StoneDark");
            Kit.Floor("Floor_PrisonerBlock", g, 8f, 36f, -2.5f, 6.5f, Kit.Mat("FloorStone"));
            Kit.Wall(g, 8f, 6.5f, 36f, 6.5f, WallHeight, dark);
            Kit.Wall(g, 36f, -2.5f, 36f, -1f, WallHeight, dark);
            Kit.Wall(g, 36f, 1f, 36f, 6.5f, WallHeight, dark);
            Kit.Barrier(g, 8f, -2.5f, 36f, -2.5f);
            for (int cell = 0; cell < 7; cell++)
            {
                float x = 8f + cell * 4f;
                if (cell > 0)
                {
                    Kit.Wall(g, x, 2.5f, x, 6.5f, WallHeight, dark);
                }
                level.BarsWall(x, x + 1f, 2.5f, BarsHeight);
                level.BarsWall(x + 3f, x + 4f, 2.5f, BarsHeight);
                // Cell doors only open if Sombra frees the prisoners.
                level.Door($"block_cell_{cell}", new Vector3(x + 2f, 0f, 2.5f), 2f, BarsHeight, 0f, true, null, null, null, false, Flags.PrisonersFreed);
            }

            level.Door("block_entrance", new Vector3(8f, 0f, 0f), 2f, BarsHeight, 90f, true, "Prisoner block gate", "Reja del bloque de prisioneros",
                "BlockKeys", false, "", "", new LocalizedText("Locked. The keys hang at the guard post.", "Cerrada. Las llaves cuelgan en el puesto de guardia."));
            level.Door("block_exit", new Vector3(36f, 0f, 0f), 2f, BarsHeight, 90f, true, "Gate to the stores", "Reja hacia los depósitos",
                null, false, Flags.DecisionMade, "", new LocalizedText("Barred. The prisoners are calling you from their cells.",
                    "Atrancada. Los presos te llaman desde sus celdas."));

            Transform inCells = Kit.Group("Prisoners_InCells", level.Gameplay);
            prisonersInCells = inCells.gameObject;
            Transform tomas = level.Talker("tomas", "Tomas", new Vector3(22f, 0f, 3.5f), "Tomás", "Tomás", "Dialogue_PrisonerDecision", inCells,
                (Flags.PrisonersAbandoned, "Dialogue_PrisonerAbandoned")).transform;
            level.Ambient("prisoner_a", "Prisoner", new Vector3(10.2f, 0f, 4.6f), "Prisoner", "Preso", inCells,
                new LocalizedText("Water... just a little water.", "Agua... solo un poco de agua."),
                new LocalizedText("Is that Sombra? They said he was a dead man.", "¿Ese es Sombra? Decían que era hombre muerto."));
            level.Ambient("prisoner_b", "Prisoner", new Vector3(14.6f, 0f, 5f), "Prisoner", "Preso", inCells,
                new LocalizedText("Three years without a trial. Three.", "Tres años sin juicio. Tres."),
                new LocalizedText("Talk to the printer. He knows this place.", "Habla con el impresor. Conoce este lugar."));
            level.Ambient("prisoner_c", "Prisoner", new Vector3(29.4f, 0f, 4.8f), "Prisoner", "Preso", inCells,
                new LocalizedText("The guard changes with the first light.", "La guardia cambia con la primera luz."));
            level.Ambient("prisoner_d", "Prisoner", new Vector3(33.8f, 0f, 5.2f), "Prisoner", "Preso", inCells,
                new LocalizedText("Long live the Junta...", "Viva la Junta..."));

            foreach (float x in new[] { 10f, 22f, 34f })
            {
                level.Torch(x, 2.9f, 2.2f, Torch, 2.2f, 7f);
            }
            level.ForegroundColumns(-5.2f, 11.5f, 30f);
            level.CameraZone("PrisonerBlock", 8f, 36f, -2.5f, 2.5f, 19f, 15f, 46f);
            level.Reveal("prisoner_block", new Vector3(10.5f, 0f, 0f), new Vector3(2.5f, 3f, 5f), new Vector3(22f, 6.5f, -13.5f), new Vector3(17f, 0f, 0f), 50f, 3f);
            level.Checkpoint("decision", new Vector3(24f, 0f, 0f), default, Flags.DecisionMade);
            return tomas;
        }

        // Zone 5: Sombra gets his blade back; a guard bursts in from the service door for the first fight.
        private static Transform ConfiscatedGoods(LevelBuilder level)
        {
            Transform g = level.Geometry;
            Material stone = Kit.Mat("Stone");
            Kit.Floor("Floor_Confiscated", g, 36f, 48f, -3f, 4.5f, Kit.Mat("Wood"));
            Kit.Wall(g, 36f, 4.5f, 48f, 4.5f, WallHeight, stone);
            Kit.Wall(g, 48f, -3f, 48f, -1f, WallHeight, stone);
            Kit.Wall(g, 48f, 1f, 48f, 4.5f, WallHeight, stone);
            Kit.Barrier(g, 36f, -3f, 48f, -3f);
            foreach (float x in new[] { 37.6f, 44.5f, 46.2f })
            {
                Kit.Block("Crate", g, new Vector3(x, 0.5f, 3.6f), new Vector3(1.1f, 1f, 1.1f), Kit.Mat("Wood"));
            }
            Kit.Block("Table", g, new Vector3(41f, 0.45f, 3.4f), new Vector3(2.4f, 0.9f, 1f), Kit.Mat("Wood"));
            Kit.PointLight("Lantern", g, new Vector3(41f, 2.2f, 2.6f), Candle, 2.4f, 9f);

            Transform blade = level.Pickup("short_blade", new Vector3(41f, 0.9f, 3.4f), "ShortBlade", Flags.WeaponRecovered).transform;
            level.Document("broadsheet", new Vector3(44.5f, 1f, 3.5f), Story.Broadsheet);
            level.Door("service_door", new Vector3(48f, 0f, 0f), 2f, BarsHeight, 90f, false, "Service door", "Puerta de servicio",
                null, false, Flags.WeaponRecovered, "", new LocalizedText("Barred from the other side.", "Atrancada desde el otro lado."));
            EnemyStateMachine guard = level.Enemy("Enemy_Guard", "tutorial", new Vector3(51f, 0.05f, 4f), -1f);
            Kit.Wire(guard, ("alertOnFlag", Flags.WeaponRecovered));
            level.Checkpoint("weapon", new Vector3(40f, 0f, 0f), default, Flags.WeaponRecovered);
            level.ForegroundColumns(-5.4f, 38f);
            level.CameraZone("Confiscated", 36f, 48f, -3f, 4.5f, 20f, 13f, 42f);
            return blade;
        }

        // Zone 6: a breather running into the screen. Lever for the courtyard gate, and bandages.
        private static Transform ServiceCorridor(LevelBuilder level)
        {
            Transform g = level.Geometry;
            Material stone = Kit.Mat("Stone");
            Kit.Floor("Floor_Service", g, 48f, 54f, -3f, 14f, Kit.Mat("FloorStone"));
            Kit.Wall(g, 54f, -3f, 54f, 14f, WallHeight, stone);
            Kit.Wall(g, 48f, 4.5f, 48f, 14f, WallHeight, stone);
            Kit.Barrier(g, 48f, -3f, 54f, -3f);
            Kit.PointLight("ServiceLamp", g, new Vector3(51f, 2.4f, 5f), Candle, 1.2f, 7f);
            Kit.PointLight("ServiceTorch", g, new Vector3(53.4f, 2.4f, 11.5f), Torch, 1.8f, 7f);

            level.Pickup("bandage_a", new Vector3(49.2f, 0f, 7f), "Bandage");
            level.Pickup("bandage_b", new Vector3(52.6f, 0f, 12.6f), "Bandage");
            Transform lever = level.Lever("courtyard", new Vector3(53.7f, 0f, 10f), 90f, Flags.CourtyardOpened, "", "Courtyard lever", "Palanca del patio",
                "A chain rattles: the courtyard gate is open.", "Una cadena rechina: la reja del patio está abierta.").transform;
            level.Door("courtyard_gate", new Vector3(51f, 0f, 14f), 2f, BarsHeight, 0f, true, "Courtyard gate", "Reja del patio",
                null, false, Flags.CourtyardOpened, "", new LocalizedText("It opens with the lever in this corridor.", "Se abre con la palanca de este corredor."));
            level.FloorArrow(51f, 12.4f);
            level.CameraZone("Service", 48f, 54f, -3f, 14f, 38f, 13f, 42f);
            return lever;
        }

        // Zone 7: the big fight, shaped by the decision. Left alone, the prisoners stay locked up and the
        // courtyard keeps its full guard. Freed, they riot on the west side: three guards leave the central
        // route and the east gallery opens as a way around.
        private static void Courtyard(LevelBuilder level, GameObject prisonersInCells)
        {
            Transform g = level.Geometry;
            Material stone = Kit.Mat("Stone");
            Kit.Floor("Floor_Courtyard", g, 32f, 72f, 14f, 34f, Kit.Mat("Earth"));
            // The side facing the camera is a low parapet so the yard stays visible from the south.
            Kit.Wall(g, 32f, 14f, 50f, 14f, 1f, stone);
            Kit.Wall(g, 52f, 14f, 72f, 14f, 1f, stone);
            Kit.Barrier(g, 32f, 14f, 50f, 14f);
            Kit.Barrier(g, 52f, 14f, 72f, 14f);
            Kit.Wall(g, 32f, 14f, 32f, 34f, WallHeight, stone);
            Kit.Wall(g, 72f, 14f, 72f, 44f, WallHeight, stone);
            Kit.Wall(g, 66f, 17.5f, 66f, 34f, 2.4f, stone);
            // Toward the gate yard, another low parapet: the final fight must not be seen through bars.
            Kit.Wall(g, 32f, 34f, 48f, 34f, 1f, stone);
            Kit.Wall(g, 54f, 34f, 66f, 34f, 1f, stone);
            Kit.Barrier(g, 32f, 34f, 48f, 34f);
            Kit.Barrier(g, 54f, 34f, 66f, 34f);
            foreach (Vector3 cover in new[] { new Vector3(40f, 0.6f, 20f), new Vector3(44f, 0.6f, 29f), new Vector3(58f, 0.6f, 21f), new Vector3(60f, 0.6f, 29f) })
            {
                Kit.Block("Cover_Crates", g, cover, new Vector3(2f, 1.2f, 1.2f), Kit.Mat("Wood"));
            }
            Kit.Block("Well", g, new Vector3(49f, 0.5f, 24f), new Vector3(2.2f, 1f, 2.2f), stone);
            foreach (Vector3 torch in new[]
                     {
                         new Vector3(33f, 2.6f, 19f), new Vector3(33f, 2.6f, 29f), new Vector3(40f, 2.9f, 33.4f), new Vector3(60f, 2.9f, 33.4f),
                         new Vector3(65.4f, 2.4f, 22f), new Vector3(65.4f, 2.4f, 30f), new Vector3(49f, 1.7f, 24f), new Vector3(71.4f, 2.6f, 26f)
                     })
            {
                level.Torch(torch.x, torch.y, torch.z, Torch, 2.6f, 9f);
            }

            level.Enemy("Enemy_Guard", "yard_patrol", new Vector3(40f, 0.05f, 24f), 1f, null, new Vector3(38f, 0f, 24f), new Vector3(60f, 0f, 24f));
            level.Enemy("Enemy_Guard", "yard_gate_post", new Vector3(51f, 0.05f, 31.5f), -1f);
            Transform fullGuard = Kit.Group("Guards_FullDefense", level.Gameplay);
            level.Enemy("Enemy_Guard", "yard_extra_a", new Vector3(44f, 0.05f, 18f), 1f, fullGuard, new Vector3(44f, 0f, 18f), new Vector3(44f, 0f, 31f));
            level.Enemy("Enemy_Guard", "yard_extra_b", new Vector3(57f, 0.05f, 31f), -1f, fullGuard, new Vector3(57f, 0f, 31f), new Vector3(57f, 0f, 18f));
            level.Enemy("Enemy_Guard", "yard_extra_c", new Vector3(56f, 0.05f, 27f), -1f, fullGuard);

            Transform riot = Kit.Group("PrisonerRiot", level.Gameplay);
            level.Ambient("riot_a", "Prisoner", new Vector3(35f, 0f, 30f), "Freed prisoner", "Preso liberado", riot,
                new LocalizedText("Liberty! Liberty!", "¡Libertad! ¡Libertad!"));
            level.Ambient("riot_b", "Prisoner", new Vector3(36.6f, 0f, 31.6f), "Freed prisoner", "Preso liberado", riot,
                new LocalizedText("Over here, you dogs of the king!", "¡Por aquí, perros del rey!"));
            level.Ambient("riot_c", "Tomas", new Vector3(34.4f, 0f, 32.2f), "Tomás", "Tomás", riot,
                new LocalizedText("The east gallery, Sombra! Go!", "¡La galería este, Sombra! ¡Corre!"));
            Kit.PointLight("RiotFire", riot, new Vector3(35.5f, 1f, 31f), Torch, 5f, 10f);
            Kit.Quad("RouteArrow", riot, new Vector3(64f, 0.03f, 16f), new Vector2(1.2f, 1.2f), Kit.Mat("Fx_FloorArrow"), true, 90f);
            level.Reaction(Flags.PrisonersGone, new[] { riot.gameObject }, new[] { fullGuard.gameObject, prisonersInCells });

            level.Door("east_gallery", new Vector3(66f, 0f, 16f), 3f, BarsHeight, 90f, true, "East gallery gate", "Reja de la galería este",
                null, false, Flags.PrisonersGone, "", new LocalizedText("Chained shut.", "Cerrada con cadena."));
            level.Document("unsent_letter", new Vector3(69.6f, 0f, 27f), Story.UnsentLetter);
            level.Reveal("courtyard", new Vector3(51f, 0f, 15.2f), new Vector3(3f, 3f, 1.6f), new Vector3(51f, 17f, -2f), new Vector3(38f, 0f, 0f), 55f, 3f);
            level.CameraZone("Courtyard", 32f, 72f, 14f, 34f, 38f, 16f, 46f);
        }

        // Zone 8: the warden, the gate mechanism and the way out, lit by the dawn over Quito.
        private static void OuterGate(LevelBuilder level, out Transform warden, out Transform gateLever, out Transform exit)
        {
            Transform g = level.Geometry;
            Material stone = Kit.Mat("Stone");
            Kit.Floor("Floor_GateYard", g, 42f, 72f, 34f, 44f, Kit.Mat("Cobble"));
            Kit.Floor("Floor_Outside", g, 50f, 64f, 44f, 50f, Kit.Mat("Cobble"));
            Kit.Wall(g, 42f, 34f, 42f, 44f, WallHeight, stone);
            Kit.Wall(g, 42f, 44f, 54f, 44f, 6f, stone, 1f);
            Kit.Wall(g, 60f, 44f, 72f, 44f, 6f, stone, 1f);
            Kit.Block("GateLintel", g, new Vector3(57f, 5.55f, 44f), new Vector3(7f, 0.9f, 1f), stone, 0f, false);
            Kit.Barrier(g, 50f, 44.6f, 50f, 50f);
            Kit.Barrier(g, 64f, 44.6f, 64f, 50f);
            foreach (Vector3 lamp in new[] { new Vector3(52.5f, 3.2f, 43f), new Vector3(61.5f, 3.2f, 43f), new Vector3(57f, 4f, 47f) })
            {
                Kit.PointLight("DawnLight", g, lamp, Dawn, 3f, 12f);
            }

            level.Checkpoint("final_gate", new Vector3(57f, 0f, 35.2f), new Vector3(30f, 3f, 1.4f));
            EnemyStateMachine boss = level.Enemy("Enemy_ExitWarden", "exit_warden", new Vector3(57f, 0.05f, 41f), -1f);
            Kit.Wire(boss, ("flagOnDefeated", Flags.BossDefeated));
            warden = level.Marker("Warden", new Vector3(57f, 0f, 41f));
            gateLever = level.Lever("outer_gate", new Vector3(62f, 0f, 43.4f), 0f, Flags.ExitOpened, Flags.BossDefeated, "Gate mechanism", "Mecanismo de la puerta",
                "The great gate groans open. Dawn floods the yard.", "El gran portón se abre con un quejido. El alba inunda el patio.").transform;
            level.Door("outer_gate", new Vector3(57f, 0f, 44f), 6f, 5f, 0f, false, "Outer gate", "Puerta exterior",
                null, false, Flags.ExitOpened, "", new LocalizedText("The mechanism is beside the gate, and the warden never leaves it.",
                    "El mecanismo está junto a la puerta, y el responsable de la salida nunca se aparta de ella."));

            BoxCollider exitTrigger = Kit.Trigger("ExitToQuito", level.Zones, new Vector3(57f, 0f, 47.5f), new Vector3(10f, 3f, 1.5f));
            exitTrigger.gameObject.AddComponent<SceneExit>();
            exit = exitTrigger.transform;
            level.FloorArrow(57f, 45.6f);
            level.Reveal("way_out", new Vector3(57f, 0f, 42.8f), new Vector3(6f, 3f, 2.4f), new Vector3(57f, 3f, 35.5f), new Vector3(2f, 0f, 0f), 50f, 3.2f, Flags.ExitOpened);
            level.CameraZone("OuterGate", 42f, 72f, 34f, 44f, 34f, 18f, 46f);
        }

        // Architecture Sombra never enters: cupola, the other wings, perimeter wall with watchtowers, and
        // the Quito skyline behind the outer gate. No colliders, so it costs nothing in physics or navigation.
        private static void Backdrop(LevelBuilder level)
        {
            Transform backdrop = Kit.Group("Backdrop", level.Geometry);
            Material silhouette = Kit.Mat("Silhouette");
            Material dark = Kit.Mat("StoneDark");
            Kit.Primitive(PrimitiveType.Cylinder, "CupolaDrum", backdrop, new Vector3(0f, 4.5f, 15f), new Vector3(13f, 4.5f, 13f), dark, false);
            Kit.Primitive(PrimitiveType.Sphere, "Cupola", backdrop, new Vector3(0f, 9f, 15f), new Vector3(12.5f, 9f, 12.5f), silhouette, false);
            Kit.Block("Wing_NorthEast", backdrop, new Vector3(15.5f, 4f, 22.1f), new Vector3(30f, 8f, 10f), silhouette, -55f, false);
            Kit.Block("Wing_NorthWest", backdrop, new Vector3(-15.5f, 4f, 22.1f), new Vector3(30f, 8f, 10f), silhouette, 55f, false);
            Kit.Block("Perimeter_NorthWest", backdrop, new Vector3(-10f, 3f, 44f), new Vector3(104f, 6f, 1f), dark, 0f, false);
            Kit.Block("Perimeter_NorthEast", backdrop, new Vector3(77f, 3f, 44f), new Vector3(10f, 6f, 1f), dark, 0f, false);
            Kit.Block("Perimeter_East", backdrop, new Vector3(82f, 3f, 15f), new Vector3(1f, 6f, 58f), dark, 0f, false);
            Kit.Block("Perimeter_West", backdrop, new Vector3(-62f, 3f, 15f), new Vector3(1f, 6f, 58f), dark, 0f, false);
            foreach (Vector3 tower in new[] { new Vector3(52f, 0f, 44.6f), new Vector3(62f, 0f, 44.6f), new Vector3(82f, 0f, 44f), new Vector3(-62f, 0f, 44f), new Vector3(10f, 0f, 44f) })
            {
                Kit.Block("Watchtower", backdrop, tower + Vector3.up * 4.5f, new Vector3(2.6f, 9f, 2.6f), dark, 0f, false);
                Kit.Block("WatchtowerRoof", backdrop, tower + Vector3.up * 9.3f, new Vector3(3.4f, 0.6f, 3.4f), Kit.Mat("Terracotta"), 0f, false);
            }

            Transform skyline = Kit.Group("QuitoSkyline", backdrop);
            var random = new System.Random(1809);
            for (int i = 0; i < 30; i++)
            {
                float height = 4.5f + (float)random.NextDouble() * 6f;
                var position = new Vector3(8f + i * 3.4f, height * 0.5f, 58f + (float)random.NextDouble() * 22f);
                Kit.Block("House", skyline, position, new Vector3(3.2f, height, 5f), Kit.Mat("Plaster"), 0f, false);
                Kit.Block("Roof", skyline, position + Vector3.up * (height * 0.5f + 0.25f), new Vector3(3.7f, 0.5f, 5.5f), Kit.Mat("Terracotta"), 0f, false);
            }
            Kit.Block("ChurchTower_A", skyline, new Vector3(52f, 10f, 84f), new Vector3(4f, 20f, 4f), Kit.Mat("Plaster"), 0f, false);
            Kit.Block("ChurchTower_B", skyline, new Vector3(62f, 10f, 84f), new Vector3(4f, 20f, 4f), Kit.Mat("Plaster"), 0f, false);
            Kit.Primitive(PrimitiveType.Sphere, "Pichincha", skyline, new Vector3(30f, -25f, 210f), new Vector3(300f, 150f, 60f), silhouette, false);
            Kit.PointLight("DawnGlow", skyline, new Vector3(57f, 12f, 58f), Dawn, 40f, 60f);
            // Brighter than white on purpose: the distance fog eats most of it and bloom does the rest.
            GameObject sky = Kit.Quad("DawnSky", skyline, new Vector3(30f, 14f, 96f), new Vector2(190f, 44f), Kit.Mat("Fx_DawnSky"), false);
            sky.transform.localRotation = Quaternion.identity;
        }

        // The active map is drawn from these. Backdrop zones give the star plan even before anything is explored.
        private static void MapZones(LevelBuilder level)
        {
            level.MapZone("grounds", 10f, 12f, 144f, 66f, isBackdrop: true);
            level.MapZone("rotunda", 0f, 0f, 15f, 15f, isBackdrop: true);
            level.MapZone("rotunda_diagonal", 0f, 0f, 15f, 15f, yaw: 45f, isBackdrop: true);
            level.MapZone("wing_west", -26f, 2f, 36f, 9f, isBackdrop: true);
            level.MapZone("wing_east", 28f, 2f, 40f, 9f, isBackdrop: true);
            level.MapZone("wing_north_east", 15.5f, 22.1f, 30f, 10f, yaw: -55f, isBackdrop: true);
            level.MapZone("wing_north_west", -15.5f, 22.1f, 30f, 10f, yaw: 55f, isBackdrop: true);
            level.MapZone("wing_south", 0f, -21f, 10f, 28f, isBackdrop: true);

            level.MapZone("cell", -41f, 4.25f, 6f, 4.5f, "Sombra's cell", "Celda de Sombra");
            level.MapZone("corridor", -26f, 0f, 36f, 4f, "First corridor", "Corredor inicial");
            level.MapZone("guard_post", 0f, 1f, 16f, 12f, "Guard post", "Puesto de guardia");
            level.MapZone("prisoner_block", 22f, 2f, 28f, 9f, "Prisoner block", "Bloque de prisioneros");
            level.MapZone("confiscated", 42f, 0.75f, 12f, 7.5f, "Confiscated goods", "Objetos confiscados");
            level.MapZone("service", 51f, 5.5f, 6f, 17f, "Service corridor", "Corredor de servicio");
            level.MapZone("courtyard", 49f, 24f, 34f, 20f, "Inner courtyard", "Patio interior");
            level.MapZone("east_gallery", 69f, 24f, 6f, 20f, "East gallery", "Galería este", routeFlag: Flags.PrisonersGone);
            level.MapZone("outer_gate", 57f, 39f, 30f, 10f, "Outer gate", "Puerta exterior");
        }
    }
}
