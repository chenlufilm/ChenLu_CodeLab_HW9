using UnityEngine;

public class Fireball : MonoBehaviour
{
    //fire sound from Player
    public AudioSource fireBallSound;
    public AudioClip fireHit;
    void OnTriggerEnter2D(Collider2D other)
    {
        if (gameObject.activeInHierarchy == true)
        {
            //the fireball can destroy an enemy
            if (other.CompareTag("Enemy") && other.gameObject.activeInHierarchy == true)
            {
                //play the fireball hit sound when hitting an enemy
                fireBallSound.PlayOneShot(fireHit);
                
                other.gameObject.SetActive(false);
                Destroy(other.gameObject);
                
                //destroy the fireball after it hits an enemy
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }
        else if (other.gameObject.layer == LayerMask.NameToLayer("Ground") || other.CompareTag("Hazard"))
            //if fireball hits environmental objects, destroy the fireball immediately 
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}

