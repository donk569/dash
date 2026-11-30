using UnityEngine;

namespace TiantaiDash
{
    /// <summary>
    /// 雨量随关卡进度增强：跑得越远，两层雨的发射率越高、下落越快。
    /// 只调粒子的 emission / simulationSpeed，不改粒子的形状、颜色或相机。
    /// </summary>
    public sealed class RainIntensity : MonoBehaviour
    {
        public DistanceTracker tracker;
        public ParticleSystem[] layers;
        [Tooltip("终点处雨量相对起点的倍数")]
        public float maxRateMultiplier = 2.6f;
        [Tooltip("终点处雨速相对起点的倍数")]
        public float maxSpeedMultiplier = 1.7f;

        float[] _baseRates;
        float _baseSimulationSpeed = 1f;
        float _kickUntil;
        float _kickStrength;
        float _kickLevel;

        static RainIntensity _instance;

        /// <summary>冲刺/爆发时让雨瞬间变密一点，强化"世界被搅动"的感觉。</summary>
        public static void Kick(float strength, float seconds)
        {
            if (_instance == null) _instance = FindObjectOfType<RainIntensity>();
            if (_instance == null) return;
            _instance._kickStrength = Mathf.Max(_instance._kickStrength, strength);
            _instance._kickUntil = Mathf.Max(_instance._kickUntil, Time.time + seconds);
        }

        void Awake()
        {
            _instance = this;
            if (tracker == null) tracker = FindObjectOfType<DistanceTracker>();
            if (layers == null || layers.Length == 0)
            {
                layers = GetComponentsInChildren<ParticleSystem>(true);
            }

            _baseRates = new float[layers.Length];
            for (int i = 0; i < layers.Length; i++)
            {
                if (layers[i] == null) continue;
                _baseRates[i] = layers[i].emission.rateOverTime.constant;
            }
            if (layers.Length > 0 && layers[0] != null)
                _baseSimulationSpeed = layers[0].main.simulationSpeed;
        }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        void Update()
        {
            if (tracker == null || layers == null) return;
            float p = tracker.Progress01;
            float targetKick = Time.time < _kickUntil ? _kickStrength : 0f;
            _kickLevel = Mathf.MoveTowards(_kickLevel, targetKick, Time.deltaTime * 5f);
            float rateScale = Mathf.Lerp(1f, maxRateMultiplier, p) * (1f + _kickLevel);
            float speedScale = Mathf.Lerp(1f, maxSpeedMultiplier, p) * (1f + _kickLevel * 0.5f);

            for (int i = 0; i < layers.Length; i++)
            {
                if (layers[i] == null) continue;
                var emission = layers[i].emission;
                emission.rateOverTime = _baseRates[i] * rateScale;
                var main = layers[i].main;
                main.simulationSpeed = _baseSimulationSpeed * speedScale;
            }
        }
    }
}
