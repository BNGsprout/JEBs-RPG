using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[System.Serializable]
public class NavMeshBiomeTrackPool
{
    [Tooltip("Must match the exact name in Navigation > Areas")]
    public string navMeshAreaName;
    public List<AudioClip> tracks;

    [HideInInspector] public int areaMask;
}

public class NavMeshBiomeMusicManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private List<NavMeshBiomeTrackPool> biomePools;

    [Header("NavMesh Sampling")]
    [SerializeField] private float sampleRadius = 1.5f;
    [SerializeField] private float checkInterval = 0.5f;
    [SerializeField] private float borderStabilityDelay = 2.0f;

    [Header("Minecraft Music Timing (Seconds)")]
    [SerializeField] private float minSilenceDuration = 60f;
    [SerializeField] private float maxSilenceDuration = 240f;
    [SerializeField] private float fadeDuration = 3f;
    [SerializeField] [Range(0f, 1f)] private float maxVolume = 0.6f;

    private AudioSource musicSource;
    private Dictionary<int, NavMeshBiomeTrackPool> maskToBiomeMap;

    private NavMeshBiomeTrackPool confirmedBiome;
    private NavMeshBiomeTrackPool pendingBiome;
    private AudioClip lastPlayedClip;

    private float checkTimer;
    private float stabilityTimer;
    private float silenceTimer;
    private bool isFading;

    private void Awake()
    {
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = false;
        musicSource.playOnAwake = false;

        BuildAreaLookup();
        ResetSilenceTimer();
    }

    private void BuildAreaLookup()
    {
        maskToBiomeMap = new Dictionary<int, NavMeshBiomeTrackPool>();

        foreach (var pool in biomePools)
        {
            int areaIndex = NavMesh.GetAreaFromName(pool.navMeshAreaName);
            if (areaIndex == -1)
            {
                Debug.LogWarning($"[MusicManager] NavMesh Area '{pool.navMeshAreaName}' not found. Check Navigation > Areas.");
                continue;
            }

            pool.areaMask = 1 << areaIndex;
            maskToBiomeMap[pool.areaMask] = pool;
        }
    }

    private void Update()
    {
        if (player == null) return;

        checkTimer -= Time.deltaTime;
        if (checkTimer <= 0f)
        {
            checkTimer = checkInterval;
            SamplePlayerBiome();
        }

        if (!musicSource.isPlaying && !isFading && confirmedBiome != null)
        {
            silenceTimer -= Time.deltaTime;
            if (silenceTimer <= 0f)
            {
                PlayNextTrack();
            }
        }
    }

    private void SamplePlayerBiome()
    {
        if (!NavMesh.SamplePosition(player.position, out NavMeshHit hit, sampleRadius, NavMesh.AllAreas))
            return;

        if (!maskToBiomeMap.TryGetValue(hit.mask, out NavMeshBiomeTrackPool detectedBiome))
            return;

        if (detectedBiome == confirmedBiome)
        {
            pendingBiome = null;
            stabilityTimer = 0f;
            return;
        }

        if (detectedBiome != pendingBiome)
        {
            pendingBiome = detectedBiome;
            stabilityTimer = borderStabilityDelay;
        }
        else
        {
            stabilityTimer -= checkInterval;
            if (stabilityTimer <= 0f)
            {
                ConfirmBiomeChange(detectedBiome);
            }
        }
    }

    private void ConfirmBiomeChange(NavMeshBiomeTrackPool newBiome)
    {
        confirmedBiome = newBiome;
        pendingBiome = null;

        // If silence is currently active, shorten the remaining wait when discovering a new biome
        if (!musicSource.isPlaying && !isFading)
        {
            silenceTimer = Mathf.Min(silenceTimer, Random.Range(4f, 12f));
        }
    }

    private void PlayNextTrack()
    {
        if (confirmedBiome.tracks == null || confirmedBiome.tracks.Count == 0)
            return;

        AudioClip chosenClip = confirmedBiome.tracks[Random.Range(0, confirmedBiome.tracks.Count)];

        if (confirmedBiome.tracks.Count > 1)
        {
            while (chosenClip == lastPlayedClip)
            {
                chosenClip = confirmedBiome.tracks[Random.Range(0, confirmedBiome.tracks.Count)];
            }
        }

        lastPlayedClip = chosenClip;
        StartCoroutine(FadeInAndPlay(chosenClip));
        ResetSilenceTimer();
    }

    private IEnumerator FadeInAndPlay(AudioClip clip)
    {
        isFading = true;
        musicSource.clip = clip;
        musicSource.volume = 0f;
        musicSource.Play();

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            musicSource.volume = Mathf.Lerp(0f, maxVolume, elapsed / fadeDuration);
            yield return null;
        }

        musicSource.volume = maxVolume;
        isFading = false;
    }

    private void ResetSilenceTimer()
    {
        silenceTimer = Random.Range(minSilenceDuration, maxSilenceDuration);
    }
}
