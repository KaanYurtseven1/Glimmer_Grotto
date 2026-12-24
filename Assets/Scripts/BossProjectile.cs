using UnityEngine;

// A moving boss attack: a Corrupted Spit orb or a Royal Slam shockwave.
// It is a trigger on the Hazards layer, so PlayerMovement handles the hit and one
// contact costs one life. Hazards do not collide with stars, enemies or the ground,
// so walls are found with a cast. GloopKing removes all of these when a fight stops.
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(Animator))]
public class BossProjectile : MonoBehaviour {
    [SerializeField, Min(0.1f)] float maxDistance = 22f;
    [SerializeField, Min(0.01f)] float wallCheckRadius = 0.3f;
    [SerializeField] RuntimeAnimatorController burst; // optional, played on a wall
    [SerializeField, Min(0)] float burstTime = 0.6f;
    [SerializeField] SpriteRenderer halo; // optional, keeps a dark sprite readable; hidden on a wall
    [SerializeField, Min(0)] float loopEnd; // restart the clip here (0..1); 0 = play it normally

    static readonly RaycastHit2D[] hits = new RaycastHit2D[1];

    Rigidbody2D body;
    Collider2D hitbox;
    Animator animator;
    ContactFilter2D solid;
    Vector2 velocity;
    float distance;
    bool flying;

    void Awake() {
        body = GetComponent<Rigidbody2D>();
        hitbox = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();
        hitbox.enabled = false; // harmless until launched
        solid.SetLayerMask(LayerMask.GetMask("Ground"));
        solid.useTriggers = false; // patrol volumes are triggers on the Ground layer
    }

    public void Launch(Vector2 launchVelocity) {
        velocity = launchVelocity;
        body.linearVelocity = velocity;
        hitbox.enabled = true;
        flying = true;
    }

    void Update() {
        if (!flying || loopEnd <= 0) return;
        AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
        if (state.normalizedTime >= loopEnd) animator.Play(state.shortNameHash, 0, 0f);
    }

    void FixedUpdate() {
        if (!flying) return;
        float step = velocity.magnitude * Time.fixedDeltaTime;
        distance += step;
        if (distance >= maxDistance ||
            Physics2D.CircleCast(hitbox.bounds.center, wallCheckRadius, velocity, solid, hits, step) > 0) Finish();
    }

    void Finish() {
        flying = false;
        hitbox.enabled = false;
        body.linearVelocity = Vector2.zero;
        if (!burst) { Destroy(gameObject); return; }
        if (halo) halo.enabled = false;
        animator.runtimeAnimatorController = burst;
        Destroy(gameObject, burstTime);
    }
}
