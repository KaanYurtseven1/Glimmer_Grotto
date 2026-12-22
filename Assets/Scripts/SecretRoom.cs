using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

// Discovers a secret room when the player enters its trigger, once per session.
// The concealment is a separate visual without a collider; it only follows the
// discovery state and never causes a discovery.
[DisallowMultipleComponent]
[RequireComponent(typeof(Collider2D))]
public class SecretRoom : MonoBehaviour {
    const float FadeDuration = 0.6f;

    [SerializeField] string secretId; // persistent and unique; never derived from the object name
    [SerializeField] string displayName;
    [SerializeField] GameObject concealment;
    [SerializeField] AudioClip discoverySound;

    void Awake() {
        if (string.IsNullOrWhiteSpace(secretId)) Debug.LogError($"SecretRoom '{name}' has no ID.", this);
    }

    void Start() {
        GameSession session = GameSession.Instance;
        if (concealment && session && session.IsSecretDiscovered(secretId)) concealment.SetActive(false);
    }

    void OnTriggerEnter2D(Collider2D other) {
        if (!other.CompareTag("Player")) return;
        // False for the player's second collider, a repeated visit, or a dying player.
        if (!GameSession.Instance || !GameSession.Instance.TryDiscoverSecret(secretId, displayName)) return;
        PlayDiscoverySound();
        if (concealment) StartCoroutine(FadeConcealment());
    }

    // A 2D source, so the volume does not depend on the camera distance.
    void PlayDiscoverySound() {
        if (!discoverySound) return;
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.PlayOneShot(discoverySound);
    }

    IEnumerator FadeConcealment() {
        Tilemap[] tilemaps = concealment.GetComponentsInChildren<Tilemap>();
        SpriteRenderer[] sprites = concealment.GetComponentsInChildren<SpriteRenderer>();
        for (float left = FadeDuration; left > 0f; left -= Time.deltaTime) {
            float alpha = left / FadeDuration;
            foreach (Tilemap map in tilemaps) map.color = WithAlpha(map.color, alpha);
            foreach (SpriteRenderer sprite in sprites) sprite.color = WithAlpha(sprite.color, alpha);
            yield return null;
        }
        concealment.SetActive(false);
    }

    static Color WithAlpha(Color color, float alpha) {
        color.a = alpha;
        return color;
    }
}
