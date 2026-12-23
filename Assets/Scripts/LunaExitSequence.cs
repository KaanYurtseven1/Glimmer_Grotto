using UnityEngine;

// Luna's walk from the opened prison to the final exit; sits on Luna in Level4.
// RescueController starts it after the rescue dialogue, and again after a level reload if she
// had not left yet. She has no collider, so she cannot touch triggers, coins or enemies.
// GameSession remembers that she has left; only then does the exit let the player out.
[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer), typeof(Animator))]
public class LunaExitSequence : MonoBehaviour {
    static readonly int WalkingParameter = Animator.StringToHash("isWalking");

    [SerializeField] Transform exitDoor;
    [SerializeField, Min(0.1f)] float walkSpeed = 1.5f; // units per second
    [SerializeField, Min(0)] float fadeTime = 0.3f;     // in the doorway, after the walk

    SpriteRenderer sprite;
    Animator animator;
    float fadeLeft;

    public bool IsWalking { get; private set; }

    void Awake() {
        sprite = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
    }

    // Safe to call more than once: a running walk is not restarted, and Luna stays away once she has left.
    public void Begin() {
        if (GameSession.Instance && GameSession.Instance.LunaExited) {
            gameObject.SetActive(false);
            return;
        }
        if (IsWalking) return;
        IsWalking = true;
        fadeLeft = fadeTime;
        sprite.flipX = exitDoor.position.x < transform.position.x; // the sprites face right
        animator.SetBool(WalkingParameter, true);
    }

    // Uses scaled time like the Animator, so a pause stops both. The floor to the door is flat.
    void Update() {
        if (!IsWalking) return;
        Vector3 position = transform.position;
        if (position.x != exitDoor.position.x) {
            position.x = Mathf.MoveTowards(position.x, exitDoor.position.x, walkSpeed * Time.deltaTime);
            transform.position = position;
            return;
        }
        fadeLeft -= Time.deltaTime;
        if (fadeLeft > 0f) {
            Color color = sprite.color;
            color.a = fadeLeft / fadeTime;
            sprite.color = color;
            return;
        }
        IsWalking = false;
        if (GameSession.Instance) GameSession.Instance.RegisterLunaExited();
        gameObject.SetActive(false);
    }
}
