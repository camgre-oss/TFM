using OurLiberty.Core;
using UnityEngine;
using UnityEngine.UI;

namespace OurLiberty.UI
{
    // Escape: Continue, Options, Restart from checkpoint, Back to main menu.
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private InputReader input;
        [SerializeField] private GameObject root;
        [SerializeField] private GameObject mainPage;
        [SerializeField] private OptionsMenu options;
        [SerializeField] private Button continueButton;
        [SerializeField] private Button optionsButton;
        [SerializeField] private Button restartButton;
        [SerializeField] private Button mainMenuButton;

        private bool isOpen;

        private void Awake()
        {
            continueButton.onClick.AddListener(Close);
            optionsButton.onClick.AddListener(() => ShowOptions(true));
            restartButton.onClick.AddListener(() => Leave(GameSession.Instance.RestartFromCheckpoint));
            mainMenuButton.onClick.AddListener(() => Leave(GameSession.Instance.ReturnToMenu));
            options.OnClosed += () => ShowOptions(false);
            UiSounds.Attach(this);
            root.SetActive(false);
        }

        private void OnEnable()
        {
            input.OnPause += Open;
            input.OnMenuCancel += Back;
        }

        private void OnDisable()
        {
            input.OnPause -= Open;
            input.OnMenuCancel -= Back;
        }

        private void Open()
        {
            if (Modal.TryOpen(input))
            {
                isOpen = true;
                root.SetActive(true);
                ShowOptions(false);
            }
        }

        private void Back()
        {
            if (!isOpen)
            {
                return;
            }
            if (options.gameObject.activeSelf)
            {
                options.Back();
            }
            else
            {
                Close();
            }
        }

        private void Close()
        {
            isOpen = false;
            root.SetActive(false);
            Modal.Close(input);
        }

        private void ShowOptions(bool isShown)
        {
            mainPage.SetActive(!isShown);
            options.gameObject.SetActive(isShown);
            if (!isShown)
            {
                continueButton.Select();
            }
        }

        private void Leave(System.Action destination)
        {
            isOpen = false;
            Modal.Reset();
            destination();
        }
    }
}
