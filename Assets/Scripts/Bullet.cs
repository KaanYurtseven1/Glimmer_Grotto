using UnityEngine;
public class Bullet:MonoBehaviour{
 const int Damage=1;
 [SerializeField] float bulletSpeed=20f; Rigidbody2D body; bool hit;
 void Awake(){body=GetComponent<Rigidbody2D>();Destroy(gameObject,8f);}
 public void Launch(float direction){body.linearVelocity=new Vector2(direction*bulletSpeed,0);}
 // The first contact uses up the star, so one star can never damage twice.
 void OnCollisionEnter2D(Collision2D c){
  if(hit)return;hit=true;
  var health=c.collider.GetComponentInParent<EnemyHealth>();
  if(health)health.TakeDamage(Damage);
  else if(c.gameObject.CompareTag("Enemy"))Destroy(c.gameObject); // enemy without health, as in SampleScene
  Destroy(gameObject);
 }
}
