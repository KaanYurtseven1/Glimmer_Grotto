using System;
using UnityEngine;
using UnityEngine.SceneManagement;

// The only place that loads scenes. Scenes are always loaded by name.
//
// For the UI:
//   MainMenu  -> StartNewGame(), QuitGame()
//   HUD       -> CurrentLevelName
//   Pause     -> PauseController.Resume() or LoadMainMenu()
//   Game Over -> GameOver scene (loaded by GameSession at the last death): TryAgain() or LoadMainMenu()
//   Victory   -> Victory scene (loaded by the Level4 exit): ContinueFromVictory() or LoadMainMenu()
// Game Over and Victory show GameSession.FinalStatistics (see ResultScreen).
public static class SceneFlow {
    public const string MainMenu = "MainMenu";
    public const string Level1 = "Level1";
    public const string Level4 = "Level4";
    public const string Victory = "Victory";
    public const string GameOver = "GameOver";

    static readonly string[] Progression = { Level1, "Level2", "Level3", Level4, Victory };
    static readonly string[] LevelNames = {
        "The Lost Entrance", "The Sunken Ruins", "The Corrupted Depths", "The Heart of Echoes"
    }; // same order as Progression

    // True from a load request until the new scene has loaded. Further requests are ignored.
    public static bool IsLoading { get; private set; }

    public static bool IsLevel(string scene) => LevelName(scene) != null;
    public static string CurrentLevelName => LevelName(SceneManager.GetActiveScene().name);

    // Display name, or null when the scene is not one of Level1-4.
    public static string LevelName(string scene) {
        int index = Array.IndexOf(Progression, scene);
        return index >= 0 && index < LevelNames.Length ? LevelNames[index] : null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Initialize() {
        IsLoading = false;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
        if (mode == LoadSceneMode.Additive) return;
        IsLoading = false;
        AudioListener.pause = false; // see PauseController.Resume
    }

    // ---- New session. All of these start Level1 with fresh session data. ----

    public static void StartNewGame() {
        if (IsLoading || !IsInBuild(Level1)) return;
        if (GameSession.Instance) GameSession.Instance.StartNewSession();
        Load(Level1);
    }

    public static void TryAgain() => StartNewGame();
    public static void ContinueFromVictory() => StartNewGame();

    // ---- Same session ----

    // False while the exit is locked, or when no next scene can be loaded.
    public static bool CanLeaveCurrentLevel() {
        string current = SceneManager.GetActiveScene().name;
        if (LockedExit.IsLocked) return false; // a Gloop is still alive (Level3, Level4)
        if (current == Level4 && !IsFinalExitUnlocked()) return false;
        string next = SceneAfter(current);
        if (next == null) {
            Debug.LogError($"Scene '{current}' has no next scene.");
            return false;
        }
        return next == Victory || IsInBuild(next);
    }

    public static void LoadNextLevel() {
        if (IsLoading || !CanLeaveCurrentLevel()) return;
        string next = SceneAfter(SceneManager.GetActiveScene().name);
        // Before the load, so that the Victory scene shows the finished session.
        if (next == Victory && GameSession.Instance) GameSession.Instance.CaptureFinalStatistics();
        LoadOrStartNewGame(next);
    }

    public static void ReloadCurrentLevel() {
        string current = SceneManager.GetActiveScene().name;
        if (!IsLoading && IsInBuild(current)) Load(current);
    }

    // Called by GameSession after the last death, once FinalStatistics is captured.
    public static void LoadGameOver() {
        if (!IsLoading) LoadOrStartNewGame(GameOver);
    }

    public static void LoadMainMenu() {
        if (!IsLoading) LoadOrStartNewGame(MainMenu);
    }

    public static void QuitGame() {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ---- Helpers ----

    // Luna leaves first; the player follows.
    static bool IsFinalExitUnlocked() {
        GameSession session = GameSession.Instance;
        return session && session.BossDefeated && session.LunaRescued && session.LunaExited;
    }

    static string SceneAfter(string scene) {
        int index = Array.IndexOf(Progression, scene);
        return index >= 0 && index < Progression.Length - 1 ? Progression[index + 1] : null;
    }

    // Safety net for a build without MainMenu, Victory or GameOver: a new game starts instead.
    static void LoadOrStartNewGame(string scene) {
        if (Application.CanStreamedLevelBeLoaded(scene)) { Load(scene); return; }
        Debug.LogWarning($"Scene '{scene}' is not available yet. Starting a new game.");
        StartNewGame();
    }

    static bool IsInBuild(string scene) {
        if (Application.CanStreamedLevelBeLoaded(scene)) return true;
        Debug.LogError($"Scene '{scene}' is missing from Build Settings.");
        return false;
    }

    static void Load(string scene) {
        IsLoading = true;
        PauseController.Resume(); // after IsLoading, so that the player stays locked
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }
}
