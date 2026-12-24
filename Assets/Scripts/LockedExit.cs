using TMPro;
using UnityEngine;

// Keeps the exit of this level locked while a Gloop is alive (Level3 and Level4); levels
// without this component have a normal exit. SceneFlow asks IsLocked before every exit.
// Only the regular and corrupted Gloops placed in the scene count (EnemyMovement); the boss
// has his own condition in SceneFlow. Nothing is saved: a level load brings the enemies
// back, so it also locks the exit again.
// Sits beside the door, not on it, because the Level4 door is inactive until the rescue.
[DisallowMultipleComponent]
public class LockedExit : MonoBehaviour {
    const float RemainingTime = 2f; // seconds a message stays after a defeat
    const float UnlockedTime = 3f;

    [SerializeField] SpriteRenderer door;
    [SerializeField] GameObject lockVisual;
    [SerializeField] Color lockedTint = new Color(0.42f, 0.32f, 0.55f);
    [SerializeField] Vector2 messageRange = new Vector2(6f, 3f); // distance to the door

    [Header("Message")]
    [SerializeField] GameObject messagePanel; // inactive in the prefab
    [SerializeField] TMP_Text messageText;

    [Header("Sound")]
    [SerializeField] AudioClip unlockSound;
    [SerializeField, Range(0, 1)] float volume = 0.6f;

    static LockedExit current;

    EnemyHealth[] gloops;
    Transform player;
    Color openTint;
    bool wasUsable;
    string notice;
    float noticeEnd;

    // True while a Gloop of the current level is alive.
    public static bool IsLocked => current && current.Remaining > 0;

    public int Required => gloops.Length;

    // Read from the enemies each time, so none can be counted twice. A disabled enemy still counts.
    public int Remaining {
        get {
            int alive = 0;
            foreach (EnemyHealth gloop in gloops) if (gloop && !gloop.IsDead) alive++;
            return alive;
        }
    }

    void Awake() {
        current = this;
        EnemyMovement[] found = FindObjectsByType<EnemyMovement>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        gloops = System.Array.ConvertAll(
            System.Array.FindAll(found, e => e.gameObject.scene == gameObject.scene && e.GetComponent<EnemyHealth>()),
            e => e.GetComponent<EnemyHealth>());
        openTint = door.color;
        messagePanel.SetActive(false);
    }

    void OnDestroy() { if (current == this) current = null; }

    void Start() {
        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject) player = playerObject.transform;
        foreach (EnemyHealth gloop in gloops) gloop.Died += OnGloopDied;
        if (GameSession.Instance) GameSession.Instance.StateChanged += CheckUnlocked;
        wasUsable = SceneFlow.CanLeaveCurrentLevel();
        RefreshDoor();
    }

    void OnDisable() {
        if (GameSession.Instance) GameSession.Instance.StateChanged -= CheckUnlocked;
    }

    void OnGloopDied() {
        RefreshDoor();
        CheckUnlocked();
        if (!wasUsable) Notify($"Gloops remaining: {Remaining}", RemainingTime);
    }

    // Announced once, when the last condition is met. In Level4 that can also be Luna's exit.
    void CheckUnlocked() {
        if (wasUsable || !SceneFlow.CanLeaveCurrentLevel()) return;
        wasUsable = true;
        Notify("Exit unlocked!", UnlockedTime);
        Sfx.Play(unlockSound, volume);
    }

    void RefreshDoor() {
        bool locked = Remaining > 0;
        door.color = locked ? lockedTint : openTint;
        lockVisual.SetActive(locked && door.gameObject.activeInHierarchy);
    }

    void Notify(string text, float duration) {
        notice = text;
        noticeEnd = Time.time + duration;
    }

    void LateUpdate() {
        RefreshDoor(); // the Level4 door appears later
        string text = CurrentMessage();
        if (text != null) messageText.text = text;
        if (messagePanel.activeSelf != (text != null)) messagePanel.SetActive(text != null);
    }

    string CurrentMessage() {
        if (PlayerInteractor.IsBlocked || DialogueManager.IsRunning) return null; // pause, death, exit
        if (IsPlayerAtDoor() && Remaining > 0)
            return $"Defeat all Gloops to unlock the exit.\nGloops remaining: {Remaining}";
        return Time.time < noticeEnd ? notice : null;
    }

    bool IsPlayerAtDoor() {
        if (!player || !door.gameObject.activeInHierarchy) return false;
        Vector2 distance = player.position - door.transform.position;
        return Mathf.Abs(distance.x) <= messageRange.x && Mathf.Abs(distance.y) <= messageRange.y;
    }
}
