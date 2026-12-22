using UnityEngine;

// Activated once per session with E. The Interactable beside it holds the stone ID.
// The Active child contains the cyan animation and light.
[DisallowMultipleComponent]
[RequireComponent(typeof(Interactable))]
public class EchoStone : MonoBehaviour {
    [SerializeField] GameObject dormant;
    [SerializeField] GameObject active;
    [SerializeField] PersistentObject shortcut;
    [SerializeField] AudioClip activationSound;

    Interactable interactable;

    void Awake() {
        interactable = GetComponent<Interactable>();
        interactable.Interacted += Activate;
        if (!shortcut) Debug.LogError($"EchoStone '{name}' has no shortcut.", this);
    }

    void OnDestroy() { interactable.Interacted -= Activate; }

    // The shortcut restores itself.
    void Start() {
        if (GameSession.Instance && GameSession.Instance.IsStoneActivated(interactable.Id)) ShowActive();
    }

    void Activate() {
        // False when the stone is already active or the player is dying.
        if (!shortcut || !GameSession.Instance || !GameSession.Instance.ActivateStone(interactable.Id, shortcut.Id)) return;
        ShowActive();
        shortcut.SetOpen(true);
        PlayActivationSound();
    }

    void ShowActive() {
        if (dormant) dormant.SetActive(false);
        if (active) active.SetActive(true);
        interactable.IsAvailable = false;
    }

    // A 2D source, so the volume does not depend on the camera distance.
    void PlayActivationSound() {
        if (!activationSound) return;
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.PlayOneShot(activationSound);
    }
}
