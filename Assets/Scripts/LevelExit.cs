using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
public class LevelExit : MonoBehaviour {
 [SerializeField] float levelLoadDelay=1f;
 bool isLeaving;
 void OnTriggerEnter2D(Collider2D other){if(isLeaving||!other.CompareTag("Player"))return; if(GameSession.Instance&&!GameSession.Instance.BeginExit())return;isLeaving=true;StartCoroutine(LoadNextLevel());}
 IEnumerator LoadNextLevel(){yield return new WaitForSecondsRealtime(levelLoadDelay);int count=SceneManager.sceneCountInBuildSettings;if(count==0){isLeaving=false;if(GameSession.Instance)GameSession.Instance.EndExit();yield break;}if(GameSession.Instance)GameSession.Instance.EndExit();SceneManager.LoadScene((SceneManager.GetActiveScene().buildIndex+1)%count);}
}
