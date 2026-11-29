using UnityEngine;

namespace TiantaiDash
{
    /// <summary>Non-colliding visual preview for a future shooter or boss encounter.</summary>
    public sealed class NeonRainThreatPreview : MonoBehaviour
    {
        public Transform player;
        public Camera gameplayCamera;
        public SpriteRenderer warning;
        public SpriteRenderer trajectory;
        public float triggerX;
        public float warningSeconds = 0.5f;
        public float previewSpeed = -12f;
        public float previewSeconds = 1.2f;

        [Tooltip("Boss 屏触发时切入的 BGM（留空则不切）")]
        public AudioClip bgmOnTrigger;

        Vector3 _trajectoryStart;
        float _elapsed;
        bool _triggered;

        void Awake()
        {
            warning.enabled = false;
            if (trajectory == null) return;
            _trajectoryStart = trajectory.transform.position;
            trajectory.enabled = false;
        }

        void Update()
        {
            if (player == null || GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;

            if (!_triggered)
            {
                if (player.position.x < triggerX) return;
                Vector3 screen = gameplayCamera.WorldToViewportPoint(warning.transform.position);
                if (screen.z <= 0 || screen.x < 0 || screen.x > 1 || screen.y < 0 || screen.y > 1) return;
                _triggered = true;
                if (gameObject.name.StartsWith("Boss Billboard Screen", System.StringComparison.Ordinal))
                    AudioManager.Play("sfx_boss_charge", 0.6f, 1f);
                if (bgmOnTrigger != null) AudioManager.SetBgm(bgmOnTrigger);
            }

            _elapsed += Time.deltaTime;
            warning.enabled = _elapsed < warningSeconds && Mathf.FloorToInt(_elapsed * 12f) % 2 == 0;
            if (trajectory == null)
            {
                if (_elapsed >= warningSeconds)
                {
                    if (gameObject.name.StartsWith("Boss Billboard Screen", System.StringComparison.Ordinal))
                        AudioManager.Play("sfx_boss_break", 0.7f, 1f);
                    enabled = false;
                }
                return;
            }

            float travel = _elapsed - warningSeconds;
            trajectory.enabled = travel >= 0 && travel < previewSeconds;
            if (trajectory.enabled)
                trajectory.transform.position = _trajectoryStart + Vector3.right * (previewSpeed * travel);
            if (travel >= previewSeconds) enabled = false;
        }
    }
}
