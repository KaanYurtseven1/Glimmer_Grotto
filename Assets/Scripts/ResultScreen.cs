using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Drives the Victory and GameOver scenes. Sits on the scene's Canvas; references are serialized.
//   Victory:  CONTINUE -> SceneFlow.ContinueFromVictory(), MAIN MENU -> SceneFlow.LoadMainMenu()
//   GameOver: TRY AGAIN -> SceneFlow.TryAgain(),           MAIN MENU -> SceneFlow.LoadMainMenu()
// Values come only from GameSession.FinalStatistics, the snapshot taken when the session ended.
// Without a matching snapshot (scene started directly in the Editor) the placeholders stay.
[DisallowMultipleComponent]
public class ResultScreen : MonoBehaviour {
    public enum Kind { Victory, GameOver }

    [SerializeField] Kind kind;
    [SerializeField] Button primaryButton;   // CONTINUE or TRY AGAIN
    [SerializeField] Button mainMenuButton;

    [Header("Both screens")]
    [SerializeField] TMP_Text coinsText;
    [SerializeField] TMP_Text livesText;

    [Header("Victory only")]
    [SerializeField] TMP_Text secretsText;
    [SerializeField] TMP_Text memoriesText;
    [SerializeField] TMP_Text enemiesText;
    [SerializeField] TMP_Text deathsText;
    [SerializeField] TMP_Text playTimeText;

    [Header("Audio")]
    [SerializeField] UISounds sounds;
    [SerializeField] AudioClip entrySound; // Victory jingle or Game Over sound
    [SerializeField, Range(0, 1)] float entryVolume = 0.7f;

    bool leaving;

    public Kind ScreenKind => kind;
    public bool ShowsStatistics { get; private set; }

    void Awake() {
        // Nothing from the level may survive into this screen.
        PauseController.Resume();
        Time.timeScale = 1f;
        Show(GameSession.FinalStatistics);
        sounds.Watch(primaryButton, mainMenuButton);
    }

    // Once per scene load.
    void Start() => Sfx.Play(entrySound, entryVolume);

    void OnEnable() {
        primaryButton.onClick.AddListener(Primary);
        mainMenuButton.onClick.AddListener(MainMenu);
        leaving = false;
        Select(primaryButton.gameObject);
    }

    void OnDisable() {
        primaryButton.onClick.RemoveListener(Primary);
        mainMenuButton.onClick.RemoveListener(MainMenu);
    }

    // Keeps a button selected for keyboard navigation.
    void Update() {
        EventSystem events = EventSystem.current;
        if (!events || leaving) return;
        GameObject selected = events.currentSelectedGameObject;
        if (!selected || !selected.activeInHierarchy) Select(primaryButton.gameObject);
    }

    void Primary() {
        if (!Begin()) return;
        if (kind == Kind.Victory) SceneFlow.ContinueFromVictory(); else SceneFlow.TryAgain();
        End();
    }

    void MainMenu() {
        if (!Begin()) return;
        SceneFlow.LoadMainMenu();
        End();
    }

    bool Begin() {
        if (leaving || SceneFlow.IsLoading) return false;
        leaving = true;
        sounds.Click();
        return true;
    }

    void End() {
        if (!SceneFlow.IsLoading) leaving = false; // the load was refused; the error is already logged
    }

    // A Victory snapshot has the boss defeated and Luna rescued; a Game Over snapshot has no lives.
    bool Matches(SessionStatistics stats) {
        if (stats == null) return false;
        return kind == Kind.Victory ? stats.BossDefeated && stats.LunaRescued : stats.Lives == 0;
    }

    void Show(SessionStatistics stats) {
        ShowsStatistics = Matches(stats);
        if (!ShowsStatistics) return;
        Set(coinsText, $"{stats.TotalCoins} / {GameSession.CoinsInGame}");
        Set(livesText, stats.Lives.ToString());
        if (kind != Kind.Victory) return;
        Set(secretsText, $"{stats.SecretsFound} / {GameSession.TotalSecrets}");
        Set(memoriesText, $"{stats.MemoriesActivated} / {GameSession.TotalMemories}");
        Set(enemiesText, stats.EnemiesDefeated.ToString());
        Set(deathsText, stats.Deaths.ToString());
        Set(playTimeText, FormatPlayTime(stats.PlayTime));
    }

    // MM:SS under an hour (e.g. 07:05, like the --:-- placeholder), H:MM:SS from one hour (1:02:09).
    public static string FormatPlayTime(float seconds) {
        int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
        int h = total / 3600, m = total / 60 % 60, s = total % 60;
        return h > 0 ? $"{h}:{m:00}:{s:00}" : $"{m:00}:{s:00}";
    }

    static void Set(TMP_Text field, string value) {
        if (field) field.text = value;
    }

    static void Select(GameObject target) {
        EventSystem events = EventSystem.current;
        if (!events || !target) return;
        events.SetSelectedGameObject(null);
        events.SetSelectedGameObject(target);
    }
}
