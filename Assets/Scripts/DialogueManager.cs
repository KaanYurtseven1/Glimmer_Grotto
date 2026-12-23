using System;
using UnityEngine;

// Runs one dialogue at a time; one per level, in the Dialogue prefab.
// While IsRunning is true, PlayerMovement and EnemyMovement stand still and every E press
// comes here. They read IsRunning instead of being switched, so no lock can be left behind.
//
// For the UI: subscribe to DialogueStarted, LineShown and DialogueEnded in OnEnable.
// A Continue button calls Advance(). The current line can also be read at any time.
[DisallowMultipleComponent]
public class DialogueManager : MonoBehaviour {
    PlayerInteractor player;
    Action onCompleted;

    public static DialogueManager Instance { get; private set; }
    public static bool IsRunning => Instance && Instance.Current;

    public DialogueData Current { get; private set; } // null when no dialogue is running
    public int LineIndex { get; private set; }
    public DialogueLine CurrentLine => Current ? Current.Lines[LineIndex] : null;

    public event Action<DialogueData> DialogueStarted;
    public event Action<DialogueLine, int, int> LineShown;   // line, index from 0, line count
    public event Action<DialogueData, bool> DialogueEnded;   // false = interrupted

    void Awake() { Instance = this; }
    void OnDisable() => Interrupt();
    void OnDestroy() { if (Instance == this) Instance = null; }

    // Death and level exits end the dialogue. A pause does not.
    void Update() {
        if (!Current) return;
        GameSession session = GameSession.Instance;
        if (!player || !player.isActiveAndEnabled || SceneFlow.IsLoading || (session && session.IsTransitioning)) Interrupt();
    }

    // False if the dialogue cannot start now, e.g. because another one is running.
    // completed is called only after the last line, never after an interruption.
    // The caller decides whether a dialogue that was already viewed may play again.
    public bool TryStart(DialogueData dialogue, Action completed = null) {
        if (Current || !isActiveAndEnabled || PlayerInteractor.IsBlocked) return false;
        if (!dialogue || string.IsNullOrWhiteSpace(dialogue.Id) || dialogue.Lines == null || dialogue.Lines.Count == 0) {
            Debug.LogError("A dialogue is missing, or has no ID or no lines.", dialogue ? dialogue : this);
            return false;
        }
        if (LineShown == null) {
            Debug.LogError("No dialogue panel is listening, so the dialogue could not be read.", this);
            return false;
        }
        GameObject playerObject = GameObject.FindWithTag("Player");
        if (!playerObject || !playerObject.TryGetComponent(out player)) return false;

        Current = dialogue;
        LineIndex = 0;
        onCompleted = completed;
        player.CaptureInput(Advance);
        DialogueStarted?.Invoke(dialogue);
        ShowLine();
        return true;
    }

    // Shows the next line, or completes the dialogue after the last one.
    public void Advance() {
        if (!Current || PlayerInteractor.IsBlocked) return;
        if (LineIndex + 1 < Current.Lines.Count) {
            LineIndex++;
            ShowLine();
        }
        else End(true);
    }

    // Ends the dialogue without completing it, so it can be played again.
    public void Interrupt() {
        if (Current) End(false);
    }

    void ShowLine() => LineShown?.Invoke(CurrentLine, LineIndex, Current.Lines.Count);

    // Everything is released before the listeners run.
    void End(bool completed) {
        DialogueData dialogue = Current;
        Action callback = onCompleted;
        Current = null;
        onCompleted = null;
        if (player) player.ReleaseInput();
        if (completed && GameSession.Instance) GameSession.Instance.MarkDialogueViewed(dialogue.Id);
        DialogueEnded?.Invoke(dialogue, completed);
        if (completed) callback?.Invoke();
    }
}
