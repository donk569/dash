using UnityEngine;

namespace TiantaiDash
{
    /// <summary>
    /// 冲刺手感核心：残影 + 速度线 + 冲击火花 + 震屏 + 变焦 + 音效。
    /// 冲刺一响就要"重"：先抖一下、镜头拉远、火花向后甩，再持续刷残影。
    /// </summary>
    public class DashFx : MonoBehaviour
    {
        public float ghostInterval = 0.03f;
        public float ghostLife = 0.3f;
        public float lineInterval = 0.024f;
        public float smearInterval = 0.08f;

        [Header("白块贴图（留空自动生成 1x1）")]
        public Sprite whiteSprite;

        SpriteRenderer _sr;
        DashController _dash;
        PlayerRunner _runner;
        PlayerVisual _visual;
        float _ghostTimer;
        float _lineTimer;
        float _smearTimer;

        Sprite White { get { return whiteSprite != null ? whiteSprite : PixelArt.White; } }

        void Awake()
        {
            _sr = GetComponentInChildren<SpriteRenderer>();
            _dash = GetComponent<DashController>();
            _runner = GetComponent<PlayerRunner>();
            _visual = GetComponent<PlayerVisual>();
        }

        void Start()
        {
            if (_dash == null) return;
            _dash.OnDashStarted += HandleStart;
            _dash.OnDashEnded += HandleEnd;
        }

        void OnDestroy()
        {
            if (_dash == null) return;
            _dash.OnDashStarted -= HandleStart;
            _dash.OnDashEnded -= HandleEnd;
        }

        void Update()
        {
            if (_dash == null || !_dash.IsDashing) return;

            _ghostTimer -= Time.deltaTime;
            if (_ghostTimer <= 0f)
            {
                _ghostTimer = ghostInterval;
                SpawnGhost(0.75f);
            }

            _smearTimer -= Time.deltaTime;
            if (_smearTimer <= 0f)
            {
                _smearTimer = smearInterval;
                SpawnSmear();
            }

            _lineTimer -= Time.deltaTime;
            if (_lineTimer <= 0f)
            {
                _lineTimer = lineInterval;
                SpawnLine(1.5f, 0.7f);
                SpawnLine(1f, 0.5f);
            }
        }

        void HandleStart()
        {
            CameraFollow.Shake(0.6f);
            // 不拉远，改成轻微推近：角色和特效保持足够大，速度才有压迫感
            CameraFollow.SetZoom(-1.0f);
            CameraFollow.SetDashLookAhead(true);
            RainIntensity.Kick(0.9f, 0.45f);
            AudioManager.Play("sfx_dash", 1f, Random.Range(0.94f, 1.07f));
            AudioManager.Play("sfx_impact", 0.85f, 0.62f);

            if (_visual != null) _visual.PlayDashStartPose();
            SpawnBurst(10, -1f, 0.75f);
            SpawnGhost(0.95f);
            SpawnSmear();
            SpawnGroundReaction(1f);

            // 起步竖向气流条（不要大白块，会糊住角色）
            FxSprite.Spawn(White, transform.position + Vector3.up * 1.6f, Vector2.zero,
                new Color(0.7f, 1f, 1f, 0.35f), 0.1f, 1f, 12);
            GameObject streak = new GameObject("DashStreak");
            var ssr = streak.AddComponent<SpriteRenderer>();
            ssr.sprite = White;
            ssr.color = new Color(0.6f, 1f, 1f, 0.45f);
            ssr.sortingOrder = 13;
            streak.transform.position = transform.position + Vector3.up * 1.7f;
            streak.transform.localScale = new Vector3(0.12f, 3.4f, 1f);
            var sfx = streak.AddComponent<FxSprite>();
            sfx.velocity = new Vector2(-14f, 0f);
            sfx.life = 0.16f;
            sfx.drag = 2f;
            sfx.shrink = false;

            // 起步时的速度线，向后拉出长条
            for (int i = 0; i < 6; i++)
            {
                SpawnLine(2f + i * 0.5f, 0.9f);
            }
        }

        void HandleEnd()
        {
            CameraFollow.SetZoom(0f);
            CameraFollow.SetDashLookAhead(false);
            CameraFollow.Shake(0.35f);
            RainIntensity.Kick(0.6f, 0.3f);
            AudioManager.Play("sfx_impact", 0.75f, 0.85f);
            SpawnBurst(8, 1f, 0.5f);
            SpawnGroundReaction(0.8f);
            if (_visual != null) _visual.PlayDashRecovery();
        }

        void SpawnGhost(float alpha)
        {
            if (_sr == null || _sr.sprite == null) return;

            var go = new GameObject("Ghost");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _sr.sprite;
            sr.flipX = _sr.flipX;
            sr.sortingOrder = _sr.sortingOrder - 1;
            sr.color = new Color(0.55f, 0.88f, 1f, alpha * 0.9f);

            go.transform.position = _sr.transform.position + new Vector3(-0.6f, 0f, 0f);
            go.transform.rotation = _sr.transform.rotation;
            go.transform.localScale = _sr.transform.localScale * 1.03f;

            var fx = go.AddComponent<FxSprite>();
            fx.life = ghostLife;
            fx.drag = 6f;
            fx.shrink = false;
        }

        /// <summary>沿速度方向拉长的一张长残影，弥补 1x1 白块"太碎"的问题。</summary>
        void SpawnSmear()
        {
            if (_sr == null || _sr.sprite == null) return;
            var go = new GameObject("DashSmear");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _sr.sprite;
            sr.flipX = _sr.flipX;
            sr.sortingOrder = _sr.sortingOrder - 2;
            sr.color = new Color(0.45f, 0.82f, 1f, 0.3f);

            go.transform.position = _sr.transform.position + new Vector3(-0.8f, 0f, 0f);
            go.transform.rotation = _sr.transform.rotation;
            go.transform.localScale = new Vector3(
                _sr.transform.localScale.x * 2.2f,
                _sr.transform.localScale.y * 0.88f,
                1f);

            var fx = go.AddComponent<FxSprite>();
            fx.velocity = new Vector2(-3f, 0f);
            fx.life = 0.14f;
            fx.drag = 0f;
            fx.shrink = false;
        }

        void SpawnLine()
        {
            SpawnLine(1f, 0.45f);
        }

        void SpawnLine(float lengthScale, float alpha)
        {
            float y = transform.position.y + Random.Range(-1.8f, 3.2f);
            float x = transform.position.x + Random.Range(-1.5f, 2.5f);
            float len = 6f * lengthScale;

            var go = new GameObject("SpeedLine");
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = White;
            sr.sortingOrder = 11;
            sr.color = new Color(0.65f, 0.96f, 1f, alpha * 0.8f);
            go.transform.position = new Vector3(x, y, 0f);
            go.transform.localScale = new Vector3(len, 0.2f, 1f);

            var fx = go.AddComponent<FxSprite>();
            fx.velocity = new Vector2(-42f, 0f);
            fx.life = 0.18f;
            fx.drag = 0.4f;
            fx.shrink = false;
        }

        void SpawnBurst(int count, float direction, float speedScale)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 vel = new Vector2(
                    direction * Random.Range(6f, 18f) * speedScale,
                    Random.Range(-7f, 7f) * speedScale);

                var fx = FxSprite.Spawn(White,
                    transform.position + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(0.2f, 2.2f), 0f),
                    vel,
                    new Color(0.65f, 0.98f, 1f, 0.95f),
                    Random.Range(0.24f, 0.4f),
                    Random.Range(0.35f, 0.62f),
                    12);

                fx.drag = 2.2f;
                fx.shrink = true;
            }
        }

        void SpawnGroundReaction(float scale)
        {
            ArtLibrary art = ArtLibrary.Instance;
            if (art == null || art.dustFrames == null || art.dustFrames.Length == 0) return;

            Vector3 basePos = transform.position + Vector3.up * 0.08f;
            for (int i = 0; i < 8; i++)
            {
                Sprite s = art.dustFrames[Random.Range(0, art.dustFrames.Length)];
                FxSprite fx = FxSprite.Spawn(
                    s,
                    basePos + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0f, 0.2f), 0f),
                    new Vector2(Random.Range(4f, 11f) * scale * (i % 2 == 0 ? -1f : 1f),
                                Random.Range(1f, 4f) * scale),
                    new Color(0.72f, 0.93f, 1f, 0.8f),
                    Random.Range(0.2f, 0.35f),
                    Random.Range(0.9f, 1.5f) * scale,
                    15);
                fx.drag = 3.5f;
                fx.shrink = true;
            }
        }
    }
}
