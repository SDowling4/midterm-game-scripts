using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Ability System — handles casting all three abilities.
///
/// SETUP:
///   1. Attach this to your Player GameObject (same one as PlayerMovement2D).
///   2. Assign the AbilityHUD reference in the Inspector.
///   3. Optionally assign a Fireball prefab. If left empty, a placeholder is spawned.
///   4. Tag your player GameObject with the "Player" tag.
///
///
/// Universal cooldown: 10 seconds shared across all abilities.
/// </summary>
[RequireComponent(typeof(PlayerMovement2D))]
[RequireComponent(typeof(Rigidbody2D))]
public class AbilitySystem : MonoBehaviour
{
    //  Inspector 

    [Header("References")]
    [Tooltip("Drag the AbilityHUD GameObject here.")]
    [SerializeField] private AbilityHUD hud;

    [Header("Fireball (Ability 1)")]
    [Tooltip("Prefab with Fireball.cs attached. If null a placeholder sphere is used.")]
    [SerializeField] private GameObject fireballPrefab;
    [Tooltip("Offset from player centre where the fireball spawns.")]
    [SerializeField] private Vector2    fireballSpawnOffset = new Vector2(0.5f, 0f);

    [Header("Dash (Ability 2)")]
    [SerializeField] private float dashForce    = 18f;
    [SerializeField] private float dashDuration = 0.18f;

    [Header("Cooldown")]
    [SerializeField] private float cooldownTime = 10f;

    [Header("Health")]
    [SerializeField] private int startingHealth = 3;
    [SerializeField] private int maxHealth      = 3;

    //  Runtime 

    private PlayerMovement2D _movement;
    private Rigidbody2D      _rb;
    private SpriteRenderer   _sr;

    private float _cooldownRemaining = 0f;
    private bool  _onCooldown        => _cooldownRemaining > 0f;

   private int   _currentHealth;
    public int    CurrentHealth => _currentHealth;
    // Dash state
    private bool  _isDashing = false;

    //  Lifecycle 

    private void Awake()
    {
        _movement = GetComponent<PlayerMovement2D>();
        _rb       = GetComponent<Rigidbody2D>();
        _sr       = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        _currentHealth = startingHealth;
        if (hud != null) hud.SetHealth(_currentHealth, maxHealth);
    }

    private void Update()
    {
        TickCooldown();
        HandleAbilityInput();
    }

    //  Cooldown 

    private void TickCooldown()
    {
        if (_cooldownRemaining > 0f)
        {
            _cooldownRemaining -= Time.deltaTime;
            if (_cooldownRemaining < 0f) _cooldownRemaining = 0f;
        }
        if (hud != null) hud.SetCooldown(_cooldownRemaining, cooldownTime);
    }

    private void StartCooldown() => _cooldownRemaining = cooldownTime;

    //  Input 

    private void HandleAbilityInput()
    {
        bool pressed = false;

        var kb = Keyboard.current;
        if (kb != null && kb.qKey.wasPressedThisFrame) pressed = true;

        var gp = Gamepad.current;
        if (gp != null && gp.buttonWest.wasPressedThisFrame) pressed = true; // X (Xbox) / Square (PS)

        if (!pressed || _onCooldown || _isDashing) return;

        int slot = hud != null ? hud.ActiveSlot : 0;

        switch (slot)
        {
            case 0: CastFireball(); break;
            case 1: StartCoroutine(CastDash()); break;
            case 2: CastHeal(); break;
        }

        StartCooldown();
    }

    //  Ability 1: Fireball 

    private void CastFireball()
    {
        // Determine facing direction from sprite flip or last movement
        Vector2 dir = DetermineFireDirection();

        // Spawn offset follows facing direction
        Vector2 spawnPos = (Vector2)transform.position + new Vector2(dir.x * Mathf.Abs(fireballSpawnOffset.x), fireballSpawnOffset.y);

        GameObject fb;
        if (fireballPrefab != null)
        {
            fb = Instantiate(fireballPrefab, spawnPos, Quaternion.identity);
        }
        else
        {
            // Placeholder: small yellow circle
            fb = new GameObject("Fireball_Placeholder");
            fb.transform.position = spawnPos;
            var sr = fb.AddComponent<SpriteRenderer>();
            sr.color = new Color(1f, 0.5f, 0.1f);
            var rb2 = fb.AddComponent<Rigidbody2D>();
            rb2.gravityScale = 0f;
            fb.AddComponent<CircleCollider2D>().isTrigger = true;
            var script = fb.AddComponent<Fireball>();
            script.Launch(dir);
            return;
        }

        var fireball = fb.GetComponent<Fireball>();
        if (fireball != null) fireball.Launch(dir);
    }

    private Vector2 DetermineFireDirection()
    {
        // Use movement input if available; fallback to sprite facing; fallback to right
        if (_movement != null && _movement.MoveDirection.sqrMagnitude > 0.01f)
            return _movement.MoveDirection;

        if (_sr != null)
            return _sr.flipX ? Vector2.left : Vector2.right;

        return Vector2.right;
    }

    //  Ability 2: Dash 

    private IEnumerator CastDash()
    {
        _isDashing = true;

        // Lock the movement controller so it can't overwrite our velocity
        if (_movement != null) _movement.Locked = true;

        // Capture current velocity — if standing still, fall back to facing direction
        Vector2 currentVel = _rb.linearVelocity;
        Vector2 dashVel    = currentVel.sqrMagnitude > 0.1f
            ? currentVel * 2f
            : DetermineFireDirection() * 10f;

        float originalGravity  = _rb.gravityScale;
        _rb.gravityScale       = 0f;
        _rb.linearVelocity     = dashVel;

        yield return new WaitForSeconds(dashDuration);

        _rb.gravityScale = originalGravity;
        if (_movement != null) _movement.Locked = false;
        _isDashing = false;
    }

    //  Ability 3: Heal 

    private void CastHeal()
    {
        Heal(1);
    }

    //  Health

    /// <summary>Call this when the player takes damage.</summary>
    public void TakeDamage(int amount = 1)
    {
        _currentHealth = Mathf.Max(0, _currentHealth - amount);
        if (hud != null) hud.SetHealth(_currentHealth, maxHealth);
        if (_currentHealth <= 0) OnDeath();
    }

    /// <summary>Call this to heal the player.</summary>
    public void Heal(int amount = 1)
    {
        _currentHealth = Mathf.Min(maxHealth, _currentHealth + amount);
        if (hud != null) hud.SetHealth(_currentHealth, maxHealth);
    }

    private void OnDeath()
    {
        // TODO: hook into your game's death/respawn system
        Debug.Log("Player died!");
    }
}