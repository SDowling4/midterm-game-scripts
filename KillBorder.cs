using UnityEngine;

public class KillBorder : MonoBehaviour
{
    [Header("Drag These In From The Hierarchy")]
    public GameObject player;
    public Transform respawnLocation;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject == player)
        {
            AbilitySystem abilitySystem = player.GetComponent<AbilitySystem>();

            if (abilitySystem != null)
            {
                if (abilitySystem.CurrentHealth <= 1)
                {
                    Application.Quit();
                    Debug.Log("Game Over — Application Quit"); // only shows in editor
                }
                else
                {
                    abilitySystem.TakeDamage(1);
                    player.transform.position = respawnLocation.position;
                }
            }
            else
            {
                // No AbilitySystem found, just respawn like before
                player.transform.position = respawnLocation.position;
            }
        }
    }
}