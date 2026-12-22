using UnityEngine;

public class CoinPickup : MonoBehaviour {
    [SerializeField] AudioClip coinPickupSound;

    string id;
    bool wasCollected;

    // The object name is the persistent ID, so renaming a coin changes its ID.
    void Awake() { id = gameObject.scene.name + "/" + gameObject.name; }

    void Start() {
        if (!GameSession.Instance || !GameSession.Instance.IsCoinCollected(id)) return;
        wasCollected = true; // Destroy only takes effect at the end of the frame
        Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other) {
        if (wasCollected || !other.CompareTag("Player")) return;
        if (GameSession.Instance && !GameSession.Instance.TryCollectCoin(id)) return;
        wasCollected = true;
        if (coinPickupSound) AudioSource.PlayClipAtPoint(coinPickupSound, transform.position);
        Destroy(gameObject);
    }
}
