using System.Collections.Generic;
using UnityEngine;

namespace TiantaiDash
{
    /// <summary>飞行物对象池：同屏上限 24，避免战斗中反复 Instantiate。</summary>
    public static class ProjectilePool
    {
        public const int MaxActive = 24;

        static readonly List<EnemyProjectile> _all = new List<EnemyProjectile>();
        static Transform _root;
        static Material _fallbackUnlit;

        static Material Unlit(ArtLibrary art)
        {
            if (art != null && art.projectileUnlit != null) return art.projectileUnlit;
            if (_fallbackUnlit == null)
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader != null) _fallbackUnlit = new Material(shader);
            }
            return _fallbackUnlit;
        }

        /// <summary>只读语义：调用方不许改列表，只遍历做判定。</summary>
        public static List<EnemyProjectile> All => _all;

        public static int ActiveCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _all.Count; i++) if (_all[i] != null && _all[i].IsActive) count++;
                return count;
            }
        }

        public static EnemyProjectile Spawn(Vector3 at, Vector2 velocity,
            EnemyProjectile.Owner owner, GameObject ignore = null)
        {
            if (ActiveCount >= MaxActive) return null;

            EnemyProjectile projectile = null;
            for (int i = 0; i < _all.Count; i++)
            {
                if (_all[i] != null && !_all[i].IsActive)
                {
                    projectile = _all[i];
                    break;
                }
            }
            if (projectile == null)
            {
                if (_root == null)
                {
                    var root = new GameObject("Projectile Pool");
                    root.layer = GameLayers.Enemy;
                    _root = root.transform;
                }
                projectile = Create(_root);
                _all.Add(projectile);
            }

            projectile.Activate(at, velocity, owner, ignore);
            return projectile;
        }

        public static void Release(EnemyProjectile projectile)
        {
            if (projectile == null) return;
            if (projectile.gameObject.activeSelf) projectile.gameObject.SetActive(false);
        }

        public static void Clear()
        {
            for (int i = 0; i < _all.Count; i++)
                if (_all[i] != null && _all[i].IsActive) _all[i].Deactivate();
        }

        static EnemyProjectile Create(Transform parent)
        {
            var go = new GameObject("Projectile");
            go.layer = GameLayers.Enemy;
            go.transform.SetParent(parent, false);

            EnemyProjectile bullet = go.AddComponent<EnemyProjectile>();
            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.useFullKinematicContacts = false;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.18f;
            bullet.hitbox = col;

            ArtLibrary art = ArtLibrary.Instance;
            Material unlit = Unlit(art);
            var trailGo = new GameObject("Trail");
            trailGo.transform.SetParent(go.transform, false);
            var trail = trailGo.AddComponent<SpriteRenderer>();
            trail.sprite = art != null ? art.projectileTrail : null;
            trail.sharedMaterial = unlit;
            trail.sortingOrder = 25;
            bullet.trail = trail;

            var coreGo = new GameObject("Core");
            coreGo.transform.SetParent(go.transform, false);
            var core = coreGo.AddComponent<SpriteRenderer>();
            core.sprite = art != null ? art.projectileCore : null;
            core.sharedMaterial = unlit;
            core.sortingOrder = 26;
            bullet.core = core;

            go.SetActive(false);
            return bullet;
        }
    }
}
