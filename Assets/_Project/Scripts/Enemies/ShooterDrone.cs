using UnityEngine;

namespace TiantaiDash
{
    /// <summary>
    /// 第二关射手无人机：悬停不动、进屏后先闪枪口 0.5s，再按间隔朝玩家水平射击。
    /// 它是真正的敌人（有血、有碰撞、能被反射弹秒杀），不是原来那个无碰撞预览。
    /// </summary>
    public sealed class ShooterDrone : MonoBehaviour
    {
        public Transform player;
        public Camera gameplayCamera;
        public SpriteRenderer muzzle;
        public Transform muzzleAnchor;
        public SpriteRenderer droneVisual;
        public EnemyHealth health;

        public float triggerX;
        public float warningSeconds = 0.5f;
        public float fireInterval = 1.8f;
        public float bulletSpeed = 12f;

        [Header("上下走位（触发后生效）")]
        [Tooltip("相对出生高度上下浮动范围")]
        public float verticalRange = 2.5f;
        [Tooltip("上下浮动速度")]
        public float verticalSpeed = 2f;

        enum Phase { Idle, Warning, Cooldown }
        Phase _phase;
        float _timer;
        float _originY;
        int _verticalDir = 1;

        void Awake()
        {
            if (health == null) health = GetComponent<EnemyHealth>();
            if (muzzle != null) muzzle.enabled = false;
            if (droneVisual == null) droneVisual = GetComponentInChildren<SpriteRenderer>();
            _originY = transform.position.y;
            // 旧场景里这两个字段序列化为 0，给个兜底，防止无人机不动
            if (verticalRange <= 0.01f) verticalRange = 2.5f;
            if (verticalSpeed <= 0.01f) verticalSpeed = 2f;
        }

        void Update()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying) return;
            if (health != null && !health.IsAlive) return;

            if (player == null)
            {
                PlayerHealth target = FindObjectOfType<PlayerHealth>();
                if (target == null) return;
                player = target.transform;
            }
            if (gameplayCamera == null) gameplayCamera = Camera.main;

            Animate();

            if (_phase != Phase.Idle) PatrolVertically();

            _timer += Time.deltaTime;
            if (_phase == Phase.Idle)
            {
                if (player.position.x < triggerX || !OnScreen()) return;
                _phase = Phase.Warning;
                _timer = 0f;
                AudioManager.Play("sfx_charge", 0.45f, 1f);
                return;
            }

            if (_phase == Phase.Warning)
            {
                if (muzzle != null)
                    muzzle.enabled = Mathf.FloorToInt(_timer * 12f) % 2 == 0;
                if (_timer >= warningSeconds)
                {
                    if (muzzle != null) muzzle.enabled = false;
                    Fire();
                    _phase = Phase.Cooldown;
                    _timer = 0f;
                }
                return;
            }

            if (_timer >= fireInterval)
            {
                _timer = 0f;
                if (OnScreen()) Fire();
            }
        }

        void PatrolVertically()
        {
            Vector3 p = transform.position;
            p.y += _verticalDir * verticalSpeed * Time.deltaTime;
            if (p.y >= _originY + verticalRange) { p.y = _originY + verticalRange; _verticalDir = -1; }
            else if (p.y <= _originY - verticalRange) { p.y = _originY - verticalRange; _verticalDir = 1; }
            transform.position = p;
        }

        void Fire()
        {
            Vector3 origin = muzzleAnchor != null ? muzzleAnchor.position : transform.position;
            // 每发都朝玩家当前胸口位置瞄，不再固定水平射
            Vector2 target = (Vector2)player.position + Vector2.up * 1.1f;
            Vector2 dir = (target - (Vector2)origin).normalized;
            ProjectilePool.Spawn(origin, dir * bulletSpeed,
                EnemyProjectile.Owner.Enemy, gameObject);
            AudioManager.Play("sfx_iai_draw", 0.45f, 1.15f);
        }

        bool OnScreen()
        {
            if (gameplayCamera == null) return true;
            Vector3 screen = gameplayCamera.WorldToViewportPoint(transform.position);
            return screen.z > 0f && screen.x >= -0.05f && screen.x <= 1.05f &&
                   screen.y >= -0.05f && screen.y <= 1.05f;
        }

        void Animate()
        {
            if (droneVisual == null) return;
            ArtLibrary art = ArtLibrary.Instance;
            if (art == null) return;
            Sprite sprite = art.FirstFrame(art.shooterDroneFrames);
            if (art.shooterDroneFrames != null && art.shooterDroneFrames.Length > 1)
                sprite = ArtLibrary.Pick(art.shooterDroneFrames, Time.time, 8f);
            if (sprite != null) droneVisual.sprite = sprite;
        }
    }
}
