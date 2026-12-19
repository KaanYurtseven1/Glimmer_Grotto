using UnityEngine;
using UnityEngine.InputSystem;
public class PlayerMovement : MonoBehaviour {
 [SerializeField] float runSpeed=10f,jumpSpeed=25f,climbSpeed=5f;
 [SerializeField] Vector2 deathKick=new Vector2(10,20);
 [SerializeField] GameObject bullet;
 [SerializeField] Transform gun;
 Rigidbody2D body; Animator animator; BoxCollider2D feet; Vector2 input; int ground,climbing,danger; float gravity; bool isAlive=true;
 void Awake(){body=GetComponent<Rigidbody2D>();animator=GetComponent<Animator>();feet=GetComponent<BoxCollider2D>();ground=LayerMask.GetMask("Ground");climbing=LayerMask.GetMask("Climbing");danger=LayerMask.GetMask("Enemy","Hazards");gravity=body.gravityScale;}
 void OnMove(InputValue v){if(isAlive)input=v.Get<Vector2>();}
 void OnJump(InputValue v){if(isAlive&&v.isPressed&&feet&&feet.IsTouchingLayers(ground))body.velocity=new Vector2(body.velocity.x,jumpSpeed);}
 void OnAttack(InputValue v){if(isAlive&&v.isPressed&&bullet&&gun){var b=Instantiate(bullet,gun.position,transform.rotation);b.GetComponent<Bullet>().Launch(Mathf.Sign(transform.localScale.x));}}
 void OnFire(InputValue v){OnAttack(v);}
 void Update(){if(!isAlive||!feet)return; if(body.IsTouchingLayers(danger)){isAlive=false;animator.SetTrigger("dying");body.gravityScale=gravity;body.velocity=deathKick;if(GameSession.Instance)GameSession.Instance.ProcessPlayerDeath();return;}var vel=body.velocity;vel.x=input.x*runSpeed;bool running=Mathf.Abs(vel.x)>.01f;animator.SetBool("isRunning",running);if(running){var s=transform.localScale;s.x=Mathf.Abs(s.x)*Mathf.Sign(vel.x);transform.localScale=s;}bool ladder=feet.IsTouchingLayers(climbing);body.gravityScale=ladder?0:gravity;if(ladder)vel.y=input.y*climbSpeed;animator.SetBool("isClimbing",ladder&&Mathf.Abs(vel.y)>.01f);body.velocity=vel;}
}
