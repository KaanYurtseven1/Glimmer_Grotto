using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Pauses and resumes the game with Escape. Sits on the player beside PlayerInput, so a pause
// exists only in scenes with a player. State and event are static for the UI:
//   PauseChanged(true) -> show the pause menu, PauseChanged(false) -> hide it.
//   RESUME button -> Resume(). SceneFlow ends a pause itself before it loads a scene.
// AudioListener.pause stops all sounds except the UI sounds (Sfx.PlayUI).
// A dialogue is not touched: it stays on its line and keeps its lock after the pause.
[DisallowMultipleComponent]
public class PauseController : MonoBehaviour {
    static float timeScaleBefore = 1f;
    static int resumeFrame = -1;

    public static bool IsPaused { get; private set; }
    public static event Action<bool> PauseChanged;

    // Set by the pause menu: Escape during a pause first goes here. True = handled (e.g. a
    // confirmation was closed), so the game stays paused. The menu clears it in OnDisable.
    public static Func<bool> EscapeOverride { get; set; }

    // The frame of the resume counts too, so the press that closes the menu does nothing else.
    public static bool BlocksInput => IsPaused || SceneFlow.IsLoading || Time.frameCount == resumeFrame;

    // Not during a death, an open Game Over screen, a level exit or a scene load.
    public static bool CanPause {
        get {
            if (IsPaused || SceneFlow.IsLoading) return false;
            GameSession session = GameSession.Instance;
            return !session || !(session.IsPlayerDying || session.IsTransitioning);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Initialize() {
        IsPaused = false;
        PauseChanged = null;
        EscapeOverride = null;
        timeScaleBefore = 1f;
        resumeFrame = -1;
        AudioListener.pause = false;
    }

    // Sent by PlayerInput.
    void OnPause(InputValue value) {
        if (!isActiveAndEnabled || !value.isPressed) return;
        if (!IsPaused) { Pause(); return; }
        if (EscapeOverride != null && EscapeOverride()) return;
        Resume();
    }

    // The player is unloaded with its scene; time must never stay stopped after that.
    void OnDisable() => Resume();

    void Pause() {
        if (!CanPause) return;
        IsPaused = true;
        timeScaleBefore = Time.timeScale;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        PauseChanged?.Invoke(true);
    }

    public static void Resume() {
        if (!IsPaused) return;
        IsPaused = false;
        resumeFrame = Time.frameCount;
        Time.timeScale = timeScaleBefore;
        // When the pause ends in a scene load, SceneFlow restores the audio after the load,
        // so the sounds of the old scene are not heard again.
        if (!SceneFlow.IsLoading) AudioListener.pause = false;
        PauseChanged?.Invoke(false);
    }
}
