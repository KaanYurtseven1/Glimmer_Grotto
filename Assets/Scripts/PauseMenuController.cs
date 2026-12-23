using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Shows the pause menu and its confirmation in Level1-4. Sits on its own active scene-root object;
// the PauseMenu and ConfirmationPanel instances are separate scene-root canvases referenced here.
//   PauseChanged(true/false) -> show/hide. RESUME -> PauseController.Resume().
//   RESTART GAME -> confirm -> SceneFlow.StartNewGame(). MAIN MENU -> confirm -> SceneFlow.LoadMainMenu().
// Escape is handled only by PauseController (Player map); while a confirmation is open it closes the
// confirmation instead of resuming. The UI Cancel action is not used, so Escape never acts twice.
[DisallowMultipleComponent]
public class PauseMenuController : MonoBehaviour {
    enum PendingAction { None, RestartGame, MainMenu }

    [SerializeField] GameObject pauseMenu;
    [SerializeField] Button resumeButton;
    [SerializeField] Button restartButton;
    [SerializeField] Button mainMenuButton;
    [SerializeField] GameObject confirmationPanel;
    [SerializeField] TMP_Text confirmationTitle;
    [SerializeField] TMP_Text confirmationMessage;
    [SerializeField] Button confirmButton;
    [SerializeField] Button cancelButton;
    [SerializeField] UISounds sounds;

    PendingAction pending;
    GameObject returnSelection;
    bool actionTaken; // a confirmed action is loading a scene; ignore every further input

    bool IsConfirming => pending != PendingAction.None;

    void Awake() => sounds.Watch(resumeButton, restartButton, mainMenuButton, confirmButton, cancelButton);

    void OnEnable() {
        resumeButton.onClick.AddListener(OnResume);
        restartButton.onClick.AddListener(OnRestart);
        mainMenuButton.onClick.AddListener(OnMainMenu);
        confirmButton.onClick.AddListener(OnConfirm);
        cancelButton.onClick.AddListener(OnCancel);
        PauseController.PauseChanged += OnPauseChanged;
        PauseController.EscapeOverride = HandleEscape;
        actionTaken = false;
        OnPauseChanged(PauseController.IsPaused);
    }

    void OnDisable() {
        resumeButton.onClick.RemoveListener(OnResume);
        restartButton.onClick.RemoveListener(OnRestart);
        mainMenuButton.onClick.RemoveListener(OnMainMenu);
        confirmButton.onClick.RemoveListener(OnConfirm);
        cancelButton.onClick.RemoveListener(OnCancel);
        PauseController.PauseChanged -= OnPauseChanged;
        if (PauseController.EscapeOverride == (System.Func<bool>)HandleEscape) PauseController.EscapeOverride = null;
        CloseConfirmation();
    }

    void OnPauseChanged(bool paused) {
        CloseConfirmation();
        returnSelection = null;
        if (paused) actionTaken = false;
        pauseMenu.SetActive(paused);
        if (paused) Select(resumeButton.gameObject);
        else if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
    }

    // Keeps keyboard selection inside the front-most panel, also after a click on the dimmer.
    void Update() {
        if (!PauseController.IsPaused || actionTaken) return;
        EventSystem events = EventSystem.current;
        if (!events) return;
        GameObject selected = events.currentSelectedGameObject;
        if (IsConfirming) {
            if (selected != confirmButton.gameObject && selected != cancelButton.gameObject) Select(cancelButton.gameObject);
        } else if (selected != resumeButton.gameObject && selected != restartButton.gameObject && selected != mainMenuButton.gameObject) {
            Select(returnSelection ? returnSelection : resumeButton.gameObject);
        }
    }

    bool CanUsePauseButtons => PauseController.IsPaused && !IsConfirming && !actionTaken;

    void OnResume() {
        if (!CanUsePauseButtons) return;
        sounds.Click();
        PauseController.Resume();
    }

    void OnRestart() => OpenConfirmation(PendingAction.RestartGame, restartButton);
    void OnMainMenu() => OpenConfirmation(PendingAction.MainMenu, mainMenuButton);

    void OpenConfirmation(PendingAction action, Button source) {
        if (!CanUsePauseButtons) return;
        sounds.Click();
        pending = action;
        returnSelection = source.gameObject;
        if (action == PendingAction.RestartGame) {
            confirmationTitle.text = "RESTART THE GAME?";
            confirmationMessage.text = "Restart from Level 1?\nYour current journey will be lost.";
        } else {
            confirmationTitle.text = "LEAVE THIS JOURNEY?";
            confirmationMessage.text = "Return to the main menu?\nYour current journey will be lost.";
        }
        confirmationPanel.SetActive(true);
        Select(cancelButton.gameObject); // the safe choice is selected first
    }

    void OnConfirm() {
        if (!IsConfirming || actionTaken || !PauseController.IsPaused) return;
        PendingAction action = pending;
        actionTaken = true;
        sounds.Click();
        pending = PendingAction.None;
        // Both calls end the pause themselves (SceneFlow.Load), which hides this menu.
        if (action == PendingAction.RestartGame) SceneFlow.StartNewGame();
        else SceneFlow.LoadMainMenu();
        if (!SceneFlow.IsLoading) { // nothing loads (scene missing; error already logged)
            actionTaken = false;
            CloseConfirmation();
            if (PauseController.IsPaused) Select(returnSelection ? returnSelection : resumeButton.gameObject);
        }
    }

    void OnCancel() {
        if (!IsConfirming || actionTaken) return;
        sounds.Back();
        CloseConfirmation();
        Select(returnSelection ? returnSelection : resumeButton.gameObject);
    }

    // Called by PauseController when Escape is pressed during a pause. True = Escape was used here.
    bool HandleEscape() {
        if (actionTaken) return true;
        if (!IsConfirming) return false;
        OnCancel();
        return true;
    }

    void CloseConfirmation() {
        pending = PendingAction.None;
        if (confirmationPanel) confirmationPanel.SetActive(false);
    }

    static void Select(GameObject target) {
        EventSystem events = EventSystem.current;
        if (!events || !target) return;
        events.SetSelectedGameObject(null);
        events.SetSelectedGameObject(target);
    }
}
