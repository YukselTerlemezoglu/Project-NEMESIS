using UnityEngine;

public class LevelFinish : MonoBehaviour
{
    public GameObject winMessage;

    private bool completed = false;

    void Start()
    {
        if (winMessage != null)
            winMessage.SetActive(false);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (completed || !other.CompareTag("Player"))
            return;

        PlayerDeath death = other.GetComponent<PlayerDeath>();

        // Olmekte olan oyuncu ayni anda bolumu bitiremesin.
        if (death != null && death.IsDead)
            return;

        completed = true;

        GameTelemetry telemetry = other.GetComponent<GameTelemetry>();
        if (telemetry != null)
            telemetry.RecordLevelComplete();

        // Sahnedeki tum Gozcu robotlarini durdur.
        EnemyPatrol[] enemies = FindObjectsByType<EnemyPatrol>(
            FindObjectsSortMode.None);

        foreach (EnemyPatrol enemy in enemies)
            enemy.StopForLevelComplete();

        PlayerController controller = other.GetComponent<PlayerController>();
        if (controller != null)
            controller.enabled = false;

        if (death != null)
            death.enabled = false;

        Rigidbody2D rb = other.attachedRigidbody;
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeAll;
        }

        if (winMessage != null)
            winMessage.SetActive(true);

        Debug.Log("Bolum basariyla tamamlandi!");
    }
}