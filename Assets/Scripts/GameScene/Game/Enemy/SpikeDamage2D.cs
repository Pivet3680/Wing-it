using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class SpikeDamage2D : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerHealth2D health = other.GetComponentInParent<PlayerHealth2D>();
        if (health != null)
        {
            health.TakeDamage(1, transform.position);
            return;
        }

        PlayerMovement2D player =
            other.GetComponentInParent<PlayerMovement2D>();

        if (player == null) return;

        player.TakeHit(transform.position);
    }
}
