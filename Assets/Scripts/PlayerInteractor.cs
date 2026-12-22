using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Selects one Interactable in range, shows its prompt and uses it when E is pressed.
//
// For the UI:       read Current and subscribe to CurrentChanged (null = hide the prompt).
// For the dialogue: CaptureInput(Advance) sends every E press to the dialogue and hides
//                   the prompt until ReleaseInput().
[RequireComponent(typeof(CapsuleCollider2D))]
public class PlayerInteractor : MonoBehaviour {
    const float Cooldown = 0.25f; // unscaled seconds between two presses that do something

    readonly List<Collider2D> overlaps = new List<Collider2D>();
    CapsuleCollider2D body;
    ContactFilter2D filter;
    Action captured;
    float nextPressTime;

    public Interactable Current { get; private set; }
    public event Action<Interactable> CurrentChanged;

    public static bool IsBlocked {
        get {
            if (PauseController.BlocksInput || Time.timeScale <= 0f) return true;
            GameSession session = GameSession.Instance;
            return session && (session.IsPlayerDying || session.IsTransitioning);
        }
    }

    void Awake() {
        body = GetComponent<CapsuleCollider2D>();
        filter.useTriggers = true;
        filter.SetLayerMask(LayerMask.GetMask("Interactables"));
    }

    void Update() => Select(FindTarget());
    void OnDisable() => Select(null);

    // Sent by PlayerInput once per key press.
    void OnInteract(InputValue value) {
        if (!isActiveAndEnabled || !value.isPressed || IsBlocked || Time.unscaledTime < nextPressTime) return;

        if (captured != null) {
            nextPressTime = Time.unscaledTime + Cooldown;
            captured();
            return;
        }

        Select(FindTarget()); // the selection from the last frame may be out of date
        if (!Current) return;
        nextPressTime = Time.unscaledTime + Cooldown;
        Current.Interact();
    }

    public void CaptureInput(Action onPress) {
        captured = onPress;
        nextPressTime = Time.unscaledTime + Cooldown; // a press meant for something else must not skip the first line
        Select(null);
    }

    public void ReleaseInput() => captured = null;

    // Overlaps are queried instead of tracked, so disabled or destroyed objects cannot stay selected.
    Interactable FindTarget() {
        if (IsBlocked || captured != null) return null;

        Interactable best = null;
        float bestDistance = 0f;
        Vector2 center = body.bounds.center;
        body.OverlapCollider(filter, overlaps);
        foreach (Collider2D other in overlaps) {
            if (!other.TryGetComponent(out Interactable candidate) || !candidate.CanInteract) continue;
            float distance = (candidate.Position - center).sqrMagnitude;
            if (best && !IsBetter(candidate, distance, best, bestDistance)) continue;
            best = candidate;
            bestDistance = distance;
        }
        return best;
    }

    // Priority, then distance, then ID, so the result never depends on the physics order.
    static bool IsBetter(Interactable a, float distanceA, Interactable b, float distanceB) {
        if (a.Priority != b.Priority) return a.Priority > b.Priority;
        if (distanceA != distanceB) return distanceA < distanceB;
        return string.CompareOrdinal(a.Id, b.Id) < 0;
    }

    void Select(Interactable next) {
        // A destroyed target equals null in Unity, but its listeners still need the change.
        if (ReferenceEquals(next, Current)) return;
        if (Current) Current.SetPromptVisible(false);
        Current = next;
        if (next) next.SetPromptVisible(true);
        CurrentChanged?.Invoke(next);
    }
}
