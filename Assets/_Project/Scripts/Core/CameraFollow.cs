using UnityEngine;

namespace TiantaiDash
{
    /// <summary>横版跟随 + 震屏 + 变焦（冲刺时会拉远制造速度感）。</summary>
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(12f, 6f, -10f);
        public float smoothTime = 0.12f;
        public float minY = 8f;
        public float maxY = 22f;
        public float maxShake = 0.9f;
        [Tooltip("冲刺时相机额外往前进方向看多少")]
        public float dashLookAhead = 4f;
        [Tooltip("2D 震屏的最大旋转角度")]
        public float maxRoll = 1.8f;
        [Tooltip("震屏噪声频率")]
        public float shakeFrequency = 18f;

        public static CameraFollow Instance { get; private set; }

        Camera _cam;
        float _baseOrtho = 16.875f;
        Vector3 _velocity;
        float _trauma;
        float _zoom;
        float _zoomTarget;
        bool _dashLookAhead;
        float _seedX, _seedY, _seedRoll;

        void Awake()
        {
            Instance = this;
            _cam = GetComponent<Camera>();
            if (_cam != null && _cam.orthographic) _baseOrtho = _cam.orthographicSize;
            _seedX = Random.Range(0f, 100f);
            _seedY = Random.Range(100f, 200f);
            _seedRoll = Random.Range(200f, 300f);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void Shake(float amount)
        {
            if (Instance == null) return;
            Instance._trauma = Mathf.Clamp01(Instance._trauma + amount);
        }

        /// <summary>正数 = 拉远视野，负数 = 推近。冲刺用轻微推近强化压迫感。</summary>
        public static void SetZoom(float delta)
        {
            if (Instance == null) return;
            Instance._zoomTarget = delta;
        }

        /// <summary>冲刺时把镜头往前方多推一点，制造"人先冲出去"的预判。</summary>
        public static void SetDashLookAhead(bool on)
        {
            if (Instance == null) return;
            Instance._dashLookAhead = on;
        }

        void LateUpdate()
        {
            if (_cam != null)
            {
                _zoom = Mathf.Lerp(_zoom, _zoomTarget, 9f * Time.unscaledDeltaTime);
                _cam.orthographicSize = _baseOrtho + _zoom;
            }

            if (target == null) return;

            float desiredY = Mathf.Clamp(target.position.y + offset.y, minY, maxY);
            float lookAhead = _dashLookAhead ? dashLookAhead : 0f;
            Vector3 desired = new Vector3(target.position.x + offset.x + lookAhead, desiredY, offset.z);
            Vector3 smooth = Vector3.SmoothDamp(transform.position, desired, ref _velocity, smoothTime);

            _trauma = Mathf.Max(0f, _trauma - Time.unscaledDeltaTime * 1.6f);
            float s = _trauma * _trauma;
            float t = Time.unscaledTime * shakeFrequency;
            // Perlin 噪声让震动连续、有方向感；纯随机每帧跳变会像画面噪点
            float nx = Mathf.PerlinNoise(t, _seedX) * 2f - 1f;
            float ny = Mathf.PerlinNoise(t, _seedY) * 2f - 1f;
            float nr = Mathf.PerlinNoise(t * 0.8f, _seedRoll) * 2f - 1f;
            Vector3 shake = new Vector3(nx * s * maxShake, ny * s * maxShake, 0f);

            transform.position = smooth + shake;
            transform.rotation = Quaternion.Euler(0f, 0f, nr * s * maxRoll);
        }
    }
}
