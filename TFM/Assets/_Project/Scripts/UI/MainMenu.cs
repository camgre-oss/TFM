using OurLiberty.Core;
using UnityEngine;
using UnityEngine.UI;

namespace OurLiberty.UI
{
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private GameObject mainPage;
        [SerializeField] private OptionsMenu options;
        [SerializeField] private Button playButton;
        [SerializeField] private Button optionsButton;
        [SerializeField] private Button quitButton;

        private void Awake()
        {
            playButton.onClick.AddListener(() => GameSession.Instance.NewGame());
            optionsButton.onClick.AddListener(() => ShowOptions(true));
            quitButton.onClick.AddListener(Quit);
            options.OnClosed += () => ShowOptions(false);
            UiSounds.Attach(this);
        }

        private void Start()
        {
            Modal.Reset();
            input.EnableMenu();
            ShowOptions(false);
        }

        private void OnEnable() => input.OnMenuCancel += Back;
        private void OnDisable() => input.OnMenuCancel -= Back;

        private void Back()
        {
            if (options.gameObject.activeSelf)
            {
                options.Back();
            }
        }

        private void ShowOptions(bool isShown)
        {
            mainPage.SetActive(!isShown);
            options.gameObject.SetActive(isShown);
            if (!isShown)
            {
                playButton.Select();
            }
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
