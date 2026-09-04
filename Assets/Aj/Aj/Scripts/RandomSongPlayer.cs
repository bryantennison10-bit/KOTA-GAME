using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class RandomSongPlayer : MonoBehaviour
{
    [Header("Song Settings")]
    public AudioClip[] songs; // Yaha apne songs drag karein Inspector mein
    public AudioSource audioSource; // AudioSource component
    
    private List<int> playedSongs = new List<int>(); // Already played songs track karne ke liye
    
    // Start is called before the first frame update
    void Start()
    {
        // Agar AudioSource nahi hai to add kar do
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        
        // Pehla song play karo
        PlayRandomSong();
    }

    // Update is called once per frame
    void Update()
    {
        // Jab current song khatam ho jaye, next song play karo
        if (!audioSource.isPlaying && songs.Length > 0)
        {
            PlayRandomSong();
        }
    }
    
    // Random song play karne ka function
    public void PlayRandomSong()
    {
        if (songs.Length == 0)
        {
            Debug.LogWarning("Koi songs nahi hain! Inspector mein songs add karein.");
            return;
        }
        
        // Agar saare songs play ho gaye hain, list clear kar do
        if (playedSongs.Count >= songs.Length)
        {
            playedSongs.Clear();
        }
        
        int randomIndex;
        do
        {
            randomIndex = Random.Range(0, songs.Length);
        }
        while (playedSongs.Contains(randomIndex) && playedSongs.Count < songs.Length);
        
        // Song play karo
        audioSource.clip = songs[randomIndex];
        audioSource.Play();
        
        // Played songs list mein add karo
        playedSongs.Add(randomIndex);
        
        Debug.Log("Ab chal raha hai: " + songs[randomIndex].name);
    }
    
    // Next song manually play karne ke liye
    public void SkipToNextSong()
    {
        audioSource.Stop();
        PlayRandomSong();
    }
}
