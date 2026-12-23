using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Everything that follows the boss defeat in Level4; sits on LunaDialogueAnchor.
//   Boss defeated -> the Heart is purified, the prison opens, Luna can be rescued with E.
//   Rescue dialogue completed -> Luna is rescued, the final exit opens and she walks out.
//   Luna has left -> the player can leave too (see LunaExitSequence and SceneFlow).
// GameSession owns these facts. Refresh shows them and is also used after a level load,
// so sounds and light effects play only at the moment something happens.
[DisallowMultipleComponent]
[RequireComponent(typeof(Interactable))]
public class RescueController : MonoBehaviour {
    [SerializeField] GloopKing boss;

    [Header("Heart of Echoes")]
    [SerializeField] SpriteRenderer heart;
    [SerializeField] Color purifiedTint = new Color(0.35f, 1f, 1f); // the crystal is purple; light alone hardly changes it
    [SerializeField] Light2D corruptedLight;
    [SerializeField] Light2D purifiedLight;
    [SerializeField, Min(0.1f)] float purifyTime = 2f;
    [SerializeField, Min(0)] float purifyFlare = 2.5f; // extra brightness halfway, times the normal intensity
    [SerializeField] AudioClip purifySound;

    [Header("Luna")]
    [SerializeField] GameObject prisonLocked; // contains the barrier
    [SerializeField] GameObject prisonFreed;
    [SerializeField] AudioClip rescueSound;
    [SerializeField] DialogueData rescueDialogue;
    [SerializeField] LunaExitSequence luna;

    [Header("Final exit")]
    [SerializeField] PersistentObject exitGate; // no ID; its state follows the session
    [SerializeField] GameObject exitDoor;

    [SerializeField, Range(0, 1)] float volume = 0.6f;

    Interactable interactable;
    AudioSource audioSource;
    Color corruptedTint;

    void Awake() {
        interactable = GetComponent<Interactable>();
        interactable.Interacted += OnInteracted;
        boss.Defeated += OnBossDefeated;
        corruptedTint = heart.color;
        audioSource = gameObject.AddComponent<AudioSource>(); // 2D, so the distance does not matter
        audioSource.playOnAwake = false;
        audioSource.volume = volume;
    }

    void OnDestroy() {
        interactable.Interacted -= OnInteracted;
        if (boss) boss.Defeated -= OnBossDefeated;
    }

    void Start() => Refresh();

    void Refresh() {
        GameSession session = GameSession.Instance;
        bool defeated = session && session.BossDefeated;
        bool rescued = session && session.LunaRescued;

        corruptedLight.gameObject.SetActive(!defeated);
        purifiedLight.gameObject.SetActive(defeated);
        heart.color = defeated ? purifiedTint : corruptedTint;
        prisonLocked.SetActive(!defeated);
        prisonFreed.SetActive(defeated);
        interactable.IsAvailable = defeated && !rescued;
        exitGate.SetOpen(defeated && rescued);
        exitDoor.SetActive(defeated && rescued);
        if (rescued) luna.Begin();
    }

    // Raised once, at the kill; never after a level load.
    void OnBossDefeated() {
        Refresh();
        Play(purifySound);
        StartCoroutine(Purify());
    }

    // The purple fades out of the light and the crystal while the cyan light flares up and settles.
    IEnumerator Purify() {
        float corrupted = corruptedLight.intensity;
        float purified = purifiedLight.intensity;
        corruptedLight.gameObject.SetActive(true);
        for (float t = 0; t < purifyTime; t += Time.deltaTime) {
            float progress = t / purifyTime;
            corruptedLight.intensity = corrupted * (1f - progress);
            purifiedLight.intensity = purified * (progress + purifyFlare * Mathf.Sin(progress * Mathf.PI));
            heart.color = Color.Lerp(corruptedTint, purifiedTint, progress);
            yield return null;
        }
        corruptedLight.gameObject.SetActive(false);
        corruptedLight.intensity = corrupted;
        purifiedLight.intensity = purified;
        heart.color = purifiedTint;
    }

    // An interrupted dialogue does not rescue Luna; she can be spoken to again.
    void OnInteracted() {
        if (DialogueManager.Instance) DialogueManager.Instance.TryStart(rescueDialogue, CompleteRescue);
    }

    void CompleteRescue() {
        GameSession session = GameSession.Instance;
        if (!session || session.IsTransitioning || !session.TryRescueLuna()) return;
        Refresh();
        Play(rescueSound);
    }

    void Play(AudioClip clip) {
        if (clip) audioSource.PlayOneShot(clip);
    }
}
