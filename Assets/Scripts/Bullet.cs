using UnityEngine;
public class Bullet:MonoBehaviour{
 [SerializeField] float bulletSpeed=20f; Rigidbody2D body; bool hit;
 void Awake(){body=GetComponent<Rigidbody2D>();Destroy(gameObject,8f);}
 public void Launch(float direction){body.velocity=new Vector2(direction*bulletSpeed,0);}
 void OnCollisionEnter2D(Collision2D c){if(hit)return;hit=true;if(c.gameObject.CompareTag("Enemy")){Destroy(c.gameObject);Destroy(gameObject);}else{body.velocity=Vector2.zero;body.constraints=RigidbodyConstraints2D.FreezeAll;Destroy(gameObject,1f);}}
}
