using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Single owner of all session data. Runs before other scripts so that they can
// read Instance and restored state in Start.
[DefaultExecutionOrder(-100)]
public class GameSession : MonoBehaviour {
    public const int CoinsPerExtraLife = 10;
    public const int CoinsInGame = 80; // Level1-4: 15 + 20 + 20 + 25
    public const int TotalSecrets = 4;
    public const int TotalMemories = 3;

    [SerializeField] int playerLives = 3; // starting lives; the current value is Lives
    [SerializeField] float deathDelay = 1f;

    // A new session replaces this whole object, so no value can miss a reset.
    class SessionState {
        public int lives, deaths, enemiesDefeated;
        public float playTime;
        public bool bossDefeated, lunaRescued, lunaExited;
        public readonly HashSet<string> coins = new HashSet<string>();
        public readonly HashSet<string> secrets = new HashSet<string>();
        public readonly HashSet<string> stones = new HashSet<string>();
        public readonly HashSet<string> shortcuts = new HashSet<string>();
        public readonly HashSet<string> dialogues = new HashSet<string>();
    }

    SessionState state;
    Coroutine restart;
    bool isInLevel;

    public static GameSession Instance { get; private set; }

    // The values of the last finished session, for the Game Over and Victory screens.
    // Set at the last death and at the final exit; a reset or scene load does not change it.
    // Null until a session has ended.
    public static SessionStatistics FinalStatistics { get; private set; }

    public bool IsTransitioning { get; private set; }
    public bool IsPlayerDying { get; private set; }

    public int Lives => state.lives;
    public int TotalCoins => state.coins.Count;
    public int CoinsTowardNextLife => TotalCoins % CoinsPerExtraLife;
    public int SecretsFound => state.secrets.Count;
    public int MemoriesActivated => state.stones.Count;
    public int Deaths => state.deaths;
    public int EnemiesDefeated => state.enemiesDefeated;
    public float PlayTime => state.playTime;
    public bool BossDefeated => state.bossDefeated;
    public bool LunaRescued => state.lunaRescued;
    public bool LunaExited => state.lunaExited; // she has walked out through the final exit

    public event Action StateChanged;
    public event Action GameOver;
    public event Action ExtraLifeAwarded;
    public event Action<string> SecretDiscovered; // room display name
    public event Action<string> MemoryActivated;  // stone ID

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Initialize() => FinalStatistics = null;

    void Awake() {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        state = NewState();
        isInLevel = SceneFlow.IsLevel(gameObject.scene.name); // before DontDestroyOnLoad changes the scene
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy() {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Instance = null;
    }

    void Update() {
        // A duplicate can still exist until the end of its first frame.
        if (Instance == this && IsTimeCounted) state.playTime += Time.deltaTime;
    }

    // Active play in Level1-4, dialogues included. Not: pause, death, level exit, menus, end screens.
    bool IsTimeCounted => isInLevel && !IsTransitioning && !PauseController.IsPaused && !SceneFlow.IsLoading;

    void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
        if (mode == LoadSceneMode.Additive) return;
        CancelRestart();
        isInLevel = SceneFlow.IsLevel(scene.name);
        IsTransitioning = false;
        IsPlayerDying = false;
    }

    // ---- Session lifecycle ----

    SessionState NewState() => new SessionState { lives = playerLives };

    // Resets all session data. Called by SceneFlow, which then loads Level1;
    // the transition flags clear when that scene has loaded.
    public void StartNewSession() {
        CancelRestart();
        state = NewState();
        StateChanged?.Invoke();
    }

    // Called when a session ends, before anything can reset it.
    public void CaptureFinalStatistics() => FinalStatistics = new SessionStatistics(this);

    // The transition ends when the next scene has loaded.
    public bool BeginExit() {
        if (IsTransitioning) return false;
        IsTransitioning = true;
        return true;
    }

    public void ProcessPlayerDeath() {
        if (IsTransitioning || SceneFlow.IsLoading) return;
        IsTransitioning = true;
        IsPlayerDying = true;
        state.deaths++;
        restart = StartCoroutine(RestartAfterDelay());
    }

    IEnumerator RestartAfterDelay() {
        yield return new WaitForSecondsRealtime(deathDelay);
        restart = null;
        if (SceneFlow.IsLoading) yield break; // the player already left, e.g. to the main menu
        if (state.lives > 1) TakeLife(); else EndSession();
    }

    void CancelRestart() {
        if (restart == null) return;
        StopCoroutine(restart);
        restart = null;
    }

    void TakeLife() {
        state.lives--;
        StateChanged?.Invoke();
        SceneFlow.ReloadCurrentLevel();
    }

    void EndSession() {
        state.lives = 0;
        CaptureFinalStatistics();
        StateChanged?.Invoke();
        GameOver?.Invoke();
        SceneFlow.LoadGameOver(); // the session is reset only by TRY AGAIN or the next new game
    }

    // ---- Progress. Each Try method returns true only the first time. ----

    public bool IsCoinCollected(string id) => state.coins.Contains(id);
    public bool IsSecretDiscovered(string id) => state.secrets.Contains(id);
    public bool IsStoneActivated(string id) => state.stones.Contains(id);
    public bool IsShortcutOpen(string id) => state.shortcuts.Contains(id);
    public bool HasViewedDialogue(string id) => state.dialogues.Contains(id);

    public bool TryCollectCoin(string id) {
        if (IsPlayerDying || !IsValidId(id) || !state.coins.Add(id)) return false;
        bool extraLife = CoinsTowardNextLife == 0;
        if (extraLife) state.lives++;
        StateChanged?.Invoke();
        if (extraLife) ExtraLifeAwarded?.Invoke();
        return true;
    }

    public bool TryDiscoverSecret(string id, string displayName) {
        if (IsPlayerDying || !IsValidId(id) || !state.secrets.Add(id)) return false;
        StateChanged?.Invoke();
        SecretDiscovered?.Invoke(displayName);
        return true;
    }

    // Records the stone and its shortcut together so that they cannot disagree.
    public bool ActivateStone(string stoneId, string shortcutId) {
        if (IsPlayerDying || !IsValidId(stoneId) || !IsValidId(shortcutId) || !state.stones.Add(stoneId)) return false;
        state.shortcuts.Add(shortcutId);
        StateChanged?.Invoke();
        MemoryActivated?.Invoke(stoneId);
        return true;
    }

    public void MarkDialogueViewed(string id) {
        if (IsValidId(id)) state.dialogues.Add(id);
    }

    public void RegisterEnemyDefeated() {
        state.enemiesDefeated++;
        StateChanged?.Invoke();
    }

    public void RegisterBossDefeated() {
        if (state.bossDefeated) return;
        state.bossDefeated = true;
        StateChanged?.Invoke();
    }

    // Luna can be rescued only after the boss is defeated.
    public bool TryRescueLuna() {
        if (!state.bossDefeated || state.lunaRescued) return false;
        state.lunaRescued = true;
        StateChanged?.Invoke();
        return true;
    }

    // Called by LunaExitSequence when Luna has left through the door.
    public void RegisterLunaExited() {
        if (!state.lunaRescued || state.lunaExited) return;
        state.lunaExited = true;
        StateChanged?.Invoke();
    }

    bool IsValidId(string id) {
        if (!string.IsNullOrWhiteSpace(id)) return true;
        Debug.LogError("GameSession received an empty ID.", this);
        return false;
    }
}
