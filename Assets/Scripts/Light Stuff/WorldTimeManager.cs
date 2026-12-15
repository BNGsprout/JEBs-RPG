using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public enum TimeOfDayPhase
{
    Day,
    Night
}

public class WorldTimeManager : MonoBehaviour
{
    public static WorldTimeManager Instance { get; private set; }

    [Header("Cycle Length")]
    [Tooltip("Real-world minutes for a full 24-hour in-game day")]
    [SerializeField] private float fullDayDurationMinutes = 10f;
    [SerializeField] [Range(0f, 24f)] private float startHour = 8f;

    [Header("Day / Night Thresholds (24-Hour Clock)")]
    [SerializeField] [Range(0f, 24f)] private float dayStartHour = 6f;
    [SerializeField] [Range(0f, 24f)] private float nightStartHour = 20f;

    [Header("2D Lighting")]
    [SerializeField] private Light2D globalLight;
    [SerializeField] private Gradient lightColorGradient;
    [SerializeField] private AnimationCurve lightIntensityCurve = AnimationCurve.EaseInOut(0f, 0.35f, 0.5f, 1f);

    public float CurrentHour { get; private set; }
    public float NormalizedTime => CurrentHour / 24f;
    public TimeOfDayPhase CurrentPhase { get; private set; }
    public bool IsNight => CurrentPhase == TimeOfDayPhase.Night;

    public event Action<TimeOfDayPhase> OnPhaseChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        CurrentHour = startHour;
        CurrentPhase = CalculatePhase(CurrentHour);
        ApplyLighting();
    }

    private void Update()
    {
        float hoursPerSecond = 24f / (fullDayDurationMinutes * 60f);
        CurrentHour = (CurrentHour + hoursPerSecond * Time.deltaTime) % 24f;

        ApplyLighting();

        TimeOfDayPhase newPhase = CalculatePhase(CurrentHour);
        if (newPhase != CurrentPhase)
        {
            CurrentPhase = newPhase;
            OnPhaseChanged?.Invoke(CurrentPhase);
        }
    }

    private TimeOfDayPhase CalculatePhase(float hour)
    {
        bool isDay = hour >= dayStartHour && hour < nightStartHour;
        return isDay ? TimeOfDayPhase.Day : TimeOfDayPhase.Night;
    }

    private void ApplyLighting()
    {
        if (globalLight == null) return;

        float t = NormalizedTime;
        if (lightColorGradient != null)
        {
            globalLight.color = lightColorGradient.Evaluate(t);
        }
        globalLight.intensity = lightIntensityCurve.Evaluate(t);
    }
}
