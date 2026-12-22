using System;
using UnityEngine;

// Higher values win when several zones overlap.
public enum InteractionPriority {
    Dialogue = 0, // generic dialogue zones never hide an actionable object
    Other = 10,
    LunaNote = 20,
    EchoStone = 30,
    LunaRescue = 40
}

// Marks an object the player can use with E. The trigger collider is its range.
// Must be on the Interactables layer, on the same object as the collider.
//
// Feature scripts (Echo Stone, Luna, note, dialogue) sit beside it: subscribe to
// Interacted, and set IsAvailable to false when the object can no longer be used.
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class Interactable : MonoBehaviour {
    [SerializeField] string id;
    [SerializeField] InteractionPriority priority = InteractionPriority.Other;
    [SerializeField] bool isAvailable = true;
    [SerializeField] GameObject prompt; // optional, shown while this is the selected target

    Collider2D zone;

    public string Id => id;
    public InteractionPriority Priority => priority;
    public Vector2 Position => zone.bounds.center;
    public Vector2 Top => new Vector2(zone.bounds.center.x, zone.bounds.max.y); // the prompt is shown above it
    public bool CanInteract => isAvailable && isActiveAndEnabled;
    public bool IsAvailable { get => isAvailable; set => isAvailable = value; }

    public event Action Interacted;

    void Awake() {
        zone = GetComponent<Collider2D>();
        SetPromptVisible(false);
        if (string.IsNullOrWhiteSpace(id)) Debug.LogError($"Interactable '{name}' has no ID.", this);
    }

    // Both methods are called by PlayerInteractor only.
    public void Interact() => Interacted?.Invoke();
    public void SetPromptVisible(bool visible) { if (prompt) prompt.SetActive(visible); }
}
