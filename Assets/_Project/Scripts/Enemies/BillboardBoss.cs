using UnityEngine;

namespace TiantaiDash
{
    /// <summary>
    /// 第二关终点前的广告牌狙击手。9 点血、三阶段弹幕：
    /// P1 单发瞄准，P2 三连扇形，P3 八向环形留 90° 缺口（每轮转 45°）。
    /// 只有被弹反后的友方子弹能扣血；切碎的弹和玩家刀都打不到它（位置太高）。
    /// </summary>
    public sealed class BillboardBoss : MonoBehaviour
    {
        public const int MaxHealth = 9;

        public Transform player;
        public Camera gameplayCamera;
        public SpriteRenderer screen;
        public SpriteRenderer warning;
        public EnemyHealth health;
        public Collider2D arenaGate;

        public float triggerX;
        public float bulletSpeed = 12f;
        public float warningSeconds = 0.6f;
        public float introSeconds = 0.8f;

        public static BillboardBoss Current { get; private set; }
        public bool IsActive => _active && health != null && health.IsAlive;
        public int Health => health != null ? health.CurrentHealth : 0;
        public int Phase => Health > 6 ? 1 : Health > 3 ? 2 : 3;

        bool _active;
        bool _warning;
        bool _died;
        float _timer;
        float _introUntil;
        int _volley;

        void Awake()
        {
            Current = this;
            if (health == null) health = GetComponent<EnemyHealth>();
            if (health != null)
            {
                health.SetMaxHealth(MaxHealth);
                health.OnDied += OnDied;
            }
            if (warning != null) warning.enabled = false;
            if (arenaGate != null) arenaGate.enabled = false;
        }

        void Start()
        {
            if (player == null)
            {
                PlayerHealth target = FindObjectOfType<PlayerHealth>();
                if (target != null) player = target.transform;
            }
            if (gameplayCamera == null) gameplayCamera = Camera.main;
            ShowIdleFrame();
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (health != null) health.OnDied -= OnDied;
        }

        void Update()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying || _died) return;

            if (!_active)
            {
                if (player == null || player.position.x < triggerX) return;
                if (gameplayCamera != null)
                {
                    Vector3 view = gameplayCamera.WorldToViewportPoint(transform.position);
                    if (view.z <= 0 || view.x < -0.1f || view.x > 1.1f) return;
                }
                _active = true;
                _introUntil = Time.time + introSeconds;
                if (arenaGate != null) arenaGate.enabled = true;
                AudioManager bossAudio = AudioManager.Instance;
                if (bossAudio != null && bossAudio.level02BossBgm != null)
                    AudioManager.SetBgm(bossAudio.level02BossBgm);
                return;
            }

            if (health == null || !health.IsAlive) return;
            if (Time.time < _introUntil)
            {
                // 入场闪三下，之后再进入正式节奏
                if (screen != null) screen.enabled = Mathf.FloorToInt((introSeconds - (_introUntil - Time.time)) * 6f) % 2 == 0;
                return;
            }
            if (screen != null && !screen.enabled) screen.enabled = true;

            Animate();
            _timer += Time.deltaTime;

            if (_warning)
            {
                if (warning != null)
                    warning.enabled = Mathf.FloorToInt(_timer * 12f) % 2 == 0;
                if (_timer >= warningSeconds)
                {
                    if (warning != null) warning.enabled = false;
                    FireVolley();
                    _warning = false;
                    _timer = 0f;
                }
                return;
            }

            if (_timer >= Interval())
            {
                _timer = 0f;
                _warning = true;
                AudioManager.Play("sfx_boss_charge", 0.6f, 1f);
            }
        }

        float Interval()
        {
            return Phase == 1 ? 1.8f : Phase == 2 ? 2.4f : 3.2f;
        }

        void Animate()
        {
            if (screen == null) return;
            ArtLibrary art = ArtLibrary.Instance;
            if (art == null) return;
            Sprite[] frames = _warning ? art.bossBillboardCharge : art.bossBillboardIdle;
            Sprite sprite = art.FirstFrame(frames);
            if (frames != null && frames.Length > 1) sprite = ArtLibrary.Pick(frames, Time.time, 6f);
            if (sprite != null) screen.sprite = sprite;
        }

        void ShowIdleFrame()
        {
            if (screen == null) return;
            Sprite sprite = ArtLibrary.Instance != null ? ArtLibrary.Instance.FirstFrame(ArtLibrary.Instance.bossBillboardIdle) : null;
            if (sprite != null) screen.sprite = sprite;
        }

        void FireVolley()
        {
            if (player == null) return;
            Vector2 origin = transform.position;
            Vector2 toward = ((Vector2)player.position + Vector2.up * 1.1f - origin).normalized;
            int phase = Phase;

            if (phase == 1)
            {
                Spawn(toward);
            }
            else if (phase == 2)
            {
                Spawn(Rotate(toward, -12f));
                Spawn(toward);
                Spawn(Rotate(toward, 12f));
            }
            else
            {
                // 8 向环形，留 90° 缺口；缺口每轮转 45°
                // 缺口中心落在两发之间，正好空出相邻的 2 个方向 = 90°
                float gapCenter = _volley * 45f + 22.5f;
                for (int i = 0; i < 8; i++)
                {
                    float angle = i * 45f;
                    if (Mathf.Abs(Mathf.DeltaAngle(angle, gapCenter)) < 45f) continue;
                    Spawn(new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad)));
                }
                _volley++;
            }
        }

        void Spawn(Vector2 direction)
        {
            ProjectilePool.Spawn(transform.position, direction.normalized * bulletSpeed,
                EnemyProjectile.Owner.Enemy, gameObject);
        }

        static Vector2 Rotate(Vector2 v, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        /// <summary>反射弹命中入口：只有这条路径能扣血，且一次命中只扣 1。</summary>
        public void OnReflectHit()
        {
            if (!IsActive || health == null) return;
            int before = Phase;
            health.TakeDamage(1, true, EnemyHealth.HitSource.Sword);
            AudioManager.Play("sfx_hit", 0.9f, 1.1f);
            CameraFollow.Shake(0.12f);
            if (health.IsAlive && Phase != before) SpawnCrackFx();
        }

        void SpawnCrackFx()
        {
            ArtLibrary art = ArtLibrary.Instance;
            Sprite sprite = art != null && art.parryFxFrames != null && art.parryFxFrames.Length > 1
                ? art.parryFxFrames[1] : null;
            if (sprite == null) return;
            for (int i = 0; i < 5; i++)
            {
                FxSprite fx = FxSprite.Spawn(sprite,
                    transform.position + new Vector3(Random.Range(-2f, 2f), Random.Range(-0.8f, 0.8f), 0f),
                    new Vector2(Random.Range(-3f, 3f), Random.Range(-3f, 1f)),
                    UiTheme.Rose, Random.Range(0.3f, 0.6f), Random.Range(1.2f, 2f), 25);
                fx.gravity = 12f;
            }
        }

        void OnDied(EnemyHealth enemy)
        {
            if (_died) return;
            _died = true;
            if (arenaGate != null) arenaGate.enabled = false;
            if (warning != null) warning.enabled = false;
            AudioManager.Play("sfx_boss_break", 1f, 1f);
            CameraFollow.Shake(0.6f);
            SpawnBroken();
            Current = null;
        }

        void SpawnBroken()
        {
            ArtLibrary art = ArtLibrary.Instance;
            if (art == null || art.bossBillboardBroken == null) return;
            for (int i = 0; i < art.bossBillboardBroken.Length * 4; i++)
            {
                Sprite sprite = art.bossBillboardBroken[i % art.bossBillboardBroken.Length];
                FxSprite fx = FxSprite.Spawn(sprite,
                    transform.position + new Vector3(Random.Range(-2.5f, 2.5f), Random.Range(-0.6f, 0.6f), 0f),
                    new Vector2(Random.Range(-4f, 4f), Random.Range(-1f, 5f)),
                    Color.white, Random.Range(0.8f, 1.4f), Random.Range(1.4f, 2.4f), 24);
                fx.gravity = 24f;
                fx.drag = 0.5f;
            }
        }
    }
}
