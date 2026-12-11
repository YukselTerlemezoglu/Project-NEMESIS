using System.Collections;
using UnityEngine;

public class PlayerDeath : MonoBehaviour
{
    public float respawnDelay = 0.8f;
    public float fallThreshold = -7f;

    public int DeathCount { get; private set; }
    public bool IsDead => isDead;

    private Vector3 spawnPosition;
    private Rigidbody2D rb;
    private Collider2D playerCollider;
    private SpriteRenderer playerSprite;
    private PlayerController controller;
    private GameTelemetry telemetry;

    private float originalGravity;
    private Color originalColor;
    private bool originalSpriteEnabled;
    private bool isDead;

    void Awake()
    {
        spawnPosition = transform.position;
        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        playerSprite = GetComponent<SpriteRenderer>();
        controller = GetComponent<PlayerController>();
        telemetry = GetComponent<GameTelemetry>();

        originalGravity = rb.gravityScale;

        if (playerSprite != null)
        {
            originalColor = playerSprite.color;
            originalSpriteEnabled = playerSprite.enabled;
        }
    }

    void Update()
    {
        if (rb.position.y < fallThreshold)
            TryKill("Bosluga dusme");
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Hazard"))
            TryKill(other.gameObject.name);
    }

    // Basarili olursa true, ikinci olum engellenirse false doner.
    public bool TryKill(string reason, string encounterId = "")
    {
        if (isDead || !isActiveAndEnabled)
            return false;

        StartCoroutine(DieAndRespawn(reason, encounterId));
        return true;
    }

    private IEnumerator DieAndRespawn(string reason, string encounterId)
    {
        isDead = true;
        DeathCount++;

        if (telemetry != null)
            telemetry.RecordDeath(reason, transform.position, encounterId);

        if (controller != null)
            controller.enabled = false;

        rb.linearVelocity = Vector2.zero;
        rb.gravityScale = 0f;

        if (playerCollider != null)
            playerCollider.enabled = false;

        // Olum geri bildirimi: kisa kirmizi parlama.
        if (playerSprite != null)
            playerSprite.color = Color.red;

        float flashDuration = Mathf.Min(0.15f, Mathf.Max(0f, respawnDelay));
        if (flashDuration > 0f)
            yield return new WaitForSeconds(flashDuration);

        // Respawn suresinin kalaninda karakter gorunmesin.
        if (playerSprite != null)
            playerSprite.enabled = false;

        float remainingDelay = Mathf.Max(0f, respawnDelay - flashDuration);
        if (remainingDelay > 0f)
            yield return new WaitForSeconds(remainingDelay);

        transform.position = spawnPosition;
        rb.position = new Vector2(spawnPosition.x, spawnPosition.y);
        rb.linearVelocity = Vector2.zero;

        if (playerCollider != null)
            playerCollider.enabled = true;

        Physics2D.SyncTransforms();
        yield return new WaitForFixedUpdate();

        rb.linearVelocity = Vector2.zero;
        rb.gravityScale = originalGravity;

        if (playerSprite != null)
        {
            playerSprite.color = originalColor;
            playerSprite.enabled = originalSpriteEnabled;
        }

        if (controller != null)
        {
            controller.ResetMovement();
            controller.enabled = true;
        }

        if (telemetry != null)
            telemetry.BeginNextAttempt();

        isDead = false;
    }
}