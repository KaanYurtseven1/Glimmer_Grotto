using UnityEngine;

// Plays a dialogue once per session.
//   With an Interactable assigned: when the player uses it with E.
//   Without one: when the player walks into the trigger collider.
[DisallowMultipleComponent]
public class DialogueTrigger : MonoBehaviour {
    [SerializeField] DialogueData dialogue;
    [SerializeField] Interactable interactable;    // empty = starts by itself
    [SerializeField] bool onlyBeforeBossDefeat;

    PlayerMovement visitor; // has entered and waits for the dialogue

    bool IsFinished {
        get {
            GameSession session = GameSession.Instance;
            return session && (session.HasViewedDialogue(dialogue.Id) || (onlyBeforeBossDefeat && session.BossDefeated));
        }
    }

    void Awake() {
        if (!dialogue) {
            Debug.LogError($"DialogueTrigger '{name}' has no dialogue.", this);
            enabled = false;
        }
        else if (interactable) interactable.Interacted += Play;
    }

    void OnDestroy() {
        if (interactable) interactable.Interacted -= Play;
    }

    void Start() {
        if (IsFinished) Finish();
    }

    void OnTriggerEnter2D(Collider2D other) {
        if (enabled && !interactable && other.CompareTag("Player")) visitor = other.GetComponentInParent<PlayerMovement>();
    }

    // Starts on solid ground only: the controls are locked during a dialogue, and a player
    // stopped in the air could drop into a hazard. Jumping across the zone only delays it.
    void Update() {
        if (!visitor || !visitor.IsGrounded) return;
        if (IsFinished) Finish();
        else Play();
    }

    void Play() {
        if (DialogueManager.Instance && DialogueManager.Instance.TryStart(dialogue, Finish)) visitor = null;
    }

    void Finish() {
        enabled = false;
        if (interactable) interactable.IsAvailable = false;
    }
}
