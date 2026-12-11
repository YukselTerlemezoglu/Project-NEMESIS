using System;
using System.Collections.Generic;
using UnityEngine;

// Kural tabanli adaptasyon. Makine ogrenmesi modeli degildir.
public class NemesisDirector : MonoBehaviour
{
    public enum DifficultyProfile
    {
        Destek,
        Normal,
        MeydanOkuma
    }

    public enum EncounterOutcome
    {
        EnemyKilledPlayer,
        PlayerEscaped,
        Interrupted
    }

    [Header("Referanslar")]
    [SerializeField] private EnemyPatrol gozcu;
    [SerializeField] private GameTelemetry telemetry;

    [Header("Karar Kurallari")]
    [SerializeField, Min(3)] private int minimumCompletedEncounters = 3;
    [SerializeField, Min(3)] private int windowSize = 5;
    [SerializeField, Min(1)] private int deathsForSupport = 2;
    [SerializeField, Min(1)] private int escapesForChallenge = 4;

    [Header("Destek Profili")]
    [SerializeField, Range(0.5f, 1f)] private float supportChaseMultiplier = 0.90f;
    [SerializeField, Range(0.5f, 1f)] private float supportDetectionMultiplier = 0.90f;
    [SerializeField, Range(1f, 1.5f)] private float supportAlertMultiplier = 1.20f;

    [Header("Meydan Okuma Profili")]
    [SerializeField, Range(1f, 1.2f)] private float challengeChaseMultiplier = 1.10f;
    [SerializeField, Range(1f, 1.2f)] private float challengeDetectionMultiplier = 1.10f;
    [SerializeField, Range(0.75f, 1f)] private float challengeAlertMultiplier = 0.85f;

    private struct CompletedEncounter
    {
        public string enemyId;
        public EncounterOutcome outcome;
    }

    private readonly List<CompletedEncounter> results = new List<CompletedEncounter>();
    private readonly HashSet<string> processedEncounterIds = new HashSet<string>();

    private DifficultyProfile profile = DifficultyProfile.Normal;
    private int observedAttempt;
    private bool initialized;

    public string CurrentProfileName => profile.ToString().ToUpperInvariant();

    void Start()
    {
        if (gozcu == null)
            gozcu = FindFirstObjectByType<EnemyPatrol>();

        if (telemetry == null)
            telemetry = FindFirstObjectByType<GameTelemetry>();

        if (gozcu == null || telemetry == null)
        {
            Debug.LogError("NEMESIS Director: Gozcu veya GameTelemetry bulunamadi.");
            enabled = false;
            return;
        }

        // Her Play oturumu eskilerden bagimsiz olarak NORMAL baslar.
        observedAttempt = telemetry.CurrentAttempt;
        profile = DifficultyProfile.Normal;
        ApplyProfile("Yeni oturum: onceki CSV dosyalari kullanilmiyor.");
        initialized = true;
    }

    void Update()
    {
        if (!initialized || telemetry.IsLevelCompleted)
            return;

        // Respawn, GameTelemetry.BeginNextAttempt() ile deneme sayisini arttirir.
        // Profil ancak bundan sonra degisir, kovalamacanin ortasinda degil.
        int attempt = telemetry.CurrentAttempt;
        if (attempt == observedAttempt)
            return;

        observedAttempt = attempt;
        EvaluateForNewAttempt();
    }

    public void ReportEncounterResult(
        string enemyId, string encounterId, EncounterOutcome outcome)
    {
        if (!initialized || string.IsNullOrEmpty(encounterId))
            return;

        // Ayni karsilasma birden cok olay uretse bile tek sonuc sayilir.
        if (!processedEncounterIds.Add(encounterId))
            return;

        if (outcome == EncounterOutcome.Interrupted)
            return;

        results.Add(new CompletedEncounter
        {
            enemyId = enemyId,
            outcome = outcome
        });

        while (results.Count > Mathf.Max(3, windowSize))
            results.RemoveAt(0);

        Debug.Log("NEMESIS: Karsilasma sonucu = " + outcome +
                  " | Toplam sonuc = " + results.Count);
    }

    private void EvaluateForNewAttempt()
    {
        int deaths = 0;
        int escapes = 0;
        for (int i = 0; i < results.Count; i++)
        {
            if (results[i].outcome == EncounterOutcome.EnemyKilledPlayer)
                deaths++;
            else if (results[i].outcome == EncounterOutcome.PlayerEscaped)
                escapes++;
        }

        int window = Mathf.Max(3, windowSize);
        int minimum = Mathf.Clamp(minimumCompletedEncounters, 3, window);
        DifficultyProfile next = DifficultyProfile.Normal;
        string reason;

        if (results.Count < minimum)
        {
            reason = "Yetersiz veri: en az " + minimum + " tamamlanmis karsilasma gerekli.";
        }
        else if (deaths >= deathsForSupport)
        {
            next = DifficultyProfile.Destek;
            reason = "Son " + results.Count + " karsilasmada " + deaths + " dusman olumu.";
        }
        else if (results.Count >= window && deaths == 0 && escapes >= escapesForChallenge)
        {
            next = DifficultyProfile.MeydanOkuma;
            reason = "Son " + results.Count + " karsilasmada " + escapes + " kacis, sifir dusman olumu.";
        }
        else
        {
            reason = "Guncel sonuclara gore standart zorluk uygun.";
        }

        profile = next;
        ApplyProfile(reason);
    }

    private void ApplyProfile(string reason)
    {
        float chaseMult = 1f;
        float detectionMult = 1f;
        float alertMult = 1f;

        switch (profile)
        {
            case DifficultyProfile.Destek:
                chaseMult = supportChaseMultiplier;
                detectionMult = supportDetectionMultiplier;
                alertMult = supportAlertMultiplier;
                break;
            case DifficultyProfile.MeydanOkuma:
                chaseMult = challengeChaseMultiplier;
                detectionMult = challengeDetectionMultiplier;
                alertMult = challengeAlertMultiplier;
                break;
        }

        gozcu.ApplyAdaptiveTuning(chaseMult, detectionMult, alertMult);

        int deaths = 0;
        int escapes = 0;
        foreach (CompletedEncounter result in results)
        {
            if (result.outcome == EncounterOutcome.EnemyKilledPlayer)
                deaths++;
            else if (result.outcome == EncounterOutcome.PlayerEscaped)
                escapes++;
        }

        telemetry.RecordDirectorDecision(
            CurrentProfileName, reason, gozcu.gameObject.name,
            results.Count, deaths, escapes,
            gozcu.EffectiveChaseSpeed,
            gozcu.EffectiveDetectionRange,
            gozcu.EffectiveAlertDuration
        );

        Debug.Log("NEMESIS PROFIL: " + CurrentProfileName + " | " + reason);
    }
}