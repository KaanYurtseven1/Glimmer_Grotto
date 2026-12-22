using UnityEngine;

// An object with a closed and an open state, such as a gate or a bridge.
// Whole child objects are switched, so visuals and colliders always agree.
// With an ID it is a shortcut that GameSession remembers; without one it is
// controlled only through SetOpen (Level4 gates).
[DisallowMultipleComponent]
public class PersistentObject : MonoBehaviour {
    [SerializeField] string id;
    [SerializeField] GameObject closed;
    [SerializeField] GameObject open;

    public string Id => id;

    void Start() {
        if (string.IsNullOrWhiteSpace(id)) return;
        if (GameSession.Instance && GameSession.Instance.IsShortcutOpen(id)) SetOpen(true);
    }

    public void SetOpen(bool isOpen) {
        if (closed) closed.SetActive(!isOpen);
        if (open) open.SetActive(isOpen);
    }
}
