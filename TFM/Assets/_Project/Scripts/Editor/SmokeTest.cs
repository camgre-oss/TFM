using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using OurLiberty.AI;
using OurLiberty.Combat;
using OurLiberty.Core;
using OurLiberty.Dialogue;
using OurLiberty.Interaction;
using OurLiberty.Player;
using OurLiberty.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace OurLiberty.Editor
{
    // Plays the demo end to end in Play mode with simulated keyboard and mouse, and checks each beat:
    // movement, interaction, stealth, the decision and its consequences, combat, checkpoints and respawn,
    // the change of scene to Quito and the end screen. Screenshots go to Logs/SmokeTest.
    // Menu: Our Liberty > Run Smoke Test.  Headless (no -quit, it exits by itself with 0 or 1):
    //   Unity -batchmode -projectPath TFM -executeMethod OurLiberty.Editor.SmokeTest.Run
    public static class SmokeTest
    {
        private const string RunningKey = "OurLiberty.SmokeTest.Running";

        private class Until
        {
            public string what;
            public Func<bool> condition;
            public float timeout;
        }

        private static readonly Stack<IEnumerator> Steps = new Stack<IEnumerator>();
        private static readonly List<string> Failures = new List<string>();
        private static Keyboard keyboard;
        private static Mouse mouse;
        private static Until waitingFor;
        private static double resumeTime;
        private static double deadline;
        private static int checks;

        private static double Now => EditorApplication.timeSinceStartup;
        private static PlayerCharacter Player => PlayerCharacter.Current;
        private static GameSession Session => GameSession.Instance;

        [MenuItem("Our Liberty/Run Smoke Test")]
        public static void Run()
        {
            SessionState.SetBool(RunningKey, true);
            EditorSceneManager.OpenScene($"{Kit.Root}/Scenes/{GameSession.PrisonScene}.unity");
            EditorApplication.EnterPlaymode();
        }

        // Entering Play mode reloads the domain; the session flag carries the run across it.
        [InitializeOnLoadMethod]
        private static void ResumeAfterReload()
        {
            if (SessionState.GetBool(RunningKey, false))
            {
                EditorApplication.playModeStateChanged += HandlePlayModeChanged;
            }
        }

        private static void HandlePlayModeChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.EnteredPlayMode)
            {
                return;
            }
            Application.targetFrameRate = 60;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>("SmokeTestKeyboard");
            mouse = InputSystem.AddDevice<Mouse>("SmokeTestMouse");
            Steps.Clear();
            Steps.Push(Script());
            EditorApplication.update += Tick;
        }

        private static void Tick()
        {
            try
            {
                if (waitingFor != null)
                {
                    if (waitingFor.condition())
                    {
                        waitingFor = null;
                    }
                    else if (Now > deadline)
                    {
                        Failures.Add("TIMEOUT waiting for: " + waitingFor.what);
                        Debug.LogError("[SmokeTest] TIMEOUT waiting for: " + waitingFor.what);
                        waitingFor = null;
                    }
                    else
                    {
                        return;
                    }
                }
                if (Now < resumeTime)
                {
                    return;
                }
                IEnumerator step = Steps.Peek();
                if (!step.MoveNext())
                {
                    Steps.Pop();
                    if (Steps.Count == 0)
                    {
                        Finish();
                    }
                    return;
                }
                switch (step.Current)
                {
                    case IEnumerator nested:
                        Steps.Push(nested);
                        break;
                    case float seconds:
                        resumeTime = Now + seconds;
                        break;
                    case Until until:
                        waitingFor = until;
                        deadline = Now + until.timeout;
                        break;
                }
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                Failures.Add("EXCEPTION: " + exception.Message);
                Finish();
            }
        }

        private static void Finish()
        {
            EditorApplication.update -= Tick;
            SessionState.SetBool(RunningKey, false);
            Debug.Log($"[SmokeTest] RESULT: {checks - Failures.Count}/{checks} checks passed, {Failures.Count} failed.\n" + string.Join("\n", Failures));
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(Failures.Count == 0 ? 0 : 1);
            }
            else
            {
                EditorApplication.ExitPlaymode();
            }
        }

        private static IEnumerator Script()
        {
            yield return WaitFor("player spawned", () => Player != null, 10f);
            yield return 1.5f;
            Check("starts in the cell, unarmed, exploring", Player.States.Current == PlayerState.Exploration && !Player.States.IsArmed);
            Check("first objective is the cell", LevelFlowController.Instance.Current.completedByFlag == Flags.CellEscaped);
            Shot("01_cell");

            // Movement in 2.5D: A/D on X, W/S on Z.
            Vector3 start = Player.transform.position;
            Keys(Key.D);
            yield return 0.7f;
            Keys();
            Check("D moves Sombra east (+X)", Player.transform.position.x > start.x + 1f);
            Keys(Key.S);
            yield return 0.5f;
            Keys();
            Check("S moves Sombra toward the camera (-Z)", Player.transform.position.z < start.z - 0.5f);
            Check("moving in depth shows the front sprite", Player.Sprite.Facing == Facing.Front);

            // Zone 1: the fragment forces the cell lock and is used up.
            yield return Use(new Vector3(-38.8f, 0.1f, 4.9f));
            Check("metal fragment picked up", Session.HasItem("item.MetalFragment"));
            yield return Use(new Vector3(-41f, 0.1f, 3f));
            Check("cell door opened", Session.HasFlag(Flags.CellEscaped) && Find<Door>("Door_cell").IsOpen);
            Check("fragment consumed by the lock", !Session.HasItem("item.MetalFragment"));
            yield return Go(new Vector3(-41f, 0.1f, 0f), 0.6f);
            Check("checkpoint 1 saved after the cell", Session.Checkpoints.Id == "checkpoint.cell_escape");

            // Modal screens: scan pulse, map and pause freeze and release the game.
            yield return Tap(Key.Tab);
            yield return Tap(Key.M);
            Check("M opens the map and pauses", Modal.IsOpen && Time.timeScale == 0f);
            Shot("02_map_prison");
            yield return Tap(Key.M);
            Check("M closes the map", !Modal.IsOpen && Time.timeScale == 1f);
            yield return Tap(Key.Escape);
            Check("Escape opens the pause menu", Modal.IsOpen);
            Shot("03_pause");
            yield return Tap(Key.Enter);
            Check("Enter presses the selected button, Continue (UI navigation works)", !Modal.IsOpen && Player.Input.IsGameplayEnabled);

            // Options: controls page and live language switch, then Escape steps back out page by page.
            yield return Tap(Key.Escape);
            Find<Button>("OptionsButton").onClick.Invoke();
            yield return 0.2f;
            Find<Button>("ControlsButton").onClick.Invoke();
            yield return 0.2f;
            TMP_Text keys = Find<TMP_Text>("Keys");
            Check("options list the controls with their keys", keys.gameObject.activeInHierarchy && keys.text.Contains("Tab") && keys.text.Contains("A D"));
            Shot("03b_controls");
            Language saved = Localization.Current;
            Localization.Current = saved == Language.Spanish ? Language.English : Language.Spanish;
            yield return 0.1f;
            string expectedHeader = Localization.Current == Language.English ? "CURRENT OBJECTIVE" : "OBJETIVO ACTUAL";
            Check("language switches live", Find<TMP_Text>("Header").text == expectedHeader);
            Localization.Current = saved;
            yield return Tap(Key.Escape);
            yield return Tap(Key.Escape);
            Check("Escape goes back from controls to the pause menu", Modal.IsOpen && Find<Button>("ContinueButton").gameObject.activeInHierarchy);
            yield return Tap(Key.Escape);
            Check("Escape closes the pause menu", !Modal.IsOpen && Player.Input.IsGameplayEnabled);

            // Zone 2: the patrol notices Sombra in front of him, attacks, and gives up when he hides.
            EnemyStateMachine patrol = Find<EnemyStateMachine>("Enemy_Guard_west_corridor");
            Check("corridor guard patrols", patrol.State == EnemyState.Patrol);
            float nextPlacement = 0f;
            yield return WaitFor("patrol guard engages Sombra", () =>
            {
                if (!patrol.IsEngaged && patrol.State == EnemyState.Patrol && Time.time >= nextPlacement)
                {
                    nextPlacement = Time.time + 2.5f;
                    float facing = patrol.GetComponent<CharacterSprite>().FacingSign;
                    Player.Movement.Teleport(patrol.transform.position + new Vector3(facing * 3.5f, 0.1f, 0f));
                }
                return patrol.IsEngaged;
            }, 15f);
            yield return 0.3f;
            Check("being chased puts Sombra in the Combat state", Player.States.Current == PlayerState.Combat || Player.States.Current == PlayerState.Damaged);
            yield return Click();
            yield return WaitFor("guard hits unarmed Sombra", () => Player.Health.Current < Player.Health.Max, 10f);
            Check("an unarmed click does not hurt the guard", patrol.GetComponent<Health>().Normalized >= 1f);
            Shot("04_chased");
            yield return Go(new Vector3(-42.5f, 0.1f, 5f), 0f);
            yield return WaitFor("guard loses Sombra and calms down", () => !CombatTracker.IsActive, 30f);
            Check("Sombra is exploring again", Player.States.Current == PlayerState.Exploration);

            // Zone 3: keys from the desk behind the guard, then the block gate.
            EnemyStateMachine postGuard = Find<EnemyStateMachine>("Enemy_Guard_guard_post");
            yield return WaitFor("post guard back at his post",
                () => postGuard.State == EnemyState.Idle && Vector3.Distance(postGuard.transform.position, new Vector3(-2.5f, 0f, -1f)) < 0.6f, 25f);
            yield return 0.5f;
            yield return Use(new Vector3(6f, 0.1f, 4.6f));
            Check("block keys taken", Session.HasFlag(Flags.KeysTaken));
            Check("guard post never noticed (secondary route works)", !postGuard.IsEngaged && postGuard.State == EnemyState.Idle);
            Shot("05_guard_post");
            yield return Use(new Vector3(7f, 0.1f, 0f));
            Check("block gate unlocked with the keys", Find<Door>("Door_block_entrance").IsOpen);

            // Zone 4: reveal shot, conversation with Tomás, choose W = free the prisoners.
            yield return Go(new Vector3(10.5f, 0.1f, 0f), 0.4f);
            Check("entering the block plays the reveal", Player.States.Current == PlayerState.Cutscene);
            Shot("06_block_reveal");
            yield return WaitFor("block reveal ends", () => Player.States.IsFree, 8f);

            // Ambient prisoners: [E] is offered only where pressing it does something.
            TMP_Text chatter = Find<AmbientNpc>("Npc_prisoner_a").GetComponentInChildren<TMP_Text>(true);
            yield return Go(new Vector3(10.2f, 0.1f, 1.9f), 0.6f);
            string lineBefore = chatter.text;
            yield return Tap(Key.E);
            Check("[E] Listen moves a prisoner with several lines to the next one", chatter.gameObject.activeSelf && chatter.text != lineBefore);
            Check("a prisoner with a single line offers no [E] prompt", !Find<AmbientNpc>("Npc_prisoner_c").CanInteract);

            yield return Go(new Vector3(22f, 0.1f, 1.9f), 0.5f);
            yield return Tap(Key.E);
            Check("talking to Tomás starts a dialogue", DialogueRunner.Instance.IsRunning && Player.States.Current == PlayerState.Dialogue);
            for (int i = 0; i < 8; i++)
            {
                yield return Tap(Key.Space, 0.2f);
            }
            Shot("07_decision");
            Check("the dialogue waits on the decision", DialogueRunner.Instance.IsRunning && !Session.HasFlag(Flags.PrisonersFreed));
            yield return Tap(Key.W);
            Check("W chooses to free the prisoners", Session.HasFlag(Flags.PrisonersFreed));
            for (int i = 0; i < 6 && DialogueRunner.Instance.IsRunning; i++)
            {
                yield return Tap(Key.Space, 0.2f);
            }
            Check("dialogue finished", !DialogueRunner.Instance.IsRunning);
            Check("freeing them holds Sombra in the block", Player.States.Current == PlayerState.Cutscene);
            yield return WaitFor("decision consequences in place", () => Session.HasFlag(Flags.DecisionMade), 10f);
            Check("riot is on, extra guards gone, prisoners out of their cells",
                FindObject("PrisonerRiot").activeSelf && !FindObject("Guards_FullDefense").activeSelf && !FindObject("Prisoners_InCells").activeSelf);
            Check("east gallery (lateral route) opened", Find<Door>("Door_east_gallery").IsOpen);
            Check("way forward opened", Find<Door>("Door_block_exit").IsOpen);
            Check("checkpoint 2 saved after the decision", Session.Checkpoints.Id == "checkpoint.decision");

            // Zone 5: weapon, then the tutorial fight with real clicks.
            EnemyStateMachine tutorial = Find<EnemyStateMachine>("Enemy_Guard_tutorial");
            yield return Use(new Vector3(41f, 0.1f, 2.5f));
            Check("blade recovered: Sombra is armed", Player.States.IsArmed);
            Check("checkpoint 3 saved after the weapon", Session.Checkpoints.Id == "checkpoint.weapon");
            MouseButtons(false, true);
            yield return 0.3f;
            Check("right click raises the guard", Player.Combat.IsBlocking);
            MouseButtons(false, false);
            yield return WaitFor("tutorial guard comes for Sombra", () => tutorial.IsEngaged, 5f);
            // W/S keep working in a fight, at reduced speed.
            float depthBefore = Player.transform.position.z;
            Keys(Key.S);
            yield return 0.6f;
            Keys();
            Check("S still moves Sombra in depth during a fight",
                Player.States.Current == PlayerState.Combat && Player.transform.position.z < depthBefore - 0.5f);
            yield return WaitFor("tutorial guard reaches Sombra",
                () => Vector3.Distance(tutorial.transform.position, Player.transform.position) < 1.8f, 12f);
            Shot("08_first_fight");
            float guardHealthBefore = tutorial.GetComponent<Health>().Current;
            float sombraHealthBefore = Player.Health.Current;
            yield return Click();
            yield return 0.4f;
            Check("a left click hurts the guard", tutorial.GetComponent<Health>().Current < guardHealthBefore);
            for (int i = 0; i < 60 && tutorial.State != EnemyState.Defeated && Player.Health.IsAlive; i++)
            {
                yield return Click();
                yield return 0.25f;
            }
            Check("the guard lands a hit while Sombra chains clicks (no stun-lock)", Player.Health.Current < sombraHealthBefore);
            Check("tutorial guard defeated with the combo", tutorial.State == EnemyState.Defeated);
            Check("Sombra survived the tutorial fight", Player.Health.IsAlive);
            yield return WaitFor("combat ends after the last guard falls", () => Player.States.Current == PlayerState.Exploration, 5f);

            // Sweep and dodge respond.
            yield return Tap(Key.Q);
            Check("Q starts the sweep cooldown", Player.Combat.SweepReadiness < 1f);
            Vector3 beforeDodge = Player.transform.position;
            yield return Tap(Key.LeftAlt, 0.4f);
            Check("Alt dodges", Vector3.Distance(beforeDodge, Player.transform.position) > 1.5f);

            // Zone 6: bandage and lever.
            yield return Use(new Vector3(49.2f, 0.1f, 6.2f));
            Check("bandage picked up", Session.State.bandages == 1);
            Player.Health.TakeDamage(new DamageInfo(30f, Player.transform.position + Vector3.right));
            float hurt = Player.Health.Current;
            yield return 0.8f;
            yield return Tap(Key.R, 0.8f);
            Check("R uses the bandage and heals", Player.Health.Current > hurt && Session.State.bandages == 0);
            yield return Use(new Vector3(52.8f, 0.1f, 10f));
            Check("lever opens the courtyard", Session.HasFlag(Flags.CourtyardOpened) && Find<Door>("Door_courtyard_gate").IsOpen);

            // Death: back to checkpoint 3 with the world as it was then.
            Player.Health.TakeDamage(new DamageInfo(999f, Player.transform.position + Vector3.right));
            Check("lethal damage defeats Sombra", Player.States.Current == PlayerState.Defeated);
            PlayerCharacter fallen = Player;
            yield return WaitFor("respawn at the last checkpoint", () => Player != null && Player != fallen && !Session.IsBusy, 15f);
            yield return 0.5f;
            Check("respawned at checkpoint 3 with full health",
                Vector3.Distance(Player.transform.position, new Vector3(40f, 0f, 0f)) < 2f && Player.Health.Normalized >= 1f);
            Check("progress before the checkpoint kept (weapon, decision)", Player.States.IsArmed && Session.HasFlag(Flags.DecisionMade));
            Check("progress after the checkpoint undone (lever, bandage)", !Session.HasFlag(Flags.CourtyardOpened) && Session.State.bandages == 0);
            Check("decision consequences survive the reload", FindObject("PrisonerRiot").activeSelf && Find<Door>("Door_east_gallery").IsOpen);
            Shot("09_respawn");

            // Replay the stretch quickly, then the courtyard.
            tutorial = Find<EnemyStateMachine>("Enemy_Guard_tutorial");
            tutorial.GetComponent<Health>().TakeDamage(new DamageInfo(999f, Player.transform.position));
            yield return Use(new Vector3(52.8f, 0.1f, 10f));
            // Walked, not teleported: the open doorway must be free of invisible colliders.
            yield return Go(new Vector3(51f, 0.1f, 12.5f), 0.3f);
            Keys(Key.W);
            yield return WaitFor("courtyard reveal starts at the gate", () => Player.States.Current == PlayerState.Cutscene, 4f);
            Shot("10_courtyard_reveal");
            yield return WaitFor("courtyard reveal ends", () => Player.States.IsFree, 8f);
            yield return WaitFor("Sombra walks on into the courtyard", () => Player.transform.position.z > 16.5f, 4f);
            Keys();
            Check("the courtyard gate can be walked through", Player.transform.position.z > 16.5f);
            yield return 1f;
            Shot("11_courtyard");

            // Zone 8: final checkpoint, the warden, the mechanism and the way out.
            yield return Go(new Vector3(57f, 0.1f, 35.4f), 0.6f);
            Check("checkpoint 4 saved before the final fight", Session.Checkpoints.Id == "checkpoint.final_gate");
            EnemyStateMachine warden = Find<EnemyStateMachine>("Enemy_ExitWarden_exit_warden");
            Check("mechanism locked while the warden stands", !Find<Lever>("Lever_outer_gate").CanInteract);
            yield return WaitFor("the warden engages", () => warden.IsEngaged, 8f);
            yield return WaitFor("the warden closes in", () => Vector3.Distance(warden.transform.position, Player.transform.position) < 3f, 12f);
            Shot("12_boss");
            float wardenHealth = warden.GetComponent<Health>().Current;
            yield return Tap(Key.Q);
            Check("a sweep does not knock the warden down", warden.State != EnemyState.Stunned);
            for (int i = 0; i < 80 && warden.State != EnemyState.Defeated; i++)
            {
                warden.GetComponent<Health>().TakeDamage(new DamageInfo(10f, Player.transform.position, true));
                yield return 0.05f;
            }
            Check("warden has more health than a guard and falls", wardenHealth >= 120f && Session.HasFlag(Flags.BossDefeated));
            // Any courtyard guard that followed Sombra here is taken out, so the mechanism can be used.
            foreach (EnemyStateMachine follower in new List<EnemyStateMachine>(CombatTracker.EngagedEnemies))
            {
                follower.GetComponent<Health>().TakeDamage(new DamageInfo(999f, Player.transform.position, true));
            }
            yield return WaitFor("combat over", () => Player.States.Current == PlayerState.Exploration, 6f);
            yield return Use(new Vector3(62f, 0.1f, 42.4f));
            Check("mechanism opens the outer gate", Session.HasFlag(Flags.ExitOpened));
            yield return Go(new Vector3(57f, 0.1f, 42.8f), 0.6f);
            Shot("13_way_out");
            yield return WaitFor("exit reveal ends", () => Player.States.IsFree, 8f);
            yield return Go(new Vector3(57f, 0.1f, 47.5f), 0f);
            yield return WaitFor("Quito scene loaded", () => SceneManager.GetActiveScene().name == GameSession.QuitoScene && Player != null && !Session.IsBusy, 20f);

            // Quito: state carried over, map of the quarter, contact, end screen.
            yield return 0.5f;
            Check("the decision travels to Quito", Session.HasFlag(Flags.PrisonersFreed) && Session.HasFlag(Flags.ReachedQuito));
            Check("arrival is a checkpoint", Session.Checkpoints.Id == "checkpoint.quito_arrival");
            Shot("14_quito_reveal");
            yield return WaitFor("arrival reveal ends", () => Player.States.IsFree, 8f);
            yield return 1f;
            Shot("15_quito_street");
            yield return Tap(Key.M);
            Shot("16_map_quito");
            yield return Tap(Key.M);
            yield return Go(new Vector3(64.6f, 0.1f, 2.6f), 0.5f);
            yield return Tap(Key.E);
            Check("Doña Inés starts her dialogue", DialogueRunner.Instance.IsRunning);
            Shot("17_contact");
            for (int i = 0; i < 12 && DialogueRunner.Instance.IsRunning; i++)
            {
                yield return Tap(Key.Space, 0.2f);
            }
            yield return WaitFor("end screen shown", () => Session.HasFlag(Flags.DemoComplete) && Modal.IsOpen, 5f);
            Shot("18_end_screen");
            Find<EndScreen>("EndScreen").GetComponentInChildren<Button>(true).onClick.Invoke();
            yield return WaitFor("back at the main menu", () => SceneManager.GetActiveScene().name == GameSession.MainMenuScene && !Session.IsBusy, 15f);
            Check("time runs again in the menu", Time.timeScale == 1f && !Modal.IsOpen);
        }

        private static IEnumerator Go(Vector3 position, float settle)
        {
            Player.Movement.Teleport(position);
            yield return settle;
        }

        // Teleports next to an interactable, waits for the prompt and presses E.
        private static IEnumerator Use(Vector3 position)
        {
            yield return Go(position, 0.45f);
            yield return Tap(Key.E);
            yield return 1f;
        }

        private static IEnumerator Tap(Key key, float settle = 0.35f)
        {
            Keys(key);
            yield return 0.1f;
            Keys();
            yield return settle;
        }

        private static IEnumerator Click()
        {
            MouseButtons(true, false);
            yield return 0.08f;
            MouseButtons(false, false);
            yield return 0.08f;
        }

        private static void Keys(params Key[] pressed) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(pressed));

        private static void MouseButtons(bool left, bool right)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left, left).WithButton(MouseButton.Right, right));
        }

        private static Until WaitFor(string what, Func<bool> condition, float timeout) => new Until { what = what, condition = condition, timeout = timeout };

        private static void Check(string what, bool passed)
        {
            checks++;
            if (passed)
            {
                Debug.Log("[SmokeTest] ok   - " + what);
            }
            else
            {
                Failures.Add("FAILED: " + what);
                Debug.LogError("[SmokeTest] FAIL - " + what);
            }
        }

        private static T Find<T>(string objectName) where T : Component
        {
            foreach (T candidate in Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (candidate.name == objectName)
                {
                    return candidate;
                }
            }
            throw new InvalidOperationException($"{typeof(T).Name} '{objectName}' not found in the scene.");
        }

        private static GameObject FindObject(string objectName) => Find<Transform>(objectName).gameObject;

        // Renders the game camera with the HUD into Logs/SmokeTest/<name>.png (works without a Game view).
        private static void Shot(string name)
        {
            Camera camera = Camera.main;
            Canvas canvas = FindObject("UI_Gameplay").GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 0.5f;
            Canvas.ForceUpdateCanvases();
            var target = new RenderTexture(1280, 720, 24);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0f, 0f, 1280f, 720f), 0, 0);
            image.Apply();
            camera.targetTexture = null;
            RenderTexture.active = null;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            string folder = Path.Combine(Application.dataPath, "../Logs/SmokeTest");
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(image);
        }
    }
}
