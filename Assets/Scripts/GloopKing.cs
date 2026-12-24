using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum BossState { Dormant, Idle, Telegraph, Attack, Vulnerable, Defeated }
public enum BossAttack { RoyalSlam, CorruptedSpit }

// Final boss. EnemyHealth owns the hit points and damage; this script decides
// when the boss can be hurt, runs the fight cycle and reports it to the HUD:
//   Idle -> Telegraph -> Attack -> Vulnerable -> Idle ...
// The boss stays Dormant until BossArena calls BeginEncounter.
// Touching it hurts only during an encounter.
[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyHealth), typeof(Animator), typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class GloopKing : MonoBehaviour {
    static readonly int IdleClip = Animator.StringToHash("Idle");
    static readonly int MoveClip = Animator.StringToHash("Move");
    static readonly int AttackClip = Animator.StringToHash("Attack");

    [SerializeField, Min(0)] int phaseTwoHealth = 6;

    [Header("Seconds")]
    [SerializeField, Min(0)] float phaseOneInterval = 3f; // Idle time before each telegraph
    [SerializeField, Min(0)] float phaseTwoInterval = 2f;
    [SerializeField, Min(0)] float slamTelegraph = 0.8f;
    [SerializeField, Min(0)] float spitTelegraph = 0.6f;
    [SerializeField, Min(0)] float vulnerableTime = 2f;
    [SerializeField, Min(0)] float attackTime = 0.75f; // length of the attack clip
    [SerializeField, Min(0)] float defeatFadeTime = 1f;
    [SerializeField, Min(0)] float hitMoment = 0.375f; // splash frame of the attack clip: landing and first orb

    [Header("Royal Slam")]
    [SerializeField] LineRenderer slamWarning;   // marks the impact area during the telegraph
    [SerializeField] GameObject slamImpact;      // damages for slamDamageTime, then only visual
    [SerializeField] BossProjectile shockwave;
    [SerializeField, Min(0)] float slamHalfWidth = 3f;
    [SerializeField, Min(0)] float slamJumpHeight = 2f;
    [SerializeField, Min(0)] float slamJumpStart = 0.125f; // the clip stretches upwards here
    [SerializeField, Min(0)] float slamDamageTime = 0.3f;
    [SerializeField, Min(0)] float slamEffectTime = 0.7f;
    [SerializeField, Min(0)] float shockwaveSpeed = 9f;
    [SerializeField, Min(0)] float shockwaveHeight = 0.42f; // sprite center above the floor

    [Header("Corrupted Spit")]
    [SerializeField] BossProjectile orb;
    [SerializeField] Vector2 mouth = new Vector2(1.8f, 1.6f); // from the feet, x toward the player
    [SerializeField, Min(1)] int phaseOneOrbs = 2;
    [SerializeField, Min(1)] int phaseTwoOrbs = 3;
    [SerializeField, Min(0)] float orbInterval = 0.35f;
    [SerializeField, Min(0)] float phaseOneOrbSpeed = 7f;
    [SerializeField, Min(0)] float phaseTwoOrbSpeed = 9f;
    [SerializeField, Min(0)] float platformHeight = 2.5f; // a player standing this high is safe from the slam

    [Header("Feedback")]
    [SerializeField] BossAura aura;
    [SerializeField] AudioClip jumpSound;
    [SerializeField] AudioClip slamSound;
    [SerializeField] AudioClip spitSound;
    [SerializeField] AudioClip vulnerableSound;
    [SerializeField, Range(0, 1)] float volume = 0.6f;

    EnemyHealth health;
    Animator animator;
    Rigidbody2D body;
    Collider2D hitbox;
    SpriteRenderer sprite;
    Vector2 startPosition;
    int currentClip;
    AudioSource audioSource;
    Rigidbody2D player;
    LineRenderer warning;
    BossProjectile chargedOrb;
    // Everything the attacks have spawned: warnings, damage areas, orbs, shockwaves.
    readonly List<GameObject> spawned = new List<GameObject>();

    public BossState State { get; private set; } = BossState.Dormant;
    public BossAttack CurrentAttack { get; private set; }
    public int Phase { get; private set; } = 1;
    public bool IsFighting { get; private set; }
    public int Health => health.Health;
    public int MaxHealth => health.MaxHealth;

    public event Action FightStarted;
    public event Action<int, int> HealthChanged; // current, max
    public event Action<int> PhaseChanged;       // raised once, with 2
    public event Action<BossState> StateChanged;
    public event Action EncounterReset;
    public event Action Defeated;

    void Awake() {
        health = GetComponent<EnemyHealth>();
        animator = GetComponent<Animator>();
        body = GetComponent<Rigidbody2D>();
        hitbox = GetComponent<Collider2D>();
        hitbox.enabled = false; // dormant
        sprite = GetComponent<SpriteRenderer>();
        startPosition = body.position;
        currentClip = IdleClip; // default state of the controller
        health.IsVulnerable = false;
        health.HealthChanged += OnHealthChanged;
        health.Died += OnDied;
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.volume = volume;
        if (aura) Instantiate(aura, transform);
    }

    void OnDestroy() {
        health.HealthChanged -= OnHealthChanged;
        health.Died -= OnDied;
        ClearAttacks();
    }

    void Start() {
        // Already defeated in this session, and the level was loaded again.
        if (!GameSession.Instance || !GameSession.Instance.BossDefeated) return;
        SetState(BossState.Defeated);
        if (sprite) sprite.enabled = false;
    }

    void Update() {
        // The level reloads after the player's death; until then nobody can win.
        // The fight also ends when the player leaves the level.
        if (IsFighting && IsPlayerLeaving) {
            StopFight();
            SetState(BossState.Idle);
        }
    }

    // IsTransitioning covers both the player's death and an exit.
    static bool IsPlayerLeaving => SceneFlow.IsLoading || (GameSession.Instance && GameSession.Instance.IsTransitioning);

    // ---- Encounter ----

    [ContextMenu("Begin Encounter (Play Mode)")]
    public void BeginEncounter() {
        if (!Application.isPlaying || State != BossState.Dormant || IsPlayerLeaving) return;
        GameObject playerObject = GameObject.FindWithTag("Player");
        player = playerObject ? playerObject.GetComponent<Rigidbody2D>() : null;
        IsFighting = true;
        FightStarted?.Invoke();
        HealthChanged?.Invoke(Health, MaxHealth);
        StartCoroutine(Fight());
    }

    // Back to Dormant with full health. A defeated boss stays defeated.
    [ContextMenu("Reset Encounter (Play Mode)")]
    public void ResetEncounter() {
        if (!Application.isPlaying || State == BossState.Defeated) return;
        StopFight();
        Phase = 1;
        CurrentAttack = BossAttack.RoyalSlam;
        SetState(BossState.Dormant);
        health.RestoreFullHealth();
        EncounterReset?.Invoke();
    }

    IEnumerator Fight() {
        CurrentAttack = BossAttack.RoyalSlam;
        while (true) {
            SetState(BossState.Idle);
            yield return new WaitForSeconds(Phase == 1 ? phaseOneInterval : phaseTwoInterval);
            // Attacks alternate, but a slam cannot reach a player on a side platform.
            if (CurrentAttack == BossAttack.RoyalSlam && IsPlayerOnPlatform()) CurrentAttack = BossAttack.CorruptedSpit;
            SetState(BossState.Telegraph);
            yield return CurrentAttack == BossAttack.RoyalSlam ? TelegraphSlam() : TelegraphSpit();
            SetState(BossState.Attack);
            yield return CurrentAttack == BossAttack.RoyalSlam ? RoyalSlam() : CorruptedSpit();
            SetState(BossState.Vulnerable);
            Play(vulnerableSound);
            yield return new WaitForSeconds(vulnerableTime);
            CurrentAttack = CurrentAttack == BossAttack.RoyalSlam ? BossAttack.CorruptedSpit : BossAttack.RoyalSlam;
        }
    }

    void StopFight() {
        IsFighting = false;
        StopAllCoroutines();
        ClearAttacks();
        audioSource.Stop();
        body.linearVelocity = Vector2.zero;
        body.position = startPosition; // the slam may have been stopped in the air
    }

    // ---- Royal Slam: jump and land; the landing hurts nearby and sends a shockwave both ways ----

    // The warning strip covers exactly the area that the landing will hurt.
    IEnumerator TelegraphSlam() {
        warning = Spawn(slamWarning, startPosition);
        Color color = warning.startColor;
        for (float t = 0; t < slamTelegraph; t += Time.deltaTime) {
            // Blinks faster toward the landing.
            float progress = t / slamTelegraph;
            color.a = Mathf.Lerp(0.25f, 0.75f, Mathf.PingPong(progress * progress * 8f, 1f));
            warning.startColor = warning.endColor = color;
            yield return null;
        }
        color.a = 0.75f;
        warning.startColor = warning.endColor = color;
    }

    IEnumerator RoyalSlam() {
        Play(jumpSound);
        float t = 0;
        for (; t < hitMoment; t += Time.deltaTime) {
            float jump = Mathf.InverseLerp(slamJumpStart, hitMoment, t);
            body.position = startPosition + Vector2.up * (4f * slamJumpHeight * jump * (1f - jump));
            yield return null;
        }
        body.position = startPosition;
        Destroy(warning.gameObject);
        Play(slamSound);

        GameObject impact = Spawn(slamImpact.transform, startPosition).gameObject;
        Destroy(impact, slamEffectTime);
        LaunchShockwave(-1f);
        LaunchShockwave(1f);
        yield return new WaitForSeconds(slamDamageTime);
        t += slamDamageTime;
        if (impact) impact.GetComponent<Collider2D>().enabled = false;
        if (t < attackTime) yield return new WaitForSeconds(attackTime - t);
    }

    void LaunchShockwave(float direction) {
        BossProjectile wave = Spawn(shockwave, startPosition + new Vector2(direction * slamHalfWidth, shockwaveHeight));
        Vector3 scale = wave.transform.localScale;
        scale.x *= direction;
        wave.transform.localScale = scale;
        wave.Launch(Vector2.right * (direction * shockwaveSpeed));
    }

    // Standing on a platform, not at the top of a jump.
    bool IsPlayerOnPlatform() =>
        player && player.position.y - startPosition.y > platformHeight && Mathf.Abs(player.linearVelocity.y) < 0.1f;

    // ---- Corrupted Spit: orbs in a straight line to where the player is at each shot ----

    // The first orb grows at the mouth. It is harmless until it is launched.
    IEnumerator TelegraphSpit() {
        chargedOrb = Spawn(orb, MouthPosition());
        Vector3 fullSize = chargedOrb.transform.localScale;
        for (float t = 0; t < spitTelegraph; t += Time.deltaTime) {
            chargedOrb.transform.localScale = fullSize * Mathf.Lerp(0.2f, 1f, t / spitTelegraph);
            chargedOrb.transform.position = MouthPosition();
            yield return null;
        }
        chargedOrb.transform.localScale = fullSize;
    }

    IEnumerator CorruptedSpit() {
        float t = 0;
        for (; t < hitMoment; t += Time.deltaTime) {
            chargedOrb.transform.position = MouthPosition();
            yield return null;
        }
        LaunchOrb(chargedOrb);
        int count = Phase == 1 ? phaseOneOrbs : phaseTwoOrbs;
        for (int i = 1; i < count; i++) {
            yield return new WaitForSeconds(orbInterval);
            t += orbInterval;
            LaunchOrb(Spawn(orb, MouthPosition()));
        }
        if (t < attackTime) yield return new WaitForSeconds(attackTime - t);
    }

    void LaunchOrb(BossProjectile projectile) {
        Vector2 origin = projectile.transform.position;
        Vector2 target = player ? player.position : origin + Vector2.left;
        projectile.Launch((target - origin).normalized * (Phase == 1 ? phaseOneOrbSpeed : phaseTwoOrbSpeed));
        Play(spitSound);
    }

    Vector2 MouthPosition() {
        float side = player && player.position.x > startPosition.x ? 1f : -1f;
        return startPosition + new Vector2(mouth.x * side, mouth.y);
    }

    // ---- Spawned attack objects ----

    T Spawn<T>(T prefab, Vector2 position) where T : Component {
        spawned.RemoveAll(o => !o);
        T instance = Instantiate(prefab, position, Quaternion.identity);
        spawned.Add(instance.gameObject);
        return instance;
    }

    // Inactive at once, so nothing can hurt between here and the actual removal.
    void ClearAttacks() {
        foreach (GameObject o in spawned) {
            if (!o) continue;
            o.SetActive(false);
            Destroy(o);
        }
        spawned.Clear();
    }

    void Play(AudioClip clip) {
        if (clip) audioSource.PlayOneShot(clip);
    }

    void SetState(BossState state) {
        State = state;
        health.IsVulnerable = state == BossState.Vulnerable;
        hitbox.enabled = state != BossState.Dormant && state != BossState.Defeated;
        PlayClip(state == BossState.Telegraph ? MoveClip : state == BossState.Attack ? AttackClip : IdleClip);
        StateChanged?.Invoke(state);
    }

    void PlayClip(int clip) {
        if (clip == currentClip) return;
        currentClip = clip;
        animator.Play(clip, 0, 0f);
    }

    // ---- Health ----

    void OnHealthChanged(int current, int max) {
        HealthChanged?.Invoke(current, max);
        if (Phase != 1 || current <= 0 || current > phaseTwoHealth) return;
        Phase = 2;
        PhaseChanged?.Invoke(Phase);
    }

    // EnemyHealth raises Died once, so the defeat is registered once.
    void OnDied() {
        StopFight();
        SetState(BossState.Defeated);
        if (GameSession.Instance) GameSession.Instance.RegisterBossDefeated();
        Defeated?.Invoke();
        StartCoroutine(FadeOut());
    }

    IEnumerator FadeOut() {
        if (!sprite) yield break;
        Color color = sprite.color;
        float startAlpha = color.a;
        for (float t = 0; t < defeatFadeTime; t += Time.deltaTime) {
            color.a = Mathf.Lerp(startAlpha, 0, t / defeatFadeTime);
            sprite.color = color;
            yield return null;
        }
        sprite.enabled = false;
    }
}
