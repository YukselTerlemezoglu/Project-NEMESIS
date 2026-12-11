using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

[Serializable]
public class DeathEventData
{
    public int attemptNumber;
    public string reason;
    public string encounterId;
    public string timeUtc;
    public Vector3 position;
    public float attemptDurationSeconds;
    public float sessionTimeSeconds;
}

[Serializable]
public class EnemyEventData
{
    public string eventType;
    public string enemyId;
    public string enemyState;
    public string encounterId;
    public string adaptiveProfile;
    public string timeUtc;
    public int attemptNumber;
    public Vector3 position;
    public float attemptDurationSeconds;
    public float sessionTimeSeconds;
}

[Serializable]
public class DirectorDecisionData
{
    public string timeUtc;
    public int attemptNumber;
    public string enemyId;
    public string profile;
    public string reason;
    public int completedEncounters;
    public int enemyDeaths;
    public int escapes;
    public float chaseSpeed;
    public float detectionRange;
    public float alertDuration;
    public float sessionTimeSeconds;
}

[Serializable]
public class SessionData
{
    public string sessionId;
    public string startedUtc;
    public string finishedUtc;
    public string lastSavedUtc;

    public int attemptsStarted;
    public int totalDeaths;
    public float totalPlayTimeSeconds;

    public bool levelCompleted;
    public int attemptsToFinish;
    public float completedAttemptSeconds;

    public List<DeathEventData> deaths = new List<DeathEventData>();
    public List<EnemyEventData> enemyEvents = new List<EnemyEventData>();
    public List<DirectorDecisionData> directorDecisions = new List<DirectorDecisionData>();
}

public class GameTelemetry : MonoBehaviour
{
    public int TotalDeaths => session == null ? 0 : session.totalDeaths;
    public int CurrentAttempt => session == null ? 1 : session.attemptsStarted;
    public bool IsLevelCompleted => session != null && session.levelCompleted;

    public float CurrentAttemptSeconds =>
        session == null ? 0f :
        session.levelCompleted
            ? session.completedAttemptSeconds
            : Time.realtimeSinceStartup - attemptStart;

    private SessionData session;
    private float sessionStart;
    private float attemptStart;
    private string jsonPath;
    private string csvPath;
    private bool csvReady;

    // Turkce Excel icin ondalik virgul ve noktalivirgul ayrac.
    private static readonly CultureInfo TrCulture =
        CultureInfo.GetCultureInfo("tr-TR");

    private static readonly UTF8Encoding CsvEncoding = new UTF8Encoding(true);

    void Awake()
    {
        DateTime now = DateTime.UtcNow;
        session = new SessionData
        {
            sessionId = Guid.NewGuid().ToString("N"),
            startedUtc = now.ToString("o"),
            attemptsStarted = 1
        };

        sessionStart = Time.realtimeSinceStartup;
        attemptStart = sessionStart;

        string folder = Path.Combine(Application.persistentDataPath, "Telemetry");
        string name = "session_" + now.ToString("yyyyMMdd_HHmmss") +
                      "_" + session.sessionId.Substring(0, 8);
        jsonPath = Path.Combine(folder, name + ".json");
        csvPath = Path.Combine(folder, name + ".csv");

        try
        {
            Directory.CreateDirectory(folder);

            string header =
                "OturumID;TarihSaatUTC;Olay;DenemeNo;OlumNedeni;" +
                "X;Y;DenemeSuresiSn;OturumSuresiSn;" +
                "DusmanID;DusmanDurumu;KarsilasmaID;AdaptasyonProfili;" +
                "TakipHizi;AlgilamaMenzili;TepkiSuresiSn;KararNedeni";

            File.WriteAllText(csvPath, header + Environment.NewLine, CsvEncoding);
            csvReady = true;
        }
        catch (Exception e)
        {
            csvReady = false;
            Debug.LogError("Telemetri klasoru/CSV olusturma hatasi: " + e.Message);
        }

        SaveJson();
        Debug.Log("JSON dosyasi: " + jsonPath);
        if (csvReady)
            Debug.Log("CSV dosyasi: " + csvPath);
    }

    public void RecordDeath(string reason, Vector3 position, string encounterId = "")
    {
        if (session == null || session.levelCompleted)
            return;

        float now = Time.realtimeSinceStartup;
        DeathEventData death = new DeathEventData
        {
            attemptNumber = session.attemptsStarted,
            reason = reason,
            encounterId = encounterId,
            timeUtc = DateTime.UtcNow.ToString("o"),
            position = position,
            attemptDurationSeconds = now - attemptStart,
            sessionTimeSeconds = now - sessionStart
        };

        session.deaths.Add(death);
        session.totalDeaths = session.deaths.Count;
        SaveJson();

        string enemyId = "";
        if (!string.IsNullOrEmpty(reason) &&
            reason.StartsWith("Enemy:", StringComparison.Ordinal))
            enemyId = reason.Substring("Enemy:".Length);

        AppendCsv("OLUM", death.attemptNumber, reason, death.position,
            death.attemptDurationSeconds, death.sessionTimeSeconds, death.timeUtc,
            enemyId: enemyId, encounterId: death.encounterId);

        Debug.Log("Telemetri: Olum " + session.totalDeaths +
                  " | Deneme " + death.attemptNumber + " | Sebep: " + reason);
    }

    public void BeginNextAttempt()
    {
        if (session == null || session.levelCompleted)
            return;

        session.attemptsStarted++;
        attemptStart = Time.realtimeSinceStartup;
        SaveJson();
    }

    public void RecordLevelComplete()
    {
        if (session == null || session.levelCompleted)
            return;

        float now = Time.realtimeSinceStartup;
        session.levelCompleted = true;
        session.attemptsToFinish = session.attemptsStarted;
        session.completedAttemptSeconds = now - attemptStart;
        SaveJson();

        AppendCsv("BOLUM_TAMAMLANDI", session.attemptsToFinish, "",
            transform.position, session.completedAttemptSeconds,
            now - sessionStart, DateTime.UtcNow.ToString("o"));

        Debug.Log("Bolum tamamlandi! Deneme: " + session.attemptsToFinish);
    }

    public void RecordEnemyEvent(
        string eventType, string enemyId, string enemyState,
        Vector3 position, string encounterId = "", string adaptiveProfile = "")
    {
        if (session == null || session.levelCompleted)
            return;

        float now = Time.realtimeSinceStartup;
        EnemyEventData e = new EnemyEventData
        {
            eventType = eventType,
            enemyId = enemyId,
            enemyState = enemyState,
            encounterId = encounterId,
            adaptiveProfile = adaptiveProfile,
            timeUtc = DateTime.UtcNow.ToString("o"),
            attemptNumber = session.attemptsStarted,
            position = position,
            attemptDurationSeconds = now - attemptStart,
            sessionTimeSeconds = now - sessionStart
        };

        session.enemyEvents.Add(e);
        SaveJson();

        AppendCsv(e.eventType, e.attemptNumber, "", e.position,
            e.attemptDurationSeconds, e.sessionTimeSeconds, e.timeUtc,
            enemyId: e.enemyId, enemyState: e.enemyState,
            encounterId: e.encounterId, profile: e.adaptiveProfile);

        Debug.Log("Dusman telemetrisi: " + eventType + " | " + enemyId);
    }

    public void RecordDirectorDecision(
        string profile, string reason, string enemyId,
        int completedEncounters, int enemyDeaths, int escapes,
        float chaseSpeed, float detectionRange, float alertDuration)
    {
        if (session == null || session.levelCompleted)
            return;

        float now = Time.realtimeSinceStartup;
        DirectorDecisionData decision = new DirectorDecisionData
        {
            timeUtc = DateTime.UtcNow.ToString("o"),
            attemptNumber = session.attemptsStarted,
            enemyId = enemyId,
            profile = profile,
            reason = reason,
            completedEncounters = completedEncounters,
            enemyDeaths = enemyDeaths,
            escapes = escapes,
            chaseSpeed = chaseSpeed,
            detectionRange = detectionRange,
            alertDuration = alertDuration,
            sessionTimeSeconds = now - sessionStart
        };

        session.directorDecisions.Add(decision);
        SaveJson();

        AppendCsv("DIRECTOR_KARAR", decision.attemptNumber, "", transform.position,
            now - attemptStart, decision.sessionTimeSeconds, decision.timeUtc,
            enemyId: decision.enemyId, enemyState: decision.profile,
            profile: decision.profile,
            chaseSpeed: decision.chaseSpeed.ToString("F2", TrCulture),
            detectionRange: decision.detectionRange.ToString("F2", TrCulture),
            alertDuration: decision.alertDuration.ToString("F2", TrCulture),
            decisionReason: decision.reason);
    }

    private void AppendCsv(
        string eventType, int attemptNumber, string reason, Vector3 position,
        float attemptSeconds, float sessionSeconds, string timeUtc,
        string enemyId = "", string enemyState = "", string encounterId = "",
        string profile = "", string chaseSpeed = "", string detectionRange = "",
        string alertDuration = "", string decisionReason = "")
    {
        if (!csvReady)
            return;

        string line = string.Join(";", new[]
        {
            CsvField(session.sessionId),
            CsvField(timeUtc),
            CsvField(eventType),
            attemptNumber.ToString(CultureInfo.InvariantCulture),
            CsvField(reason),
            position.x.ToString("F2", TrCulture),
            position.y.ToString("F2", TrCulture),
            attemptSeconds.ToString("F2", TrCulture),
            sessionSeconds.ToString("F2", TrCulture),
            CsvField(enemyId),
            CsvField(enemyState),
            CsvField(encounterId),
            CsvField(profile),
            chaseSpeed,
            detectionRange,
            alertDuration,
            CsvField(decisionReason)
        });

        try
        {
            File.AppendAllText(csvPath, line + Environment.NewLine, CsvEncoding);
        }
        catch (Exception e)
        {
            Debug.LogError("CSV yazma hatasi: " + e.Message);
        }
    }

    private static string CsvField(string value)
    {
        if (value == null)
            value = "";

        string trimmed = value.TrimStart();
        if (trimmed.Length > 0 && "=+-@".IndexOf(trimmed[0]) >= 0)
            value = "'" + value;

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    private void SaveJson()
    {
        if (session == null || string.IsNullOrEmpty(jsonPath))
            return;

        session.lastSavedUtc = DateTime.UtcNow.ToString("o");
        session.totalPlayTimeSeconds = Time.realtimeSinceStartup - sessionStart;

        try
        {
            File.WriteAllText(jsonPath, JsonUtility.ToJson(session, true));
        }
        catch (Exception e)
        {
            Debug.LogError("JSON kayit hatasi: " + e.Message);
        }
    }

    void OnApplicationQuit()
    {
        if (session == null)
            return;

        session.finishedUtc = DateTime.UtcNow.ToString("o");
        SaveJson();
    }
}