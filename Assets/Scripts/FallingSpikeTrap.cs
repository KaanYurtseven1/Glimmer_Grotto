using System.Collections;
using UnityEngine;

// Drops ceiling spikes one after another when the player enters the trigger.
// Runs once per scene load; the level reload after a death arms it again.
// Everything uses scaled time, so a pause freezes the whole sequence.
[DisallowMultipleComponent]
public class FallingSpikeTrap : MonoBehaviour {
    [SerializeField] Collider2D playerTrigger;
    [SerializeField] FallingSpike[] spikes; // in the order of release

    [Header("Balancing")]
    [SerializeField, Min(0)] float warningDuration = 0.5f; // seconds before the first spike
    [SerializeField, Min(0)] float releaseInterval = 0.35f; // seconds between two spikes
    [SerializeField, Min(0.1f)] float fallingSpeed = 9f; // units per second

    [Header("Sounds")]
    [SerializeField] AudioClip warningSound;
    [SerializeField, Range(0, 1)] float warningVolume = 0.35f;

    int playerLayer;
    bool wasTriggered, wasCancelled;

    void Awake() { playerLayer = LayerMask.GetMask("Player"); }

    // The trigger is a separate object, so its contacts are read here instead of in OnTriggerEnter2D.
    void FixedUpdate() {
        if (wasTriggered || IsPlayerLeaving || !playerTrigger.IsTouchingLayers(playerLayer)) return;
        wasTriggered = true;
        StartCoroutine(DropSpikes());
    }

    void Update() {
        if (wasTriggered && !wasCancelled && IsPlayerLeaving) Cancel();
    }

    // IsTransitioning covers both the player's death and an exit.
    static bool IsPlayerLeaving => SceneFlow.IsLoading || (GameSession.Instance && GameSession.Instance.IsTransitioning);

    IEnumerator DropSpikes() {
        foreach (FallingSpike spike in spikes) spike.Warn();
        Sfx.Play(warningSound, warningVolume);
        yield return new WaitForSeconds(warningDuration);
        for (int i = 0; i < spikes.Length; i++) {
            if (i > 0) yield return new WaitForSeconds(releaseInterval);
            spikes[i].Release(fallingSpeed);
        }
    }

    // No further spike falls, and those already falling are harmless.
    void Cancel() {
        wasCancelled = true;
        StopAllCoroutines();
        foreach (FallingSpike spike in spikes) spike.Disarm();
    }
}
