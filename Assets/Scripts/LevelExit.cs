using System.Collections;
using UnityEngine;

public class LevelExit : MonoBehaviour {
    [SerializeField] float levelLoadDelay = 1f;
    bool isLeaving;

    void OnTriggerEnter2D(Collider2D other) {
        if (isLeaving || !other.CompareTag("Player")) return;
        // In Level4 also refused until Luna has left; the player then has to enter the door again.
        if (!SceneFlow.CanLeaveCurrentLevel()) return;
        // Refused while the player is dying or another transition is running.
        if (GameSession.Instance && !GameSession.Instance.BeginExit()) return;
        isLeaving = true;
        StartCoroutine(LoadNextLevel());
    }

    // The session stays in transition until the new scene has loaded, so a
    // hazard touched in the last frame cannot cost a life.
    IEnumerator LoadNextLevel() {
        yield return new WaitForSecondsRealtime(levelLoadDelay);
        SceneFlow.LoadNextLevel();
    }
}
