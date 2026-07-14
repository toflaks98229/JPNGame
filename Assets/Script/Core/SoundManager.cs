using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 게임의 모든 사운드(BGM, SFX)를 관리하는 싱글톤 클래스입니다.
/// 오디오 클립을 Dictionary로 관리하거나 Resources 폴더에서 로드할 수 있습니다.
/// </summary>
public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance;

    [Header("Audio Sources")]
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Volume Settings")]
    [Range(0f, 1f)] public float masterVolume = 1f;
    [Range(0f, 1f)] public float sfxVolume = 1f;
    [Range(0f, 1f)] public float bgmVolume = 1f;

    // 간단한 클립 관리용 딕셔너리 (필요 시 ScriptableObject로 분리 가능)
    private Dictionary<string, AudioClip> audioClips = new Dictionary<string, AudioClip>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadAllClips(); // Resources 폴더 등에서 로드
        }
        else Destroy(gameObject);
    }

    private void LoadAllClips()
    {
        // 예: Resources/Audio 폴더의 모든 클립 로드
        var clips = UnityEngine.Resources.LoadAll<AudioClip>("Audio");
        foreach (var clip in clips)
        {
            audioClips[clip.name] = clip;
        }
    }

    public void PlaySFX(string clipName, float pitch = 1f)
    {
        if (audioClips.TryGetValue(clipName, out AudioClip clip))
        {
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, sfxVolume * masterVolume);
        }
        else Debug.LogWarning($"[SoundManager] Missing Clip: {clipName}");
    }

    public void PlayBGM(string clipName)
    {
        if (audioClips.TryGetValue(clipName, out AudioClip clip))
        {
            if (bgmSource.clip == clip) return; // 이미 재생 중이면 무시
            bgmSource.clip = clip;
            bgmSource.volume = bgmVolume * masterVolume;
            bgmSource.loop = true;
            bgmSource.Play();
        }
    }
}