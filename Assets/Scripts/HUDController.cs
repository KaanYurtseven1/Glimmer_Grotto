using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Shows the session and boss values on the GameplayHUD canvas; sits on its root.
// It only reads: every event leads to a complete refresh from the current state, so the
// order of the events does not matter and no old value can stay on the screen.
// The HUD is new in every level; GameSession is not, so OnDisable must unsubscribe.
// Runs after the default scripts, so DialogueManager and GloopKing are ready in OnEnable.
[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
public class HUDController : MonoBehaviour {
    [Header("Gameplay")]
    [SerializeField] CanvasGroup gameplayGroup;
    [SerializeField] TMP_Text livesText;
    [SerializeField] TMP_Text coinsText;
    [SerializeField] TMP_Text extraLifeText;
    [SerializeField] RectTransform extraLifeFill; // the bars are resized with anchorMax.x
    [SerializeField] TMP_Text levelNameText;
    [SerializeField] TMP_Text secretsText;
    [SerializeField] TMP_Text memoriesText;

    [Header("Boss")]
    [SerializeField] GameObject bossGroup; // inactive in the prefab
    [SerializeField] TMP_Text bossPhaseText;
    [SerializeField] TMP_Text bossHealthText;
    [SerializeField] Image bossHealthFill;

    GameSession session;
    DialogueManager dialogue;
    GloopKing boss; // only in Level4

    void OnEnable() {
        session = GameSession.Instance;
        dialogue = DialogueManager.Instance;
        boss = FindFirstObjectByType<GloopKing>();
        if (session) session.StateChanged += RefreshSession;
        if (dialogue) {
            dialogue.DialogueStarted += OnDialogueStarted;
            dialogue.DialogueEnded += OnDialogueEnded;
        }
        if (boss) {
            // StateChanged also covers a defeat, a reset, and the player's death or exit.
            boss.FightStarted += RefreshBoss;
            boss.StateChanged += OnBossStateChanged;
            boss.HealthChanged += OnBossHealthChanged;
            boss.PhaseChanged += OnBossPhaseChanged;
        }
        // The scene of this object, because the active scene can still be the previous one here.
        levelNameText.text = SceneFlow.LevelName(gameObject.scene.name) ?? "";
        RefreshSession();
        RefreshVisibility();
    }

    void OnDisable() {
        if (session) session.StateChanged -= RefreshSession;
        if (dialogue) {
            dialogue.DialogueStarted -= OnDialogueStarted;
            dialogue.DialogueEnded -= OnDialogueEnded;
        }
        if (boss) {
            boss.FightStarted -= RefreshBoss;
            boss.StateChanged -= OnBossStateChanged;
            boss.HealthChanged -= OnBossHealthChanged;
            boss.PhaseChanged -= OnBossPhaseChanged;
        }
    }

    void OnDialogueStarted(DialogueData data) => RefreshVisibility();
    void OnDialogueEnded(DialogueData data, bool completed) => RefreshVisibility();
    void OnBossStateChanged(BossState state) => RefreshBoss();
    void OnBossHealthChanged(int current, int max) => RefreshBoss();
    void OnBossPhaseChanged(int phase) => RefreshBoss();

    // The whole HUD is hidden during a dialogue; the panel needs the place of the boss bar.
    bool IsDialogueOpen => dialogue && dialogue.Current;

    void RefreshVisibility() {
        gameplayGroup.alpha = IsDialogueOpen ? 0f : 1f;
        RefreshBoss();
    }

    void RefreshSession() {
        if (!session) return;
        livesText.text = session.Lives.ToString();
        coinsText.text = $"{session.TotalCoins} / {GameSession.CoinsInGame}";
        extraLifeText.text = $"{session.CoinsTowardNextLife} / {GameSession.CoinsPerExtraLife}";
        SetFill(extraLifeFill, session.CoinsTowardNextLife / (float)GameSession.CoinsPerExtraLife);
        secretsText.text = $"{session.SecretsFound} / {GameSession.TotalSecrets}";
        memoriesText.text = $"{session.MemoriesActivated} / {GameSession.TotalMemories}";
    }

    void RefreshBoss() {
        bool isVisible = boss && boss.IsFighting && !IsDialogueOpen;
        bossGroup.SetActive(isVisible);
        if (!isVisible) return;
        bossPhaseText.text = boss.Phase == 1 ? "Phase I" : "Phase II";
        bossHealthText.text = $"{boss.Health} / {boss.MaxHealth}";
        SetFill(bossHealthFill.rectTransform, boss.Health / (float)boss.MaxHealth);
        bossHealthFill.enabled = boss.Health > 0; // the insets would give an empty bar a negative width
    }

    static void SetFill(RectTransform fill, float amount) => fill.anchorMax = new Vector2(amount, fill.anchorMax.y);
}
