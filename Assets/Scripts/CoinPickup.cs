using UnityEngine;
public class CoinPickup : MonoBehaviour {
 [SerializeField] AudioClip coinPickupSound;
 bool wasCollected;
 void OnTriggerEnter2D(Collider2D other){if(wasCollected||!other.CompareTag("Player"))return;wasCollected=true;if(coinPickupSound)AudioSource.PlayClipAtPoint(coinPickupSound,transform.position);Destroy(gameObject);}
}
