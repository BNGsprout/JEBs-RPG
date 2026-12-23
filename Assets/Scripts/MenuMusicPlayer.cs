using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class MenuMusicPlayer : MonoBehaviour
{
    [Header("Playlist Settings")]
    [Tooltip("Add as many menu tracks as you want here.")]
    [SerializeField] private List<AudioClip> songs = new List<AudioClip>();

    [Tooltip("Seconds to wait after a song finishes before starting the next one.")]
    [SerializeField] private float delayBetweenSongs = 3f;

    [Tooltip("Avoid playing the exact same track twice in a row.")]
    [SerializeField] private bool preventImmediateRepeat = true;

    private AudioSource audioSource;
    private int lastPlayedIndex = -1;
    private Coroutine musicRoutine;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        // Disable built-in loop so we can detect when the track ends
        audioSource.loop = false;
        audioSource.playOnAwake = false;
    }

    private void OnEnable()
    {
        if (songs != null && songs.Count > 0)
        {
            musicRoutine = StartCoroutine(PlayMusicLoop());
        }
    }

    private void OnDisable()
    {
        if (musicRoutine != null)
        {
            StopCoroutine(musicRoutine);
            musicRoutine = null;
        }
    }

    private IEnumerator PlayMusicLoop()
    {
        while (true)
        {
            int nextIndex = GetNextSongIndex();
            AudioClip chosenClip = songs[nextIndex];

            if (chosenClip != null)
            {
                audioSource.clip = chosenClip;
                audioSource.Play();
                lastPlayedIndex = nextIndex;

                // Wait until the song finishes playing
                yield return new WaitWhile(() => audioSource.isPlaying);
            }

            // Wait for the customizable delay before picking the next track
            if (delayBetweenSongs > 0f)
            {
                yield return new WaitForSecondsRealtime(delayBetweenSongs);
            }
            else
            {
                yield return null;
            }
        }
    }

    private int GetNextSongIndex()
    {
        if (songs.Count == 1)
        {
            return 0;
        }

        int newIndex = Random.Range(0, songs.Count);

        if (preventImmediateRepeat && newIndex == lastPlayedIndex)
        {
            // Shift to the next track in the list to avoid repeating
            newIndex = (newIndex + 1) % songs.Count;
        }

        return newIndex;
    }
}
