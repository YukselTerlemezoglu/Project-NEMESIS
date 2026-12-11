using UnityEngine;
using TMPro;

public class HUDController : MonoBehaviour
{
    public GameTelemetry telemetry;
    public TMP_Text statsText;

    void Update()
    {
        if (telemetry == null || statsText == null)
            return;

        statsText.text =
            $"OLUM: {telemetry.TotalDeaths}\n" +
            $"DENEME: {telemetry.CurrentAttempt}\n" +
            $"SURE: {telemetry.CurrentAttemptSeconds:F1} sn";
    }
}