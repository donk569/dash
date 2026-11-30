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

        void Awake()
        {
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

        void Update()
        {
            if (tracker == null || layers == null) return;
            float p = tracker.Progress01;
            float rateScale = Mathf.Lerp(1f, maxRateMultiplier, p);
            float speedScale = Mathf.Lerp(1f, maxSpeedMultiplier, p);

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
