using UnityEngine;
public class EnemyMovement:MonoBehaviour{
 [SerializeField] float moveSpeed=1f; Rigidbody2D body;
 void Awake(){body=GetComponent<Rigidbody2D>();Face();}
 // Waits during a dialogue, because the player cannot move away.
 void FixedUpdate(){body.linearVelocity=DialogueManager.IsRunning?Vector2.zero:new Vector2(moveSpeed,0);}
 void OnTriggerExit2D(Collider2D other){if(other.gameObject.layer!=LayerMask.NameToLayer("Ground"))return;moveSpeed=-moveSpeed;Face();}
 void Face(){var s=transform.localScale;s.x=Mathf.Abs(s.x)*Mathf.Sign(moveSpeed);transform.localScale=s;}
}
