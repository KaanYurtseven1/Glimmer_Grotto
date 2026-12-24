using UnityEngine;
using UnityEngine.InputSystem;
public class PlayerMovement : MonoBehaviour {
 [SerializeField] float runSpeed=10f,jumpSpeed=25f,climbSpeed=5f;
 [SerializeField] Vector2 deathKick=new Vector2(10,20);
 [SerializeField] GameObject bullet;
 [SerializeField] Transform gun;
 [SerializeField] float attackCooldown=.4f;
 [Header("Sounds")]
 [SerializeField] AudioClip shootSound;
 [SerializeField] AudioClip deathSound,bounceSound;
 [SerializeField,Range(0,1)] float shootVolume=.35f,deathVolume=.65f,bounceVolume=.45f;
 Rigidbody2D body; Animator animator; BoxCollider2D feet; Vector2 input; ContactFilter2D ground; readonly Collider2D[] groundHits=new Collider2D[1]; int climbing,danger; float gravity; bool isAlive=true; float nextAttackTime,nextBounceSound; int bouncing;
 void Awake(){body=GetComponent<Rigidbody2D>();animator=GetComponent<Animator>();feet=GetComponent<BoxCollider2D>();ground.SetLayerMask(LayerMask.GetMask("Ground"));ground.useTriggers=false;climbing=LayerMask.GetMask("Climbing");danger=LayerMask.GetMask("Enemy","Hazards");bouncing=LayerMask.NameToLayer("Bouncing");gravity=body.gravityScale;}
 public bool IsGrounded=>feet&&feet.Overlap(ground,groundHits)>0;
 // Move input is still recorded during a dialogue or pause, so a key that stays held works again afterwards.
 void OnMove(InputValue v){if(isAlive)input=v.Get<Vector2>();}
 // Solid ground only: the enemy patrol volumes are triggers on the Ground layer.
 // IsTouching cannot be used with this filter, because feet is a trigger itself.
 // A press during a pause is dropped, not stored.
 void OnJump(InputValue v){if(isAlive&&v.isPressed&&!PauseController.BlocksInput&&!DialogueManager.IsRunning&&IsGrounded)body.linearVelocity=new Vector2(body.linearVelocity.x,jumpSpeed);}
 void OnAttack(InputValue v){if(isAlive&&v.isPressed&&!PauseController.BlocksInput&&!DialogueManager.IsRunning&&bullet&&gun&&Time.time>=nextAttackTime){nextAttackTime=Time.time+attackCooldown;var b=Instantiate(bullet,gun.position,transform.rotation);b.GetComponent<Bullet>().Launch(Mathf.Sign(transform.localScale.x));Sfx.Play(shootSound,shootVolume);}}
 void OnFire(InputValue v){OnAttack(v);}
 // Only a real bounce: contact from above that throws the player up again, not walking into the side.
 void OnCollisionEnter2D(Collision2D c){
  if(!isAlive||c.gameObject.layer!=bouncing||c.contactCount==0||c.GetContact(0).normal.y<.5f||body.linearVelocity.y<1f||Time.time<nextBounceSound)return;
  nextBounceSound=Time.time+.1f;Sfx.Play(bounceSound,bounceVolume);
 }
 // The only way to die. Only the first call counts, so several contacts cost one life.
 public void Die(){if(!isAlive)return;isAlive=false;animator.SetTrigger("dying");body.gravityScale=gravity;body.linearVelocity=deathKick;var session=GameSession.Instance;if(session)session.ProcessPlayerDeath();if(!session||session.IsPlayerDying)Sfx.Play(deathSound,deathVolume);}
 void Update(){if(!isAlive||!feet||PauseController.IsPaused)return; if(body.IsTouchingLayers(danger)){Die();return;}var move=DialogueManager.IsRunning?Vector2.zero:input;var vel=body.linearVelocity;vel.x=move.x*runSpeed;bool running=Mathf.Abs(vel.x)>.01f;animator.SetBool("isRunning",running);if(running){var s=transform.localScale;s.x=Mathf.Abs(s.x)*Mathf.Sign(vel.x);transform.localScale=s;}bool ladder=feet.IsTouchingLayers(climbing);body.gravityScale=ladder?0:gravity;if(ladder)vel.y=move.y*climbSpeed;animator.SetBool("isClimbing",ladder&&Mathf.Abs(vel.y)>.01f);body.linearVelocity=vel;}
}
