using UnityEngine;

/// <summary>
/// Fireball projectile. Moves in a direction, destroys itself on impact or timeout.
///
/// SETUP:
///   1. Create a small circular/oval sprite GameObject, name it "Fireball".
///   2. Add a Rigidbody2D (Gravity Scale = 0) and a CircleCollider2D (Is Trigger = true).
///   3. Attach this script.
///   4. Save as a Prefab
/// </summary>
public class Fireball : MonoBehaviour
{
    [SerializeField] private float speed    = 12f;
    [SerializeField] private float lifetime = 3f;

    private Vector2 _direction;
    private Rigidbody2D _rb;

    public void Launch(Vector2 direction)
    {
        _direction = direction.normalized;
        _rb = GetComponent<Rigidbody2D>();
        if (_rb != null) _rb.linearVelocity = _direction * speed;

        // Rotate sprite to face travel direction
        float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);

        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Don't hit the player
        if (other.CompareTag("Player")) return;

        // TODO: deal damage to other if it has a health component
        Destroy(gameObject);
    }
}