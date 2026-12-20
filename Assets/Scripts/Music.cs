using System.Collections;
using UnityEngine;

public class Music : MonoBehaviour
{
    public AudioClip GameMusic;
    public AudioClip MenuMusic;
    
    public AudioSource CurrentSource;
    public AudioSource IncomingSource;

    private float fadeDurationInSeconds = 2f;
    private float maximumVolume = 0.4f;

    // Game music position kept across scene reloads between rounds || 라운드 사이 씬 재로드에도 이어지도록 게임 음악 재생 위치를 보관
    private static float savedGameMusicTime = 0f;

    // Reset at the start of every Play session (Domain Reload is off) || 플레이 세션마다 초기화 (도메인 리로드가 꺼져 있음)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStaticsOnPlay() { savedGameMusicTime = 0f; }

    public void Awake()
    {
        CurrentSource.loop = true;
        IncomingSource.loop = true;
        CurrentSource.volume = maximumVolume;
    }
    
    public void PlayMenuMusic()
    {
        if (CurrentSource.clip == null)
        {
            CurrentSource.clip = MenuMusic;
            CurrentSource.Play();
            return;
        }

        if (CurrentSource.clip == MenuMusic)
        {
            return;
        }
        StartCoroutine(routine:CrossFade(MenuMusic));
    }
    
    public void PlayGameMusic()
    {
        if (CurrentSource.clip == GameMusic)
            return;

        if (CurrentSource.clip == null && savedGameMusicTime > 0f)
        {
            // New round: pick the game music up where the last round left it || 새 라운드: 지난 라운드에서 멈춘 곳부터 이어서 재생
            CurrentSource.clip = GameMusic;
            CurrentSource.time = Mathf.Min(savedGameMusicTime, GameMusic.length - 0.1f);
            CurrentSource.Play();
            return;
        }

        StartCoroutine(routine:CrossFade(GameMusic));
    }

    public void OnDestroy()
    {
        if (CurrentSource == null)
            return;

        if (CurrentSource.clip == GameMusic && CurrentSource.isPlaying)
            savedGameMusicTime = CurrentSource.time;
        else if (CurrentSource.clip == MenuMusic)
            savedGameMusicTime = 0f;
    }

    public IEnumerator CrossFade(AudioClip newClip)
    {
        IncomingSource.clip = newClip;
        IncomingSource.volume = 0f;
        IncomingSource.Play();

        float elapsedTimeInSeconds = 0f;

        while (elapsedTimeInSeconds < fadeDurationInSeconds)
        {
            elapsedTimeInSeconds += Time.deltaTime;
            float percentTime = elapsedTimeInSeconds / fadeDurationInSeconds;
            
            CurrentSource.volume = maximumVolume * (1 - percentTime);
            IncomingSource.volume = maximumVolume * percentTime;
            
            yield return null;
        }
        CurrentSource.Stop();
        CurrentSource.volume = maximumVolume;
        (CurrentSource, IncomingSource) = (IncomingSource, CurrentSource);
    }
}

