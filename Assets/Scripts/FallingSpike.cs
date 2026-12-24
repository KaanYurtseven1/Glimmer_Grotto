using UnityEngine;

// One spike of a FallingSpikeTrap: still, shaking as a warning, then falling.
// Its body is not simulated until the release, so it can only hurt while it falls.
// The Hazards layer touches nothing but the player, so the ground is found with a cast.
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(Collider2D))]
public class FallingSpike : MonoBehaviour {
    const float MaxFall = 30f; // removes a spike that finds no ground

    [SerializeField] Color warningColor = new Color(1f, 0.35f, 0.35f);
    [SerializeField, Min(0)] float shakeDistance = 0.05f;
    [SerializeField, Min(0)] float shakesPerSecond = 14f;
    [SerializeField] AudioClip impactSound;
    [SerializeField, Range(0, 1)] float impactVolume = 0.15f;

    static readonly RaycastHit2D[] hits = new RaycastHit2D[1];

    SpriteRenderer sprite;
    Rigidbody2D body;
    Collider2D hitbox;
    ContactFilter2D ground;
    Vector3 restPosition;
    Color restColor;
    float shakeTime, speed, fallen;
    bool isWarning, isFalling;

    void Awake() {
        sprite = GetComponent<SpriteRenderer>();
        body = GetComponent<Rigidbody2D>();
        hitbox = GetComponent<Collider2D>();
        body.simulated = false;
        restPosition = transform.localPosition;
        restColor = sprite.color;
        ground.SetLayerMask(LayerMask.GetMask("Ground"));
        ground.useTriggers = false; // patrol volumes are triggers on the Ground layer
    }

    public void Warn() {
        isWarning = true;
        sprite.color = warningColor;
    }

    public void Release(float fallingSpeed) {
        StopWarning();
        isFalling = true;
        speed = fallingSpeed;
        body.simulated = true;
        body.linearVelocity = Vector2.down * speed;
    }

    // A waiting spike stays on the ceiling; a falling one finishes its fall without hurting.
    public void Disarm() {
        StopWarning();
        hitbox.enabled = false;
    }

    void StopWarning() {
        if (!isWarning) return;
        isWarning = false;
        transform.localPosition = restPosition;
        sprite.color = restColor;
    }

    void Update() {
        if (!isWarning) return;
        shakeTime += Time.deltaTime; // zero during a pause
        float offset = Mathf.Sin(shakeTime * shakesPerSecond * 2f * Mathf.PI) * shakeDistance;
        transform.localPosition = restPosition + Vector3.right * offset;
    }

    void FixedUpdate() {
        if (!isFalling) return;
        // The tip is at the center of the sprite, so the cast starts there and covers one step.
        float step = speed * Time.fixedDeltaTime;
        fallen += step;
        if (Physics2D.Raycast(body.position, Vector2.down, ground, hits, step) > 0) {
            Sfx.Play(impactSound, impactVolume);
            gameObject.SetActive(false);
        } else if (fallen >= MaxFall) gameObject.SetActive(false);
    }

    // Reported by the physics step itself, so a slow frame cannot miss the hit.
    // PlayerMovement ignores every call after the first.
    void OnTriggerEnter2D(Collider2D other) {
        if (isFalling && other.TryGetComponent(out PlayerMovement player)) player.Die();
    }
}
