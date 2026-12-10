using UnityEngine;

namespace SpaceEscape.Core
{
    /// <summary>
    /// Gestor persistente de música (con selección aleatoria de pistas en nivel) y efectos de sonido.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Música")]
        [SerializeField] private AudioClip titleMusic;
        [SerializeField] private AudioClip[] levelMusicTracks;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.55f;

        [Header("SFX Mecánicas")]
        [SerializeField] private AudioClip jumpClip;
        [SerializeField] private AudioClip landClip;
        [SerializeField] private AudioClip flightClip;
        [SerializeField] private AudioClip shieldClip;
        [SerializeField] private AudioClip impact1Clip;
        [SerializeField] private AudioClip impact2Clip;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.8f;

        private AudioSource _musicSource;
        private AudioSource _sfxSource;
        private AudioSource _flightLoopSource;

        private bool _playingLevelPlaylist;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = false;
            _musicSource.playOnAwake = false;
            _musicSource.volume = musicVolume;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.loop = false;
            _sfxSource.playOnAwake = false;
            _sfxSource.volume = sfxVolume;

            _flightLoopSource = gameObject.AddComponent<AudioSource>();
            _flightLoopSource.loop = true;
            _flightLoopSource.playOnAwake = false;
            _flightLoopSource.volume = sfxVolume * 0.65f;
        }

        private void Update()
        {
            // Al terminar una pista de nivel, reproduce otra aleatoriamente (cumple GDD)
            if (_playingLevelPlaylist && !_musicSource.isPlaying && levelMusicTracks != null && levelMusicTracks.Length > 0)
            {
                PlayRandomLevelMusic();
            }
        }

        public void PlayTitleMusic()
        {
            _playingLevelPlaylist = false;
            SetFlightLoop(false);
            if (titleMusic == null) return;
            if (_musicSource.clip == titleMusic && _musicSource.isPlaying) return;

            _musicSource.clip = titleMusic;
            _musicSource.loop = true;
            _musicSource.volume = musicVolume;
            _musicSource.Play();
        }

        public void PlayRandomLevelMusic()
        {
            if (levelMusicTracks == null || levelMusicTracks.Length == 0) return;

            _playingLevelPlaylist = true;
            AudioClip chosen = levelMusicTracks[Random.Range(0, levelMusicTracks.Length)];
            if (chosen == null) return;

            _musicSource.clip = chosen;
            _musicSource.loop = levelMusicTracks.Length == 1;
            _musicSource.volume = musicVolume;
            _musicSource.Play();
        }

        public void PlayJumpSFX()
        {
            if (jumpClip != null) _sfxSource.PlayOneShot(jumpClip, sfxVolume);
        }

        public void PlayLandSFX()
        {
            if (landClip != null) _sfxSource.PlayOneShot(landClip, sfxVolume * 0.7f);
        }

        public void PlayShieldSFX()
        {
            if (shieldClip != null) _sfxSource.PlayOneShot(shieldClip, sfxVolume);
        }

        public void PlayImpactSFX()
        {
            AudioClip chosen = (impact1Clip != null && impact2Clip != null)
                ? (Random.value < 0.5f ? impact1Clip : impact2Clip)
                : (impact1Clip != null ? impact1Clip : impact2Clip);

            if (chosen != null) _sfxSource.PlayOneShot(chosen, sfxVolume);
        }

        public void SetFlightLoop(bool active)
        {
            if (flightClip == null || _flightLoopSource == null) return;

            if (active)
            {
                if (_flightLoopSource.clip != flightClip)
                {
                    _flightLoopSource.clip = flightClip;
                }
                if (!_flightLoopSource.isPlaying)
                {
                    _flightLoopSource.Play();
                }
            }
            else if (_flightLoopSource.isPlaying)
            {
                _flightLoopSource.Stop();
            }
        }

        public void ConfigureClips(
            AudioClip title,
            AudioClip[] levelTracks,
            AudioClip jump,
            AudioClip land,
            AudioClip flight,
            AudioClip shield,
            AudioClip imp1,
            AudioClip imp2)
        {
            titleMusic = title;
            levelMusicTracks = levelTracks;
            jumpClip = jump;
            landClip = land;
            flightClip = flight;
            shieldClip = shield;
            impact1Clip = imp1;
            impact2Clip = imp2;
        }
    }
}
