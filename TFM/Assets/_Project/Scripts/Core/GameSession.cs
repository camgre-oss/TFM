using System;
using System.Collections;
using OurLiberty.Combat;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace OurLiberty.Core
{
    // Persistent owner of the world state, the last checkpoint and scene changes.
    // It bootstraps itself before the first scene, so any scene can be played directly from the editor.
    [DefaultExecutionOrder(-1000)]
    public class GameSession : MonoBehaviour
    {
        public const string MainMenuScene = "MainMenu";
        public const string PrisonScene = "Demo_PenalGarciaMoreno";
        public const string QuitoScene = "Demo_QuitoColonial";

        private static readonly LocalizedText DefeatCaption = new LocalizedText("You have fallen", "Has caído");

        private CanvasGroup fade;
        private TextMeshProUGUI caption;
        private Vector3? pendingSpawn;

        public static GameSession Instance { get; private set; }

        public WorldState State { get; private set; } = new WorldState();
        public CheckpointManager Checkpoints { get; } = new CheckpointManager();
        public bool IsBusy { get; private set; }

        public event Action<string> OnFlagRaised;
        public event Action OnInventoryChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            var sessionObject = new GameObject(nameof(GameSession));
            DontDestroyOnLoad(sessionObject);
            Instance = sessionObject.AddComponent<GameSession>();
        }

        private void Awake()
        {
            BuildFadeOverlay();
            HitstopManager.Reset();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update() => HitstopManager.Tick();

        public bool HasFlag(string flag) => !string.IsNullOrEmpty(flag) && State.flags.Contains(flag);

        public void RaiseFlag(string flag)
        {
            if (string.IsNullOrEmpty(flag) || State.flags.Contains(flag))
            {
                return;
            }
            State.flags.Add(flag);
            OnFlagRaised?.Invoke(flag);
        }

        public bool HasItem(string itemId) => State.items.Contains(itemId);

        public void AddItem(string itemId)
        {
            if (!State.items.Contains(itemId))
            {
                State.items.Add(itemId);
                OnInventoryChanged?.Invoke();
            }
        }

        public void RemoveItem(string itemId)
        {
            if (State.items.Remove(itemId))
            {
                OnInventoryChanged?.Invoke();
            }
        }

        public void AddBandages(int amount)
        {
            State.bandages = Mathf.Max(0, State.bandages + amount);
            OnInventoryChanged?.Invoke();
        }

        // The id is stored as a flag before the snapshot, so walking back through an older
        // checkpoint after a respawn never overwrites a newer one.
        public void SaveCheckpoint(string id, Vector3 position)
        {
            if (HasFlag(id))
            {
                return;
            }
            RaiseFlag(id);
            Checkpoints.Save(id, SceneManager.GetActiveScene().name, position, State);
        }

        public bool TryTakePendingSpawn(out Vector3 position)
        {
            position = pendingSpawn.GetValueOrDefault();
            bool hasSpawn = pendingSpawn.HasValue;
            pendingSpawn = null;
            return hasSpawn;
        }

        public void NewGame()
        {
            State = new WorldState();
            Checkpoints.Clear();
            LoadScene(PrisonScene);
        }

        public void ReturnToMenu()
        {
            Checkpoints.Clear();
            LoadScene(MainMenuScene);
        }

        public void LoadScene(string sceneName)
        {
            if (!IsBusy)
            {
                StartCoroutine(LoadRoutine(sceneName));
            }
        }

        public void RestartFromCheckpoint()
        {
            if (!IsBusy)
            {
                StartCoroutine(LoadRoutine(RestoreCheckpoint()));
            }
        }

        public void PlayerDefeated()
        {
            if (!IsBusy)
            {
                StartCoroutine(DefeatRoutine());
            }
        }

        private string RestoreCheckpoint()
        {
            if (!Checkpoints.HasCheckpoint)
            {
                State = new WorldState();
                return SceneManager.GetActiveScene().name;
            }
            State = Checkpoints.RestoreState();
            pendingSpawn = Checkpoints.Position;
            return Checkpoints.SceneName;
        }

        private IEnumerator DefeatRoutine()
        {
            IsBusy = true;
            yield return new WaitForSecondsRealtime(1.2f);
            caption.text = DefeatCaption.Value;
            yield return Fade(1f, 0.8f);
            yield return new WaitForSecondsRealtime(1f);
            IsBusy = false;
            yield return LoadRoutine(RestoreCheckpoint());
        }

        private IEnumerator LoadRoutine(string sceneName)
        {
            IsBusy = true;
            yield return Fade(1f, 0.45f);
            HitstopManager.Reset();
            AsyncOperation loading = SceneManager.LoadSceneAsync(sceneName);
            while (!loading.isDone)
            {
                yield return null;
            }
            yield return null;
            caption.text = string.Empty;
            yield return Fade(0f, 0.6f);
            IsBusy = false;
        }

        private IEnumerator Fade(float target, float duration)
        {
            float start = fade.alpha;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                fade.alpha = Mathf.Lerp(start, target, elapsed / duration);
                yield return null;
            }
            fade.alpha = target;
        }

        // Built in code because no scene owns the session object.
        private void BuildFadeOverlay()
        {
            var canvasObject = new GameObject("FadeOverlay", typeof(Canvas), typeof(CanvasGroup));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            fade = canvasObject.GetComponent<CanvasGroup>();
            fade.alpha = 0f;
            fade.blocksRaycasts = false;

            var background = new GameObject("Background", typeof(Image)).GetComponent<Image>();
            background.color = new Color(0.05f, 0.04f, 0.03f);
            Stretch(background.rectTransform, canvasObject.transform);

            caption = new GameObject("Caption", typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            caption.alignment = TextAlignmentOptions.Center;
            caption.fontSize = 54f;
            caption.color = new Color(0.91f, 0.86f, 0.75f);
            caption.text = string.Empty;
            Stretch(caption.rectTransform, canvasObject.transform);
        }

        private static void Stretch(RectTransform rect, Transform parent)
        {
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
