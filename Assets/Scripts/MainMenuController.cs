using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Drives the MainMenu scene. Sits on MainMenuCanvas; all references are serialized in the scene.
//   PLAY -> SceneFlow.StartNewGame() (fresh session, Level1)
//   HOW TO PLAY -> help panel, BACK or Escape -> home
//   QUIT -> SceneFlow.QuitGame()
// No GameSession values are read here: the session may not exist yet.
[DisallowMultipleComponent]
public class MainMenuController : MonoBehaviour {
    [SerializeField] GameObject homePanel;
    [SerializeField] GameObject howToPlayPanel;
    [SerializeField] Button playButton;
    [SerializeField] Button howToPlayButton;
    [SerializeField] Button quitButton;
    [SerializeField] Button backButton;
    [SerializeField] InputSystemUIInputModule inputModule;
    [SerializeField] UISounds sounds;

    GameObject homeSelection;
    bool leaving;

    bool IsHelpOpen => howToPlayPanel && howToPlayPanel.activeSelf;

    void Awake() => sounds.Watch(playButton, howToPlayButton, quitButton, backButton);

    void OnEnable() {
        playButton.onClick.AddListener(Play);
        howToPlayButton.onClick.AddListener(OpenHowToPlay);
        quitButton.onClick.AddListener(Quit);
        backButton.onClick.AddListener(CloseHowToPlay);
        InputAction cancel = CancelAction;
        if (cancel != null) cancel.performed += OnCancel;
        leaving = false;
        ShowHome(playButton.gameObject);
    }

    void OnDisable() {
        playButton.onClick.RemoveListener(Play);
        howToPlayButton.onClick.RemoveListener(OpenHowToPlay);
        quitButton.onClick.RemoveListener(Quit);
        backButton.onClick.RemoveListener(CloseHowToPlay);
        InputAction cancel = CancelAction;
        if (cancel != null) cancel.performed -= OnCancel;
    }

    InputAction CancelAction => inputModule && inputModule.cancel != null ? inputModule.cancel.action : null;

    // Keeps a button selected for keyboard navigation, also after a click on the background.
    void Update() {
        EventSystem events = EventSystem.current;
        if (!events || leaving) return;
        GameObject selected = events.currentSelectedGameObject;
        if (selected && selected.activeInHierarchy) {
            if (!IsHelpOpen) homeSelection = selected;
            return;
        }
        Select(IsHelpOpen ? backButton.gameObject : HomeDefault);
    }

    GameObject HomeDefault => homeSelection && homeSelection.activeInHierarchy ? homeSelection : playButton.gameObject;

    void Play() {
        if (leaving || IsHelpOpen || SceneFlow.IsLoading) return;
        leaving = true;
        sounds.Click();
        SceneFlow.StartNewGame();
        if (!SceneFlow.IsLoading) leaving = false; // Level1 missing from Build Settings; error already logged
    }

    void Quit() {
        if (leaving || IsHelpOpen) return;
        sounds.Click();
        SceneFlow.QuitGame();
    }

    void OpenHowToPlay() {
        if (leaving || IsHelpOpen) return;
        sounds.Click();
        homePanel.SetActive(false);
        howToPlayPanel.SetActive(true);
        Select(backButton.gameObject);
    }

    void CloseHowToPlay() {
        if (!IsHelpOpen) return;
        sounds.Back();
        ShowHome(howToPlayButton.gameObject);
    }

    void OnCancel(InputAction.CallbackContext context) {
        if (IsHelpOpen && !leaving) CloseHowToPlay();
    }

    void ShowHome(GameObject selection) {
        howToPlayPanel.SetActive(false);
        homePanel.SetActive(true);
        Select(selection);
    }

    static void Select(GameObject target) {
        EventSystem events = EventSystem.current;
        if (!events || !target) return;
        events.SetSelectedGameObject(null);
        events.SetSelectedGameObject(target);
    }
}
