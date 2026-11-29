using UnityEngine;

namespace TiantaiDash
{
    /// <summary>
    /// 第二关的飞行物本体：敌方洋红弹 / 被弹反后的青色友方弹。
    /// 不使用物理碰撞事件（静态 Collider2D 互相不会触发），逐帧用重叠圆查目标，
    /// 这样射手、炮塔、广告牌这些没有刚体的对象也能被子弹稳定命中。
    /// </summary>
    public sealed class EnemyProjectile : MonoBehaviour
    {
        public enum Owner { Enemy, Player }

        [Header("运行参数")]
        public Owner owner;
        public Vector2 velocity;
        public float lifetime = 4f;
        public int damage = 1;

        [Header("引用")]
        public SpriteRenderer core;
        public SpriteRenderer trail;
        public CircleCollider2D hitbox;

        GameObject _ignoreOwner;
        float _ignoreOwnerUntil;
        bool _active;

        public bool IsActive => _active;
        public Vector2 Velocity => velocity;
        public Owner Side => owner;

        /// <summary>由对象池调用。同一个 GameObject 反复复用，不在这里 Instantiate。</summary>
        public void Activate(Vector3 position, Vector2 speed, Owner side, GameObject ignore)
        {
            transform.position = position;
            velocity = speed;
            owner = side;
            lifetime = side == Owner.Player ? 2f : 4f;
            damage = 1;
            _ignoreOwner = ignore;
            _ignoreOwnerUntil = Time.time + 0.15f;
            _active = true;
            gameObject.SetActive(true);

            ArtLibrary art = ArtLibrary.Instance;
            if (core != null)
            {
                // 贴图本身已有洋红/青色细节，别再用 color 乘一层纯色把细节洗掉
                core.sprite = side == Owner.Player
                    ? (art != null ? art.projectileReflectCore : null)
                    : (art != null ? art.projectileCore : null);
                core.color = Color.white;
            }
            if (trail != null)
            {
                trail.color = new Color(1f, 1f, 1f, side == Owner.Player ? 0.85f : 0.75f);
                float facing = speed.x < 0f ? -1f : 1f;
                trail.transform.localPosition = new Vector3(-facing * 0.16f, 0f, 0f);
                trail.transform.localRotation = Quaternion.Euler(0f, 0f, facing < 0f ? 180f : 0f);
            }
        }

        public void Deactivate()
        {
            if (!_active) return;
            _active = false;
            velocity = Vector2.zero;
            gameObject.SetActive(false);
            ProjectilePool.Release(this);
        }

        void Update()
        {
            if (!_active) return;

            GameManager gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying) return;   // 暂停 / 死亡 / 通关时冻结

            transform.position += (Vector3)(velocity * Time.deltaTime);
            lifetime -= Time.deltaTime;
            if (lifetime <= 0f || OutsideView())
            {
                Deactivate();
                return;
            }

            // 半径 0.22u：和视觉核心差不多大，宁可小一点也别"看不见的子弹打到人"
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, 0.22f);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] == null || !hits[i].enabled) continue;
                if (_ignoreOwner != null && Time.time < _ignoreOwnerUntil &&
                    hits[i].transform.IsChildOf(_ignoreOwner.transform)) continue;

                // 友军弹与敌弹对撞：互相湮灭，不计分
                EnemyProjectile other = hits[i].GetComponent<EnemyProjectile>();
                if (other != null && other != this && other.IsActive && other.owner != owner)
                {
                    other.Deactivate();
                    Flash(transform.position, new Color(1f, 1f, 1f, 0.8f), 0.9f);
                    Deactivate();
                    return;
                }

                if (owner == Owner.Enemy)
                {
                    PlayerHealth player = hits[i].GetComponentInParent<PlayerHealth>();
                    if (player == null || player.IsDead || player.IsInvulnerable) continue;
                    player.TakeDamage(damage);
                    Flash(transform.position, new Color(1f, 0.31f, 0.85f, 1f), 1.2f);
                    Deactivate();
                    return;
                }

                EnemyHealth enemy = hits[i].GetComponentInParent<EnemyHealth>();
                if (enemy == null || !enemy.IsAlive) continue;
                // 反射弹沿"劈到即死"结算：照常奖励玩家、触发击杀冲刺
                enemy.TakeDamage(9999, true, EnemyHealth.HitSource.Sword);
                Flash(transform.position, new Color(0.55f, 1f, 0.98f, 1f), 1.5f);
                Deactivate();
                return;
            }
        }

        /// <summary>被刀切碎：给一点顿帧和火花，让普通挥刀也能明确看到"打爆子弹"。</summary>
        public void Cut()
        {
            if (!_active) return;
            Vector3 at = transform.position;
            Flash(at, new Color(1f, 0.95f, 0.6f, 1f), 1.1f);
            SpawnCutFx(at);
            TimeJuice.HitStop(0.035f, 0.08f);
            CameraFollow.Shake(0.08f);
            AudioManager.Play("sfx_parry_cut", 0.8f, 1f);
            Deactivate();
        }

        static void SpawnCutFx(Vector3 at)
        {
            ArtLibrary art = ArtLibrary.Instance;
            if (art == null || art.parryFxFrames == null || art.parryFxFrames.Length == 0) return;
            for (int i = 0; i < Mathf.Min(2, art.parryFxFrames.Length); i++)
            {
                FxSprite fx = FxSprite.Spawn(art.parryFxFrames[i], at, Vector2.zero,
                    new Color(1f, 0.92f, 0.7f, 1f), 0.1f + i * 0.03f, 0.9f + i * 0.2f, 27);
                fx.drag = 0f;
                fx.grow = 0.4f;
            }
        }

        /// <summary>完美弹反：掉头、加速、换青色与友方归属。</summary>
        public void Reflect()
        {
            if (!_active) return;
            owner = Owner.Player;
            velocity = -velocity * 1.6f;
            lifetime = 2f;
            _ignoreOwnerUntil = Time.time + 0.08f;
            Flash(transform.position, new Color(0.7f, 1f, 1f, 1f), 1.8f);
            ActivateVisual();
        }

        void ActivateVisual()
        {
            ArtLibrary art = ArtLibrary.Instance;
            if (core != null)
            {
                core.sprite = art != null ? art.projectileReflectCore : core.sprite;
                core.color = Color.white;
            }
            if (trail != null)
            {
                trail.color = new Color(1f, 1f, 1f, 0.85f);
                float facing = velocity.x < 0f ? -1f : 1f;
                trail.transform.localPosition = new Vector3(-facing * 0.16f, 0f, 0f);
                trail.transform.localRotation = Quaternion.Euler(0f, 0f, facing < 0f ? 180f : 0f);
            }
        }

        static void Flash(Vector3 at, Color color, float scale)
        {
            ArtLibrary art = ArtLibrary.Instance;
            Sprite sprite = art != null && art.parryFxFrames != null && art.parryFxFrames.Length > 0
                ? art.parryFxFrames[0] : null;
            if (sprite == null) sprite = art != null ? art.sparkSprite : null;
            if (sprite == null) return;
            FxSprite fx = FxSprite.Spawn(sprite, at, Vector2.zero, color, 0.16f, scale, 26);
            fx.drag = 0f;
        }

        bool OutsideView()
        {
            Camera cam = Camera.main;
            if (cam == null) return false;
            Vector3 p = transform.position;
            float halfH = cam.orthographicSize + 4f;
            float halfW = halfH * cam.aspect + 4f;
            Vector3 center = cam.transform.position;
            return p.x < center.x - halfW || p.x > center.x + halfW ||
                   p.y < center.y - halfH || p.y > center.y + halfH;
        }
    }
}
