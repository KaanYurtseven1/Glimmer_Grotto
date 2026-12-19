using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
public class GameSession : MonoBehaviour {
 [SerializeField] int playerLives=3;
 [SerializeField] float deathDelay=1f;
 public static GameSession Instance {get; private set;}
 public bool IsTransitioning {get; private set;}
 void Awake(){if(Instance && Instance!=this){Destroy(gameObject);return;} Instance=this; DontDestroyOnLoad(gameObject);}
 void OnDestroy(){if(Instance==this) Instance=null;}
 public bool BeginExit(){if(IsTransitioning)return false; IsTransitioning=true;return true;}
 public void EndExit(){IsTransitioning=false;}
 public void ProcessPlayerDeath(){if(IsTransitioning)return;IsTransitioning=true;StartCoroutine(RestartAfterDelay());}
 IEnumerator RestartAfterDelay(){yield return new WaitForSecondsRealtime(deathDelay);if(playerLives>1)TakeLife();else ResetGameSession();}
 void TakeLife(){playerLives--;IsTransitioning=false;SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);}
 void ResetGameSession(){Instance=null;Destroy(gameObject);SceneManager.LoadScene(0);}
}
