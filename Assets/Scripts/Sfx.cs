using System.Collections;
using UnityEngine;

// Plays one sound on its own short-lived 2D object, so it is not cut off when the caller is destroyed.
public static class Sfx {
    // Gameplay: stops with the pause (AudioListener.pause) and is unloaded with its scene.
    // Destroy uses scaled time, so the object also waits during a pause.
    public static void Play(AudioClip clip, float volume) {
        if (clip) Object.Destroy(Create(clip, volume, false).gameObject, clip.length + 0.1f);
    }

    // UI: heard during a pause, and survives the scene load that a button starts.
    // It removes itself in real time, after the length of the clip.
    public static void PlayUI(AudioClip clip, float volume) {
        if (!clip) return;
        GameObject sound = Create(clip, volume, true).gameObject;
        Object.DontDestroyOnLoad(sound);
        sound.AddComponent<RealtimeLife>().StartCoroutine(RealtimeLife.End(sound, clip.length + 0.1f));
    }

    static AudioSource Create(AudioClip clip, float volume, bool ignorePause) {
        AudioSource source = new GameObject("Sfx " + clip.name).AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.ignoreListenerPause = ignorePause;
        source.clip = clip;
        source.volume = volume;
        source.Play();
        return source;
    }

    class RealtimeLife : MonoBehaviour {
        public static IEnumerator End(GameObject sound, float seconds) {
            yield return new WaitForSecondsRealtime(seconds);
            Destroy(sound);
        }
    }
}
