using System;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class EnemyPatrol : MonoBehaviour
{
    private enum EnemyState
    {
        Patrol,
        Alert,
        Chase,
        Search,
        Return
    }

    private enum MoveResult
    {
        Moving,
        Arrived,
        Blocked
    }

    [Header("Referanslar")]
    [SerializeField] private Transform pointA;
    [SerializeField] private Transform pointB;
    [SerializeField] private Transform player;
    [SerializeField] private Transform eyeMark;
    [SerializeField] private GameObject warningIcon;

    [Header("Gorus Ayarlari")]
    [SerializeField] private float detectionRange = 4.5f;
    [SerializeField] private float maxHeightDifference = 1.8f;
    [SerializeField] private LayerMask obstacleLayers;

    [Header("Hareket Ayarlari")]
    [SerializeField] private float patrolSpeed = 1.6f;
    [SerializeField] private float chaseSpeed = 2.4f;
    [SerializeField] private float chaseExtraRange = 4f;

    [Header("Zemin ve Kenar Kontrolu")]
    [SerializeField] private float edgeLookAhead = 0.15f;
    [SerializeField] private float groundRayStartYOffset = -0.10f;
    [SerializeField] private float groundRayLength = 1.0f;
    [SerializeField] private float wallCheckPadding = 0.15f;
    [SerializeField] private float blockedWaitBeforeSearch = 0.65f;

    [Header("Zamanlamalar")]
    [SerializeField] private float alertDuration = 0.75f;
    [SerializeField] private float loseSightDelay = 0.8f;
    [SerializeField] private float searchDuration = 1.5f;

    private Rigidbody2D rb;
    private Collider2D bodyCollider;
    private PlayerDeath playerDeath;
    private GameTelemetry telemetry;
    private NemesisDirector director;
    private TMP_Text warningText;

    // Inspector'da belirlenen orijinal degerler korunur.
    private float effectiveChaseSpeed;
    private float effectiveDetectionRange;
    private float effectiveAlertDuration;
    private string activeEncounterId = "";

    public float EffectiveChaseSpeed => effectiveChaseSpeed;
    public float EffectiveDetectionRange => effectiveDetectionRange;
    public float EffectiveAlertDuration => effectiveAlertDuration;

    // Director yalnizca yeni deneme basinda bu metodu cagirir.
    public void ApplyAdaptiveTuning(float chaseFactor, float detectionFactor, float alertFactor)
    {
        effectiveChaseSpeed = Mathf.Max(0.3f, chaseSpeed * Mathf.Clamp(chaseFactor, 0.5f, 1.2f));
        effectiveDetectionRange = Mathf.Max(0.5f, detectionRange * Mathf.Clamp(detectionFactor, 0.5f, 1.2f));
        effectiveAlertDuration = Mathf.Max(0.15f, alertDuration * Mathf.Clamp(alertFactor, 0.75f, 1.5f));
    }

    private EnemyState currentState = EnemyState.Patrol;
    private Transform patrolTarget;
    private Transform returnTarget;

    private int facingDirection = 1;
    private float alertTimer;
    private float lostTimer;
    private float searchTimer;
    private float blockedTimer;
    private float lastSeenX;
    private float detectionSuppressedUntil;
    private bool levelCompleted;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        ApplyAdaptiveTuning(1f, 1f, 1f);

        if (warningIcon != null)
            warningText = warningIcon.GetComponent<TMP_Text>();
    }

    void Start()
    {
        if (bodyCollider == null)
        {
            Debug.LogError("Gozcu: Box Collider 2D eksik!");
            enabled = false;
            return;
        }

        if (pointA == null || pointB == null || player == null)
        {
            Debug.LogError("Gozcu: Point A, Point B veya Player bos!");
            enabled = false;
            return;
        }

        if (obstacleLayers.value == 0)
        {
            Debug.LogError("Gozcu: Obstacle Layers = LevelGeometry secilmeli!");
            enabled = false;
            return;
        }

        playerDeath = player.GetComponent<PlayerDeath>();
        telemetry = player.GetComponent<GameTelemetry>();
        director = FindFirstObjectByType<NemesisDirector>();
        patrolTarget = pointB;

        SetFacing(1f);
        UpdateStateIndicator();
        Debug.Log("Gozcu -> PATROL");
    }

    void FixedUpdate()
    {
        if (levelCompleted)
            return;

        if (playerDeath != null && playerDeath.IsDead)
        {
            // Diken veya bosluga dusme sirasindaki acik karsilasma
            // dusman olumu ya da basarili kacis sayilmaz.
            FinishEncounter(NemesisDirector.EncounterOutcome.Interrupted);

            if (currentState != EnemyState.Patrol &&
                currentState != EnemyState.Return)
                ChangeState(EnemyState.Return);
        }

        switch (currentState)
        {
            case EnemyState.Patrol:
                UpdatePatrol();
                break;
            case EnemyState.Alert:
                UpdateAlert();
                break;
            case EnemyState.Chase:
                UpdateChase();
                break;
            case EnemyState.Search:
                UpdateSearch();
                break;
            case EnemyState.Return:
                UpdateReturn();
                break;
        }
    }

    private void UpdatePatrol()
    {
        if (CanSeePlayer())
        {
            lastSeenX = player.position.x;
            ChangeState(EnemyState.Alert);
            return;
        }

        MoveResult result = MoveToX(
            patrolTarget.position.x, patrolSpeed, false);

        // Kenarda veya duvarda devriye sonsuza dek takilmasin.
        if (result == MoveResult.Arrived || result == MoveResult.Blocked)
            patrolTarget = patrolTarget == pointA ? pointB : pointA;
    }

    private void UpdateAlert()
    {
        if (!CanSeePlayer())
        {
            ChangeState(EnemyState.Patrol);
            return;
        }

        lastSeenX = player.position.x;
        alertTimer += Time.fixedDeltaTime;

        if (alertTimer >= effectiveAlertDuration)
            ChangeState(EnemyState.Chase);
    }

    private void UpdateChase()
    {
        if (CanSeePlayer())
        {
            lastSeenX = player.position.x;
            lostTimer = 0f;
        }
        else
        {
            lostTimer += Time.fixedDeltaTime;
        }

        MoveResult result = MoveToX(lastSeenX, effectiveChaseSpeed, true);

        if (result == MoveResult.Blocked)
            blockedTimer += Time.fixedDeltaTime;
        else
            blockedTimer = 0f;

        // Boslugun ya da duvarin onunde sonsuza kadar kovalamaz.
        if (blockedTimer >= blockedWaitBeforeSearch)
        {
            detectionSuppressedUntil = Time.time +
                Mathf.Max(3f, searchDuration + 2f);

            if (telemetry != null)
            {
                telemetry.RecordEnemyEvent(
                    "YOL_KAPALI",
                    gameObject.name,
                    currentState.ToString(),
                    transform.position,
                    activeEncounterId,
                    director != null ? director.CurrentProfileName : "NORMAL"
                );
            }

            ChangeState(EnemyState.Search);
            return;
        }

        if (lostTimer >= loseSightDelay)
            ChangeState(EnemyState.Search);
    }

    private void UpdateSearch()
    {
        if (CanSeePlayer())
        {
            lastSeenX = player.position.x;
            ChangeState(EnemyState.Alert);
            return;
        }

        MoveResult result = MoveToX(lastSeenX, patrolSpeed, true);

        // Son gorulen yere ulasilamiyorsa da arama suresi ilerler.
        if (result == MoveResult.Arrived || result == MoveResult.Blocked)
        {
            searchTimer += Time.fixedDeltaTime;

            if (searchTimer >= searchDuration)
                ChangeState(EnemyState.Return);
        }
    }

    private void UpdateReturn()
    {
        if (CanSeePlayer())
        {
            lastSeenX = player.position.x;
            ChangeState(EnemyState.Alert);
            return;
        }

        MoveResult result = MoveToX(
            returnTarget.position.x, patrolSpeed, false);

        if (result == MoveResult.Arrived || result == MoveResult.Blocked)
        {
            patrolTarget = returnTarget == pointA ? pointB : pointA;
            ChangeState(EnemyState.Patrol);
        }
    }

    private bool CanSeePlayer()
    {
        if (levelCompleted || player == null ||
            Time.time < detectionSuppressedUntil ||
            (playerDeath != null && playerDeath.IsDead))
        {
            return false;
        }

        Vector2 eyePosition = rb.position + new Vector2(0f, 0.15f);
        Vector2 difference = (Vector2)player.position - eyePosition;

        if (difference.sqrMagnitude > effectiveDetectionRange * effectiveDetectionRange)
            return false;

        if (Mathf.Abs(difference.y) > maxHeightDifference)
            return false;

        if (difference.x * facingDirection < -0.1f)
            return false;

        RaycastHit2D hit = Physics2D.Linecast(
            eyePosition, player.position, obstacleLayers);

        bool clear = hit.collider == null;
        Debug.DrawLine(eyePosition, player.position,
            clear ? Color.green : Color.red);

        return clear;
    }

    private MoveResult MoveToX(float requestedX, float speed, bool limitRange)
    {
        float targetX = requestedX;

        if (limitRange)
        {
            float minX = Mathf.Min(pointA.position.x, pointB.position.x)
                         - chaseExtraRange;
            float maxX = Mathf.Max(pointA.position.x, pointB.position.x)
                         + chaseExtraRange;
            targetX = Mathf.Clamp(targetX, minX, maxX);
        }

        float currentX = rb.position.x;
        float difference = targetX - currentX;

        if (Mathf.Abs(difference) < 0.015f)
        {
            // Hedef daha uzakta ama izin verilen takip sinirina ulasildi.
            if (limitRange && Mathf.Abs(requestedX - targetX) > 0.05f)
                return MoveResult.Blocked;

            return MoveResult.Arrived;
        }

        int direction = difference > 0f ? 1 : -1;
        SetFacing(direction);

        float nextX = Mathf.MoveTowards(
            currentX, targetX, speed * Time.fixedDeltaTime);

        if (!HasGroundAhead(nextX, direction) || HasWallAhead(direction))
            return MoveResult.Blocked;

        rb.MovePosition(new Vector2(nextX, rb.position.y));

        return Mathf.Abs(nextX - targetX) < 0.02f
            ? MoveResult.Arrived
            : MoveResult.Moving;
    }

    // Bir sonraki adimin onunde zemin var mi?
    private bool HasGroundAhead(float nextX, int direction)
    {
        float halfWidth = bodyCollider.bounds.extents.x;
        float probeX = nextX + direction * (halfWidth + edgeLookAhead);

        Vector2 origin = new Vector2(
            probeX,
            rb.position.y + groundRayStartYOffset);

        RaycastHit2D groundHit = Physics2D.Raycast(
            origin,
            Vector2.down,
            groundRayLength,
            obstacleLayers
        );

        Debug.DrawRay(origin, Vector2.down * groundRayLength,
            groundHit.collider != null ? Color.green : Color.red);

        return groundHit.collider != null;
    }

    // Duz yolda bir duvara carpacak mi?
    private bool HasWallAhead(int direction)
    {
        Vector2 origin = rb.position + Vector2.up * 0.08f;
        float length = bodyCollider.bounds.extents.x + wallCheckPadding;

        RaycastHit2D wallHit = Physics2D.Raycast(
            origin,
            Vector2.right * direction,
            length,
            obstacleLayers
        );

        Debug.DrawRay(origin, Vector2.right * direction * length,
            wallHit.collider != null ? Color.red : Color.green);

        return wallHit.collider != null;
    }

    private void SetFacing(float direction)
    {
        if (Mathf.Abs(direction) < 0.001f)
            return;

        facingDirection = direction > 0 ? 1 : -1;

        if (eyeMark != null)
        {
            Vector3 local = eyeMark.localPosition;
            local.x = Mathf.Abs(local.x) * facingDirection;
            eyeMark.localPosition = local;
        }
    }

    private void ChangeState(EnemyState newState)
    {
        if (levelCompleted || currentState == newState)
            return;

        EnemyState previousState = currentState;

        // ALERT yeni karsilasmayi baslatir. SEARCH -> ALERT ayni
        // karsilasmanin devamidir, yeni kimlik olusturulmaz.
        if (newState == EnemyState.Alert)
            EnsureEncounter();

        currentState = newState;

        switch (newState)
        {
            case EnemyState.Alert:
                alertTimer = 0f;
                break;
            case EnemyState.Chase:
                lostTimer = 0f;
                blockedTimer = 0f;
                break;
            case EnemyState.Search:
                searchTimer = 0f;
                break;
            case EnemyState.Return:
                float distanceA = Mathf.Abs(rb.position.x - pointA.position.x);
                float distanceB = Mathf.Abs(rb.position.x - pointB.position.x);
                returnTarget = distanceA <= distanceB ? pointA : pointB;
                break;
        }

        UpdateStateIndicator();
        Debug.Log("Gozcu -> " + newState.ToString().ToUpper());

        string eventType = "";
        switch (newState)
        {
            case EnemyState.Alert:
                eventType = "DUSMAN_ALGILADI";
                break;
            case EnemyState.Chase:
                eventType = "KOVALAMA_BASLADI";
                break;
            case EnemyState.Search:
                eventType = "OYUNCU_KAYBEDILDI";
                break;
            case EnemyState.Return:
                if (previousState == EnemyState.Search &&
                    (playerDeath == null || !playerDeath.IsDead))
                {
                    eventType = "KACIS_BASARILI";
                }
                break;
        }

        if (eventType != "" && telemetry != null)
        {
            telemetry.RecordEnemyEvent(
                eventType,
                gameObject.name,
                newState.ToString(),
                transform.position,
                activeEncounterId,
                director != null ? director.CurrentProfileName : "NORMAL"
            );
        }

        // Gercekten arama tamamlandiysa bir kacis sonucu olusur.
        if (newState == EnemyState.Return &&
            previousState == EnemyState.Search &&
            (playerDeath == null || !playerDeath.IsDead))
        {
            FinishEncounter(NemesisDirector.EncounterOutcome.PlayerEscaped);
        }
        else if (newState == EnemyState.Patrol &&
                 previousState == EnemyState.Alert)
        {
            // Uyari sirasinda gozden kaybolma: kovalamaca baslamadi.
            FinishEncounter(NemesisDirector.EncounterOutcome.Interrupted);
        }
    }

    private void EnsureEncounter()
    {
        if (string.IsNullOrEmpty(activeEncounterId))
            activeEncounterId = Guid.NewGuid().ToString("N");
    }

    private void FinishEncounter(NemesisDirector.EncounterOutcome outcome)
    {
        if (string.IsNullOrEmpty(activeEncounterId))
            return;

        if (director != null)
            director.ReportEncounterResult(gameObject.name, activeEncounterId, outcome);

        activeEncounterId = "";
    }

    private void UpdateStateIndicator()
    {
        if (warningIcon == null)
            return;

        bool visible = currentState == EnemyState.Alert ||
                       currentState == EnemyState.Chase ||
                       currentState == EnemyState.Search;

        warningIcon.SetActive(visible && !levelCompleted);

        if (warningText == null || !visible)
            return;

        switch (currentState)
        {
            case EnemyState.Alert:
                warningText.text = "!";
                warningText.color = Color.yellow;
                break;
            case EnemyState.Chase:
                warningText.text = "!";
                warningText.color = Color.red;
                break;
            case EnemyState.Search:
                warningText.text = "?";
                warningText.color = Color.cyan;
                break;
        }
    }

    public void StopForLevelComplete()
    {
        if (levelCompleted)
            return;

        levelCompleted = true;
        FinishEncounter(NemesisDirector.EncounterOutcome.Interrupted);

        if (warningIcon != null)
            warningIcon.SetActive(false);

        rb.linearVelocity = Vector2.zero;
        enabled = false;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (levelCompleted || !other.CompareTag("Player"))
            return;

        PlayerDeath death = other.GetComponent<PlayerDeath>();
        if (death == null)
            return;

        // Devriye durumunda fiziksel temas da bir karsilasmadir.
        EnsureEncounter();

        if (!death.TryKill("Enemy:" + gameObject.name, activeEncounterId))
            return;

        if (telemetry != null)
        {
            telemetry.RecordEnemyEvent(
                "DUSMAN_TEMASI",
                gameObject.name,
                currentState.ToString(),
                transform.position,
                activeEncounterId,
                director != null ? director.CurrentProfileName : "NORMAL"
            );
        }

        FinishEncounter(NemesisDirector.EncounterOutcome.EnemyKilledPlayer);
        ChangeState(EnemyState.Return);
    }

    void OnDrawGizmosSelected()
    {
        if (pointA != null && pointB != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(pointA.position, pointB.position);
            Gizmos.DrawSphere(pointA.position, 0.08f);
            Gizmos.DrawSphere(pointB.position, 0.08f);
        }

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, Application.isPlaying ? effectiveDetectionRange : detectionRange);

        Collider2D collider = GetComponent<Collider2D>();
        if (collider != null)
        {
            float probeX = transform.position.x +
                facingDirection * (collider.bounds.extents.x + edgeLookAhead);
            Vector3 start = new Vector3(
                probeX,
                transform.position.y + groundRayStartYOffset,
                transform.position.z
            );

            Gizmos.color = Color.green;
            Gizmos.DrawLine(start, start + Vector3.down * groundRayLength);
        }
    }
}