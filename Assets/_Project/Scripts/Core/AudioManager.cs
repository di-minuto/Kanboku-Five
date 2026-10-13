using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HoopQuest.Core
{
    /// <summary>
    /// Música y efectos de sonido. Singleton persistente que se crea solo (como GameManager).
    ///  - Música: 2 AudioSources con crossfade entre pistas (menu, explore, match_normal, match_boss, victory, defeat).
    ///  - SFX: pool de AudioSources, con variación aleatoria de tono/volumen para que no cansen.
    ///  - Volúmenes independientes (música / SFX) + mute, guardados en PlayerPrefs.
    ///  - Atajos: M = silenciar, F10 = panel de volumen.
    /// Los clips viven en Assets/Resources/Audio/Music y Assets/Resources/Audio/SFX (todo original, sintetizado).
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        public const string MusicMenu = "menu", MusicExplore = "explore", MusicMatch = "match_normal", MusicBoss = "match_boss",
                            MusicVictory = "victory", MusicDefeat = "defeat",
                            MusicPrologueHome = "BGM_Prologue_Home";   // prólogo en casa de Ryu (Resources/Audio/Music/BGM_Prologue_Home.ogg)

        private const int SfxVoices = 14;

        private AudioSource[] music = new AudioSource[2];
        private int activeMusic;
        private string currentTrack;
        private Coroutine fadeRoutine;
        private AudioSource[] voices;
        private int nextVoice;
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, int> lastVariant = new Dictionary<string, int>();

        private float musicVol = 0.7f, sfxVol = 0.9f;
        private bool muted;
        private float duck = 1f, duckTarget = 1f;
        private bool panel;

        public float MusicVolume { get => musicVol; set { musicVol = Mathf.Clamp01(value); Save(); } }
        public float SfxVolume { get => sfxVol; set { sfxVol = Mathf.Clamp01(value); Save(); } }
        public bool Muted { get => muted; set { muted = value; Save(); } }
        public string CurrentTrack => currentTrack;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoCreate()
        {
            if (Instance != null) return;
            new GameObject("[AudioManager]").AddComponent<AudioManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            musicVol = PlayerPrefs.GetFloat("hq_music", 0.7f);
            sfxVol = PlayerPrefs.GetFloat("hq_sfx", 0.9f);
            muted = PlayerPrefs.GetInt("hq_mute", 0) == 1;

            for (int i = 0; i < 2; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false; s.loop = true; s.volume = 0f; s.spatialBlend = 0f;
                music[i] = s;
            }
            voices = new AudioSource[SfxVoices];
            for (int i = 0; i < SfxVoices; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false; s.spatialBlend = 0f;
                voices[i] = s;
            }
            foreach (var c in Resources.LoadAll<AudioClip>("Audio/SFX")) clips[c.name] = c;

            GameEvents.GameStateChanged += OnGameState;
            GameEvents.MatchStateChanged += OnMatchState;
            GameEvents.MatchFinished += OnMatchFinished;
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            GameEvents.GameStateChanged -= OnGameState;
            GameEvents.MatchStateChanged -= OnMatchState;
            GameEvents.MatchFinished -= OnMatchFinished;
            Instance = null;
        }

        private void Save()
        {
            PlayerPrefs.SetFloat("hq_music", musicVol);
            PlayerPrefs.SetFloat("hq_sfx", sfxVol);
            PlayerPrefs.SetInt("hq_mute", muted ? 1 : 0);
        }

        // ------------------------------------------------------------ Música según el estado del juego
        private void OnGameState(GameState s)
        {
            switch (s)
            {
                case GameState.MainMenu: PlayMusic(MusicMenu); break;
                case GameState.Prologue:
                    // Una sola pista para toda la casa (habitación, escalera y salón): PlayMusic ignora la llamada si ya está sonando,
                    // así que subir/bajar de planta no la reinicia.
                    PlayMusic(MusicPrologueHome, true, 1.5f);
                    break;
                case GameState.Overworld:
                case GameState.TeamManagement: PlayMusic(MusicExplore); break;
                case GameState.Match:
                    var cfg = GameManager.Instance != null ? GameManager.Instance.PendingMatch : null;
                    bool boss = cfg != null && (cfg.isTournamentMatch || cfg.difficulty == Difficulty.Hard);
                    PlayMusic(boss ? MusicBoss : MusicMatch);
                    break;
            }
        }

        private void OnMatchState(MatchState s)
        {
            // Baja la música mientras hay menús de duelo / tiro / cinemáticas para que los SFX destaquen.
            duckTarget = (s == MatchState.Duel || s == MatchState.ShotMenu || s == MatchState.TechniqueCutscene) ? 0.45f
                       : (s == MatchState.Paused || s == MatchState.Timeout) ? 0.6f : 1f;
        }

        private void OnMatchFinished(MatchResult r)
        {
            duckTarget = 1f;
            PlayMusic(r.playerWon ? MusicVictory : MusicDefeat, false);
        }

        // ------------------------------------------------------------ Música
        public void PlayMusic(string track, bool loop = true, float fade = 1.2f)
        {
            if (track == currentTrack && music[activeMusic].isPlaying) return;
            var clip = Resources.Load<AudioClip>("Audio/Music/" + track);
            if (clip == null) { Debug.LogWarning("[Audio] Falta la pista " + track); return; }
            currentTrack = track;
            int next = 1 - activeMusic;
            var from = music[activeMusic]; var to = music[next];
            to.clip = clip; to.loop = loop; to.time = 0f; to.volume = 0f; to.Play();
            activeMusic = next;
            fromLevel = Mathf.Max(toLevel, fromLevel); toLevel = 0f;
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            fadeRoutine = StartCoroutine(Crossfade(from, to, fade));
        }

        public void StopMusic(float fade = 1f)
        {
            currentTrack = null;
            if (fadeRoutine != null) StopCoroutine(fadeRoutine);
            var old = music[activeMusic];
            activeMusic = 1 - activeMusic;
            fromLevel = Mathf.Max(toLevel, fromLevel); toLevel = 0f;
            fadeRoutine = StartCoroutine(Crossfade(old, null, fade));
        }

        private float fromLevel, toLevel = 1f;
        private IEnumerator Crossfade(AudioSource from, AudioSource to, float dur)
        {
            float f0 = (from != null && from.isPlaying) ? Mathf.Max(toLevel, fromLevel) : 0f;
            float t = 0f;
            while (t < dur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / dur);
                fromLevel = f0 * (1f - k);
                toLevel = to != null ? k : 0f;
                yield return null;
            }
            fromLevel = 0f; toLevel = to != null ? 1f : 0f;
            if (from != null) { from.Stop(); from.volume = 0f; }
            fadeRoutine = null;
        }

        private void Update()
        {
            duck = Mathf.MoveTowards(duck, duckTarget, Time.unscaledDeltaTime * 2f);
            float master = muted ? 0f : musicVol * duck;
            var a = music[activeMusic]; var b = music[1 - activeMusic];
            a.volume = master * toLevel;
            b.volume = master * fromLevel;
            if (fadeRoutine == null && !a.isPlaying) a.volume = 0f;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.mKey.wasPressedThisFrame) Muted = !muted;
                if (kb.f10Key.wasPressedThisFrame) panel = !panel;
            }
        }

        // ------------------------------------------------------------ SFX
        public AudioSource PlaySfx(string id, float volume = 1f, float pitchVar = 0.05f, float delay = 0f)
        {
            if (muted || sfxVol <= 0f) return null;
            if (!clips.TryGetValue(id, out var clip)) return null;
            if (delay > 0f) { StartCoroutine(Delayed(id, volume, pitchVar, delay)); return null; }
            var v = voices[nextVoice]; nextVoice = (nextVoice + 1) % voices.Length;
            v.clip = clip;
            v.volume = Mathf.Clamp01(volume * sfxVol);
            v.pitch = 1f + Random.Range(-pitchVar, pitchVar);
            v.Play();
            return v;
        }

        private IEnumerator Delayed(string id, float volume, float pitchVar, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            PlaySfx(id, volume, pitchVar, 0f);
        }

        /// <summary>Elige una variante (id_1..id_n) distinta de la anterior y con tono/volumen ligeramente aleatorios.</summary>
        public void PlayVariant(string baseId, int count, float volume = 1f, float pitchVar = 0.07f)
        {
            lastVariant.TryGetValue(baseId, out int last);
            int n = Random.Range(1, count + 1);
            if (count > 1 && n == last) n = n % count + 1;
            lastVariant[baseId] = n;
            PlaySfx(baseId + "_" + n, volume * Random.Range(0.85f, 1f), pitchVar);
        }

        // ------------------------------------------------------------ Panel de volumen (F10)
        private void OnGUI()
        {
            if (!panel) return;
            float W = Screen.width, H = Screen.height;
            int fs = UiKit.FS(0.8f);
            var r = new Rect(W * 0.5f - W * 0.17f, H * 0.3f, W * 0.34f, fs * 15.5f);
            UiKit.Box(r, UiKit.Panel); UiKit.Outline(r, UiKit.Accent, 2f);
            UiKit.Label(new Rect(r.x, r.y + 6, r.width, fs * 1.6f), "SONIDO  (F10 cierra · M silencia)", fs, Color.white, TextAnchor.MiddleCenter, true);
            float x = r.x + 20, w = r.width - 40, y = r.y + fs * 2.4f;
            UiKit.Label(new Rect(x, y, w, fs * 1.3f), $"Música  {Mathf.RoundToInt(musicVol * 100)}%", fs, Color.white);
            float mv = GUI.HorizontalSlider(new Rect(x, y + fs * 1.4f, w, fs), musicVol, 0f, 1f);
            if (!Mathf.Approximately(mv, musicVol)) MusicVolume = mv;
            y += fs * 2.9f;
            UiKit.Label(new Rect(x, y, w, fs * 1.3f), $"Efectos  {Mathf.RoundToInt(sfxVol * 100)}%", fs, Color.white);
            float sv = GUI.HorizontalSlider(new Rect(x, y + fs * 1.4f, w, fs), sfxVol, 0f, 1f);
            if (!Mathf.Approximately(sv, sfxVol)) { SfxVolume = sv; }
            if (Event.current.type == EventType.MouseUp) PlaySfx("ui_select");
            y += fs * 2.9f;
            if (UiKit.Button(new Rect(x, y, w, fs * 1.8f), muted ? "Activar sonido" : "Silenciar", fs, true, muted ? UiKit.Bad : UiKit.PanelLight))
                Muted = !muted;
            y += fs * 2.2f;
            if (UiKit.Button(new Rect(x, y, w, fs * 1.8f), "Texto: velocidad " + DialogueSettings.Label(DialogueSettings.TextSpeed), fs))
                DialogueSettings.CycleSpeed();
            y += fs * 2.2f;
            if (UiKit.Button(new Rect(x, y, w, fs * 1.8f), "Sonido de texto: " + (DialogueSettings.TextSfx ? "sí" : "no"), fs))
                DialogueSettings.TextSfx = !DialogueSettings.TextSfx;
        }
    }

    /// <summary>Atajos estáticos: Sfx.Play("pass"), Sfx.Dribble()... Si no hay AudioManager no hacen nada.</summary>
    public static class Sfx
    {
        public static void Play(string id, float volume = 1f, float pitchVar = 0.05f, float delay = 0f)
        { AudioManager.Instance?.PlaySfx(id, volume, pitchVar, delay); }

        public static void Dribble(float volume = 0.6f) { AudioManager.Instance?.PlayVariant("dribble", 4, volume, 0.08f); }

        public static void Select() { Play("ui_select", 0.8f, 0.02f); }
        public static void Cancel() { Play("ui_cancel", 0.8f, 0.02f); }

        public static string ForElement(Element e)
        {
            switch (e)
            {
                case Element.Fire: return "el_fire";
                case Element.Water: return "el_water";
                case Element.Lightning: return "el_volt";
                case Element.Earth: return "el_earth";
                case Element.Ice: return "el_ice";
                case Element.Dark: return "el_dark";
                default: return null;
            }
        }

        public static void Elemental(Element e, float volume = 1f, float delay = 0f)
        {
            var id = ForElement(e);
            if (id != null) Play(id, volume, 0.03f, delay);
        }
    }
}
