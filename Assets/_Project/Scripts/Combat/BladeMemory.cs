using UnityEngine;

namespace TiantaiDash
{
    /// <summary>
    /// 刀记子弹：每次完美弹反存 1 发记忆（上限 3），只在满蓄奥义释放时扇形射出。
    /// 纯计数，不生成常驻对象；关卡重开由 GameBootstrap 调 Reset 清空。
    /// </summary>
    public static class BladeMemory
    {
        public const int Capacity = 3;
        static int _count;

        public static int Count => _count;
        public static bool Full => _count >= Capacity;

        public static void Reset() { _count = 0; }

        public static void Add()
        {
            if (_count >= Capacity) return;
            _count++;
            AudioManager.Play("sfx_select", 0.4f, 1f + _count * 0.12f);
        }

        /// <summary>满蓄（第三段）松开时调用：按存货数量从刀尖扇形射出。</summary>
        public static void ReleaseFan(Transform player, bool facingRight)
        {
            int shots = _count;
            if (shots <= 0 || player == null) return;
            _count = 0;

            float face = facingRight ? 1f : -1f;
            Vector3 origin = player.position + new Vector3(face * 0.95f, 1.45f, 0f);
            float[] angles = shots >= 3 ? new float[] { -20f, 0f, 20f }
                           : shots == 2 ? new float[] { -12f, 12f }
                           : new float[] { 0f };

            for (int i = 0; i < angles.Length; i++)
            {
                float rad = angles[i] * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad) * face, Mathf.Sin(rad));
                ProjectilePool.Spawn(origin, dir * 20f, EnemyProjectile.Owner.Player);
            }

            CameraFollow.Shake(0.35f);
            AudioManager.Play("sfx_iai_slash", 0.8f, 1.1f);
        }
    }
}
