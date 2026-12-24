using System;
using System.Collections;
using UnityEngine;

// Health and damage for every enemy, including the boss.
// Boss: maxHealth 12, destroyOnDeath off; GloopKing sets IsVulnerable and
// listens to HealthChanged and Died.
[DisallowMultipleComponent]
public class EnemyHealth : MonoBehaviour {
    const float FlashTime = 0.1f;
    static readonly Color FlashColor = new Color(1f, 0.35f, 0.35f);

    [SerializeField, Min(1)] int maxHealth = 1;
    [SerializeField] bool destroyOnDeath = true;
    [SerializeField] Material flashMaterial; // optional; replaces the red tint (boss: white)

    [Header("Sounds")]
    [SerializeField] AudioClip hitSound;
    [SerializeField] AudioClip deathSound; // replaces the hit sound on the last hit
    [SerializeField, Range(0, 1)] float hitVolume = 0.3f;
    [SerializeField, Range(0, 1)] float deathVolume = 0.45f;

    SpriteRenderer sprite;
    Color baseColor;
    Material baseMaterial;
    Coroutine flash;

    public int MaxHealth => maxHealth;
    public int Health { get; private set; }
    public bool IsDead => Health <= 0;
    public bool IsVulnerable { get; set; } = true;

    public event Action<int, int> HealthChanged; // current, max
    public event Action Died;

    void Awake() {
        Health = maxHealth;
        sprite = GetComponentInChildren<SpriteRenderer>();
        if (!sprite) return;
        baseColor = sprite.color;
        baseMaterial = sprite.sharedMaterial;
    }

    // For restarting a boss fight. A dead enemy is not revived.
    public void RestoreFullHealth() {
        if (IsDead) return;
        Health = maxHealth;
        HealthChanged?.Invoke(Health, maxHealth);
    }

    // Returns true if the hit did damage. A dead enemy cannot be hit again,
    // so each death is registered once.
    public bool TakeDamage(int amount) {
        if (amount <= 0 || IsDead || !IsVulnerable) return false;
        Health = Mathf.Max(0, Health - amount);
        Flash();
        if (IsDead) Sfx.Play(deathSound, deathVolume); else Sfx.Play(hitSound, hitVolume);
        HealthChanged?.Invoke(Health, maxHealth);
        if (IsDead) Die();
        return true;
    }

    void Die() {
        if (GameSession.Instance) GameSession.Instance.RegisterEnemyDefeated();
        Died?.Invoke();
        if (!destroyOnDeath) return;
        // Harmless at once; the object stays only for the length of the flash.
        if (TryGetComponent(out EnemyMovement movement)) movement.enabled = false;
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
        if (TryGetComponent(out Rigidbody2D body)) body.linearVelocity = Vector2.zero;
        Destroy(gameObject, FlashTime);
    }

    void Flash() {
        if (!sprite || !isActiveAndEnabled) return;
        if (flash != null) StopCoroutine(flash);
        flash = StartCoroutine(FlashRoutine());
    }

    IEnumerator FlashRoutine() {
        if (flashMaterial) sprite.sharedMaterial = flashMaterial;
        else sprite.color = FlashColor;
        yield return new WaitForSeconds(FlashTime);
        if (flashMaterial) sprite.sharedMaterial = baseMaterial;
        else sprite.color = baseColor;
        flash = null;
    }
}
