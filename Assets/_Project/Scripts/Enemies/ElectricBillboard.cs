using UnityEngine;

namespace TiantaiDash
{
    /// <summary>
    /// 霓虹雨街的广告牌陷阱：玩家靠近时闪屏幕预警，然后向正下方放一道电流。
    /// 没有血量、不吃刀、不挡路；只有落点判定，靠横向走位/冲刺躲开。
    /// </summary>
    public sealed class ElectricBillboard : MonoBehaviour
    {
        public Transform player;
        public Camera gameplayCamera;
        public SpriteRenderer screen;
        public SpriteRenderer warning;

        [Tooltip("玩家进入牌子左侧多少米开始预警")]
        public float triggerDistance = 26f;
        public float warningSeconds = 0.6f;
        public float fireInterval = 2.2f;
        public float beamWidth = 0.5f;
        public int damage = 1;

        enum Phase { Idle, Warning, Cooldown }
        Phase _phase;
        float _timer;

        void Awake()
        {
            if (warning != null) warning.enabled = false;
        }

        void Start()
        {
            if (player == null)
            {
                PlayerHealth target = FindObjectOfType<PlayerHealth>();
                if (target != null) player = target.transform;
            }
            if (gameplayCamera == null) gameplayCamera = Camera.main;
            ShowFrame(false);
        }

        void Update()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying) return;
            if (player == null) return;

            _timer += Time.deltaTime;
            if (_phase == Phase.Idle)
            {
                if (player.position.x < transform.position.x - triggerDistance || !OnScreen()) return;
                _phase = Phase.Warning;
                _timer = 0f;
                AudioManager.Play("sfx_charge", 0.45f, 1f);
                return;
            }

            if (_phase == Phase.Warning)
            {
                bool blink = Mathf.FloorToInt(_timer * 12f) % 2 == 0;
                if (warning != null) warning.enabled = blink;
                ShowFrame(true);
                if (_timer >= warningSeconds)
                {
                    if (warning != null) warning.enabled = false;
                    Strike();
                    _phase = Phase.Cooldown;
                    _timer = 0f;
                }
                return;
            }

            ShowFrame(false);
            if (_timer >= fireInterval)
            {
                _timer = 0f;
                if (OnScreen())
                {
                    _phase = Phase.Warning;
                    AudioManager.Play("sfx_charge", 0.45f, 1f);
                }
            }
        }

        void Strike()
        {
            float x = transform.position.x;
            float top = transform.position.y - 0.9f;
            float bottom = player != null ? Mathf.Min(player.position.y - 1.5f, top - 4f) : top - 12f;
            float length = Mathf.Max(2f, top - bottom);

            SpawnBeam(x, (top + bottom) * 0.5f, length);
            AudioManager.Play("sfx_impact", 0.65f, 1.15f);
            CameraFollow.Shake(0.12f);

            PlayerHealth health = player != null ? player.GetComponent<PlayerHealth>() : null;
            bool inColumn = Mathf.Abs(player.position.x - x) < beamWidth * 0.5f + 0.35f;
            bool inHeight = player.position.y < top && player.position.y > bottom - 1f;
            if (health != null && !health.IsDead && inColumn && inHeight)
                health.TakeDamage(damage);

            SpawnSparks(new Vector3(x, bottom + 0.2f, 0f));
        }

        void SpawnBeam(float x, float y, float length)
        {
            ArtLibrary art = ArtLibrary.Instance;
            if (art == null || art.white == null) return;

            var go = new GameObject("Electric bolt");
            go.layer = GameLayers.Trigger;
            go.transform.position = new Vector3(x, y, 0f);

            var outer = go.AddComponent<SpriteRenderer>();
            outer.sprite = art.white;
            outer.drawMode = SpriteDrawMode.Tiled;
            outer.size = new Vector2(beamWidth, length);
            outer.color = new Color(0.72f, 0.45f, 1f, 0.78f);
            outer.sortingOrder = 24;

            var innerGo = new GameObject("Core");
            innerGo.transform.SetParent(go.transform, false);
            var inner = innerGo.AddComponent<SpriteRenderer>();
            inner.sprite = art.white;
            inner.drawMode = SpriteDrawMode.Tiled;
            inner.size = new Vector2(beamWidth * 0.45f, length);
            inner.color = new Color(1f, 0.95f, 1f, 1f);
            inner.sortingOrder = 25;

            Object.Destroy(go, 0.35f);
        }

        void SpawnSparks(Vector3 at)
        {
            ArtLibrary art = ArtLibrary.Instance;
            Sprite sprite = art != null ? art.sparkSprite : null;
            if (sprite == null) return;
            for (int i = 0; i < 6; i++)
            {
                FxSprite fx = FxSprite.Spawn(sprite, at,
                    new Vector2(Random.Range(-3f, 3f), Random.Range(0f, 4f)),
                    new Color(0.75f, 0.48f, 1f, 1f), Random.Range(0.18f, 0.35f),
                    Random.Range(0.8f, 1.4f), 26);
                fx.gravity = 18f;
            }
        }

        void ShowFrame(bool charging)
        {
            if (screen == null) return;
            ArtLibrary art = ArtLibrary.Instance;
            if (art == null) return;
            Sprite[] frames = charging ? art.bossBillboardCharge : art.bossBillboardIdle;
            Sprite sprite = art.FirstFrame(frames);
            if (frames != null && frames.Length > 1)
                sprite = ArtLibrary.Pick(frames, Time.time, charging ? 10f : 4f);
            if (sprite != null) screen.sprite = sprite;
        }

        bool OnScreen()
        {
            if (gameplayCamera == null) return true;
            Vector3 view = gameplayCamera.WorldToViewportPoint(transform.position);
            return view.z > 0f && view.x >= -0.05f && view.x <= 1.05f &&
                   view.y >= -0.05f && view.y <= 1.05f;
        }
    }
}
