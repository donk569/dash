using UnityEngine;

namespace TiantaiDash
{
    /// <summary>
    /// 第二关唯一的斩弹判定入口，叠加在现有剑判定之上，不碰原来的敌人伤害逻辑。
    /// 切碎：子弹消失 + 50 分；
    /// 完美弹反：TTI ≤ 窗口 → 反射、0.15s 无敌、顿帧、+200、刀鞘 +1；
    /// 同一次挥刀最多 1 次完美；2s 内 3 次完美触发连弹。
    /// </summary>
    public static class ParrySystem
    {
        public const float BasePerfectWindow = 0.18f;
        public const float ChainWindow = 2f;

        static readonly Vector3[] _samples = new Vector3[SwordSwing.SampleCount];
        static int _perfectSwing = -1;
        static int _lastDamageTaken = -1;
        static int _chain;
        static float _lastPerfectAt = -99f;
        static PlayerHealth _player;
        static ScoreKeeper _score;

        public static int Chain => _chain;

        public static void Reset()
        {
            _chain = 0;
            _perfectSwing = -1;
            _lastDamageTaken = -1;
            _lastPerfectAt = -99f;
            _player = null;
            _score = null;
        }

        /// <summary>由 PlayerCombat 在剑的有效判定帧调用。</summary>
        public static void Sweep(PlayerCombat combat)
        {
            if (combat == null || combat.sword == null) return;
            GameManager gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying) return;
            if (combat.dash != null && combat.dash.IsDashing) return;   // 冲刺穿弹，不可能弹反

            if (_player == null) _player = Object.FindObjectOfType<PlayerHealth>();
            if (_player == null) return;
            if (_score == null) _score = Object.FindObjectOfType<ScoreKeeper>();

            if (_lastDamageTaken >= 0 && _player.DamageTakenCount != _lastDamageTaken) BreakChain();
            _lastDamageTaken = _player.DamageTakenCount;
            if (_chain > 0 && Time.time - _lastPerfectAt > ChainWindow) BreakChain();

            // 比敌人判定更宽一点，保证普通挥刀也能稳定扫到高速子弹
            float radius = Mathf.Max(combat.CurrentRadius * 1.5f, 1.0f);
            combat.sword.SamplePoints(_samples);

            var all = ProjectilePool.All;
            for (int i = all.Count - 1; i >= 0; i--)
            {
                EnemyProjectile bullet = all[i];
                if (bullet == null || !bullet.IsActive || bullet.Side != EnemyProjectile.Owner.Enemy) continue;
                Vector3 now = bullet.transform.position;
                Vector3 prev = now - (Vector3)(bullet.Velocity * Time.deltaTime);
                if (!TouchesSword(now, radius) && !TouchesSword(prev, radius)) continue;

                if (IsPerfect(bullet, _player.transform.position))
                {
                    if (_perfectSwing == combat.AttackCount) { bullet.Cut(); continue; }
                    _perfectSwing = combat.AttackCount;
                    Perfect(bullet);
                }
                else
                {
                    bullet.Cut();
                    _score?.AddEvent(ScoreEvent.ParryCut);
                }
            }
        }

        static bool TouchesSword(Vector3 point, float radius)
        {
            float sqr = radius * radius;
            for (int i = 0; i < _samples.Length; i++)
                if ((_samples[i] - point).sqrMagnitude <= sqr) return true;
            return false;
        }

        static bool IsPerfect(EnemyProjectile bullet, Vector3 playerPosition)
        {
            float window = BasePerfectWindow;
            UpgradeManager growth = UpgradeManager.Instance;
            if (growth != null) window += 0.03f * growth.GetLevel(GrowthKind.Attack);

            Vector2 toPlayer = (Vector2)(playerPosition - bullet.transform.position);
            float distance = toPlayer.magnitude;
            float closing = Vector2.Dot(bullet.Velocity.normalized, toPlayer.normalized)
                            * bullet.Velocity.magnitude;
            // 背对玩家 / 几乎停住的子弹，按设计用 6u 距离兜底
            float tti = closing > 0.5f ? distance / closing : distance / 6f;
            return tti <= window;
        }

        static void Perfect(EnemyProjectile bullet)
        {
            bullet.Reflect();
            _player.GrantParryInvulnerability(0.15f);
            TimeJuice.HitStop(0.06f, 0.06f);
            CameraFollow.Shake(0.30f);
            AudioManager.Play("sfx_parry_perfect", 0.8f, 1f);
            _score?.AddEvent(ScoreEvent.ParryPerfect);
            BladeMemory.Add();
            SpawnParryFx(bullet.transform.position);

            if (Time.time - _lastPerfectAt <= ChainWindow) _chain++;
            else _chain = 1;
            _lastPerfectAt = Time.time;
            if (_chain >= 3 && _chain % 3 == 0)
            {
                _score?.AddEvent(ScoreEvent.ParryChain);
                AudioManager.Play("sfx_parry_chain", 0.7f, 1f);
                CameraFollow.Shake(0.18f);
            }
        }

        static void BreakChain()
        {
            _chain = 0;
            _lastPerfectAt = -99f;
        }

        static void SpawnParryFx(Vector3 at)
        {
            ArtLibrary art = ArtLibrary.Instance;
            if (art == null || art.parryFxFrames == null || art.parryFxFrames.Length == 0) return;
            for (int i = 0; i < art.parryFxFrames.Length; i++)
            {
                FxSprite fx = FxSprite.Spawn(art.parryFxFrames[i], at, Vector2.zero,
                    Color.white, 0.11f + i * 0.03f, 1.2f + i * 0.25f, 27);
                fx.drag = 0f;
                fx.grow = 0.6f;
            }
        }
    }
}
