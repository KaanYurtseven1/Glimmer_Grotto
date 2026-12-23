using Unity.Cinemachine;
using UnityEngine;

// Runs the boss arena; sits on BossArenaTrigger. The fight starts when the player has
// entered the trigger and stands completely inside the arena, past both gates.
// Gates and camera follow the boss events, so every way to start or stop a fight
// is covered. The player's death needs nothing here: the level reload restores the scene.
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class BossArena : MonoBehaviour {
    [SerializeField] GloopKing boss;
    [SerializeField] PersistentObject[] gates; // open in the scene
    [SerializeField] CinemachineCamera arenaCamera; // inactive in the scene
    [SerializeField] Rect safeArea = new Rect(79f, 5.5f, 35f, 14.5f); // clear of both gates
    [SerializeField, Min(0)] float arenaWidth = 36f; // always visible, also on narrow screens

    Collider2D[] player = new Collider2D[0];
    bool playerEntered;
    bool gatesClosed;
    float baseSize;

    void Awake() {
        baseSize = arenaCamera.Lens.OrthographicSize;
        boss.FightStarted += OnFightStarted;
        boss.EncounterReset += OnFightStopped;
        boss.Defeated += OnFightStopped;
    }

    void OnDestroy() {
        if (!boss) return;
        boss.FightStarted -= OnFightStarted;
        boss.EncounterReset -= OnFightStopped;
        boss.Defeated -= OnFightStopped;
    }

    // Only the solid body counts; the feet are a second collider with the same tag.
    static bool IsPlayerBody(Collider2D other) => !other.isTrigger && other.CompareTag("Player");

    void OnTriggerEnter2D(Collider2D other) {
        // From the gate side only, so that walking out after a reset does not start a fight.
        if (!IsPlayerBody(other) || other.bounds.center.x > transform.position.x) return;
        player = other.GetComponents<Collider2D>();
        playerEntered = true;
    }

    void OnTriggerExit2D(Collider2D other) {
        if (IsPlayerBody(other)) playerEntered = false;
    }

    void FixedUpdate() {
        if (boss.IsFighting) CloseGatesWhenSafe();
        else if (playerEntered && boss.State == BossState.Dormant && IsPlayerSafe()) boss.BeginEncounter();
    }

    void Update() {
        if (arenaCamera.gameObject.activeSelf) FitCamera();
    }

    void OnFightStarted() {
        // The fight can also be started from the GloopKing context menu.
        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject) player = playerObject.GetComponents<Collider2D>();
        FitCamera();
        arenaCamera.gameObject.SetActive(true);
        CloseGatesWhenSafe();
    }

    // After a reset the player has to enter the trigger again.
    void OnFightStopped() {
        playerEntered = false;
        arenaCamera.gameObject.SetActive(false);
        SetGatesClosed(false);
    }

    void CloseGatesWhenSafe() {
        if (!gatesClosed && IsPlayerSafe()) SetGatesClosed(true);
    }

    void SetGatesClosed(bool closed) {
        gatesClosed = closed;
        foreach (PersistentObject gate in gates) gate.SetOpen(!closed);
    }

    // Every collider of the player must be inside, not only the center.
    bool IsPlayerSafe() {
        foreach (Collider2D c in player) {
            if (!c || !safeArea.Contains(c.bounds.min) || !safeArea.Contains(c.bounds.max)) return false;
        }
        return player.Length > 0;
    }

    // The scene size fits 16:9 and 16:10. Narrower screens zoom out to keep the full width.
    void FitCamera() {
        Camera view = Camera.main;
        if (!view) return;
        float size = Mathf.Max(baseSize, arenaWidth * 0.5f / view.aspect);
        if (Mathf.Approximately(size, arenaCamera.Lens.OrthographicSize)) return;
        arenaCamera.Lens.OrthographicSize = size;
        if (arenaCamera.TryGetComponent(out CinemachineConfiner2D confiner)) confiner.InvalidateLensCache();
    }
}
