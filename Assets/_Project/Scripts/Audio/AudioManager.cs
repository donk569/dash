using System;
using System.Collections.Generic;
using UnityEngine;

namespace TiantaiDash
{
    /// <summary>
    /// 极简音频管理：10 个 AudioSource 轮转播 SFX + 一条 BGM。
    /// 音频片段全部在上面序列化（可直接在 Inspector 里换 / 调音量），不走 Resources。
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [Serializable]
        public class SfxClip
        {
            public string id;
            public AudioClip clip;
            [Range(0f, 2f)] public float volumeScale = 1f;
        }

        static AudioManager _instance;

        /// <summary>
        /// 懒查找兜底：场景切换瞬间旧场景 OnDestroy 可能晚于新场景 Awake，
        /// 静态引用会短暂为空；下一次播放入口仍能找到当前场景的 AudioManager。
        /// </summary>
        public static AudioManager Instance
        {
            get
            {
                if (_instance == null) _instance = FindObjectOfType<AudioManager>();
                return _instance;
            }
            private set { _instance = value; }
        }

        const int Voices = 10;

        [Header("音量")]
        [Range(0f, 1f)] public float masterVolume = 0.85f;
        [Range(0f, 1f)] public float bgmVolume = 0.30f;

        [Header("BGM")]
        public AudioClip bgm;
        [Tooltip("追逐段专用 BGM（进段交叉淡入、出段淡出）；留空则追逐段沿用常驻 BGM")]
        public AudioClip chaseBgm;
        [Tooltip("第二关雨街常驻 BGM；由 GameBootstrap 按场景自动切换")]
        public AudioClip level02Bgm;
        [Tooltip("第二关广告牌 Boss 段 BGM；由 Boss 屏触发器切入")]
        public AudioClip level02BossBgm;

        [Header("音效（id 必须和代码里的一致）")]
        public SfxClip[] sfx =
        {
            new SfxClip { id = "sfx_dash" },
            new SfxClip { id = "sfx_impact" },
            new SfxClip { id = "sfx_hit" },
            new SfxClip { id = "sfx_kill" },
            new SfxClip { id = "sfx_jump" },
            new SfxClip { id = "sfx_land" },
            new SfxClip { id = "sfx_hurt" },
            new SfxClip { id = "sfx_select" },
            new SfxClip { id = "sfx_portal" },
            // 居合拔刀斩专属
            new SfxClip { id = "sfx_iai_draw" },
            new SfxClip { id = "sfx_iai_charge" },
            new SfxClip { id = "sfx_iai_full" },
            new SfxClip { id = "sfx_iai_slash" },
            // 第二关战斗
            new SfxClip { id = "sfx_charge" },
            new SfxClip { id = "sfx_parry_cut" },
            new SfxClip { id = "sfx_parry_perfect" },
            new SfxClip { id = "sfx_parry_chain" },
            new SfxClip { id = "sfx_boss_charge" },
            new SfxClip { id = "sfx_boss_break" },
        };

        AudioSource[] _sources;
        AudioSource _bgmSource;
        AudioSource _chaseSource;
        Coroutine _bgmFade;
        int _next;

        readonly Dictionary<string, SfxClip> _map = new Dictionary<string, SfxClip>();

        void Awake()
        {
            if (Instance != null && Instance != this && Instance.gameObject.scene == gameObject.scene)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            _map.Clear();
            if (sfx != null)
            {
                for (int i = 0; i < sfx.Length; i++)
                {
                    if (sfx[i] == null || string.IsNullOrEmpty(sfx[i].id)) continue;
                    _map[sfx[i].id] = sfx[i];
                }
            }

            _sources = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                var go = new GameObject("SFX_" + i);
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                src.volume = masterVolume;
                _sources[i] = src;
            }

            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.playOnAwake = false;
            _bgmSource.loop = true;
            _bgmSource.spatialBlend = 0f;
            _bgmSource.volume = bgmVolume;

            _chaseSource = gameObject.AddComponent<AudioSource>();
            _chaseSource.playOnAwake = false;
            _chaseSource.loop = true;
            _chaseSource.spatialBlend = 0f;
            _chaseSource.volume = 0f;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void Play(string id, float volume = 1f, float pitch = 1f)
        {
            if (Instance == null || string.IsNullOrEmpty(id)) return;
            if (!Instance._map.TryGetValue(id, out SfxClip entry) || entry.clip == null) return;

            AudioSource src = Instance._sources[Instance._next];
            Instance._next = (Instance._next + 1) % Voices;

            src.pitch = pitch;
            src.volume = Instance.masterVolume * volume * entry.volumeScale;
            src.clip = entry.clip;
            src.Play();
        }

        /// <summary>切回主菜单前用 unscaled time 淡出 BGM，不依赖 timeScale。</summary>
        public static void FadeOutBgm(float fadeTime = 0.4f)
        {
            if (Instance == null || Instance._bgmSource == null) return;
            if (Instance._bgmFade != null) Instance.StopCoroutine(Instance._bgmFade);
            Instance._bgmFade = Instance.StartCoroutine(Instance.FadeOutRoutine(Mathf.Max(0.02f, fadeTime)));
        }

        System.Collections.IEnumerator FadeOutRoutine(float duration)
        {
            float startMain = _bgmSource != null ? _bgmSource.volume : 0f;
            float startChase = _chaseSource != null ? _chaseSource.volume : 0f;
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = 1f - Mathf.Clamp01(t / duration);
                if (_bgmSource != null) _bgmSource.volume = startMain * k;
                if (_chaseSource != null) _chaseSource.volume = startChase * k;
                yield return null;
            }
            if (_bgmSource != null)
            {
                _bgmSource.Stop();
                _bgmSource.volume = 0f;
            }
            if (_chaseSource != null)
            {
                _chaseSource.Stop();
                _chaseSource.volume = 0f;
            }
            _bgmFade = null;
        }

        public static void PlayBgm(float volume = 1f)
        {
            if (Instance == null || Instance._bgmSource == null) return;
            if (Instance._bgmSource.isPlaying) return;
            if (Instance.bgm == null) return;

            Instance._bgmSource.clip = Instance.bgm;
            Instance._bgmSource.volume = Instance.bgmVolume * volume;
            Instance._bgmSource.Play();
        }

        /// <summary>切换到指定 BGM（第二关雨街 / Boss 段）。同一首正在播则不打断。</summary>
        public static void SetBgm(AudioClip clip, float volume = 1f)
        {
            if (Instance == null || Instance._bgmSource == null || clip == null) return;
            if (Instance._bgmSource.clip == clip && Instance._bgmSource.isPlaying) return;
            if (Instance._bgmFade != null) Instance.StopCoroutine(Instance._bgmFade);

            Instance._bgmSource.Stop();
            Instance._bgmSource.clip = clip;
            Instance._bgmSource.volume = Instance.bgmVolume * volume;
            Instance._bgmSource.Play();
        }

        /// <summary>
        /// 追逐段 BGM 开关：两条 AudioSource 交叉淡入淡出（用 unscaled 时间，暂停也照常淡）。
        /// chaseBgm 没配时安静地什么都不做，不会打断常驻 BGM。
        /// </summary>
        public static void PlayChaseBgm(bool on, float fadeTime = 0.5f)
        {
            if (Instance == null) return;
            if (Instance.chaseBgm == null) return;

            if (Instance._bgmFade != null) Instance.StopCoroutine(Instance._bgmFade);
            Instance._bgmFade = Instance.StartCoroutine(Instance.CrossfadeBgm(on, Mathf.Max(0.05f, fadeTime)));
        }

        System.Collections.IEnumerator CrossfadeBgm(bool chase, float duration)
        {
            float targetMain = chase ? 0f : bgmVolume;
            float targetChase = chase ? bgmVolume * 0.92f : 0f;

            if (chase && !_chaseSource.isPlaying)
            {
                _chaseSource.clip = chaseBgm;
                _chaseSource.volume = 0f;
                _chaseSource.Play();
            }

            float startMain = _bgmSource.volume;
            float startChase = _chaseSource.volume;

            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                _bgmSource.volume = Mathf.Lerp(startMain, targetMain, k);
                _chaseSource.volume = Mathf.Lerp(startChase, targetChase, k);
                yield return null;
            }

            _bgmSource.volume = targetMain;
            _chaseSource.volume = targetChase;

            if (!chase && _chaseSource.isPlaying) _chaseSource.Stop();
            _bgmFade = null;
        }
    }
}
