using System;
using UnityEngine;

namespace TiantaiDash
{
    /// <summary>生命、受击无敌闪烁、死亡只触发一次。</summary>
    public class PlayerHealth : MonoBehaviour
    {
        public int maxHealth = 3;
        public float invulnerableDuration = 0.8f;

        public int CurrentHealth { get; private set; }
        public int DamageTakenCount { get; private set; }

        public event Action<int, int> OnHealthChanged;
        public event Action OnDeath;
        /// <summary>真正扣到血之后触发（无敌帧内、冲刺无敌期内都不算）。计分器用它断链。</summary>
        public event Action OnDamaged;

        SpriteRenderer[] _renderers;
        DashController _dash;
        int _growthMaxHealth;
        double _invulnerableUntil;
        double _growthInvulnerableUntil;
        bool _dead;

        public bool IsInvulnerable => Time.timeAsDouble < Math.Max(_invulnerableUntil, _growthInvulnerableUntil);
        public bool IsDead => _dead;

        void Awake()
        {
            _renderers = GetComponentsInChildren<SpriteRenderer>(true);
            _dash = GetComponent<DashController>();
            CurrentHealth = maxHealth;
        }

        void Start()
        {
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        void Update()
        {
            if (_dead || _renderers == null || _renderers.Length == 0) return;

            bool visible = !IsInvulnerable || Mathf.Repeat(Time.unscaledTime, 0.12f) < 0.06f;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null) _renderers[i].enabled = visible;
            }
        }

        public void TakeDamage(int amount)
        {
            if (_dead || amount <= 0 || IsInvulnerable) return;

            var gm = GameManager.Instance;
            if (gm != null && !gm.IsPlaying) return;

            if (_dash != null && _dash.IsDashing && _dash.invincibleWhileDashing) return;

            var growth = UpgradeManager.Instance;
            if (growth != null && growth.TryBlockDamage(this)) return;

            growth?.InterruptStreak();
            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            DamageTakenCount++;

            AudioManager.Play("sfx_hurt", 0.9f, UnityEngine.Random.Range(0.95f, 1.05f));
            CameraFollow.Shake(0.55f);
            float extraProtection = growth != null && growth.GetLevel(GrowthKind.Survival) >= 3
                ? growth.Settings.hurtInvulnerabilityBonus : 0f;
            _invulnerableUntil = Time.timeAsDouble + invulnerableDuration;
            if (extraProtection > 0f) GrantGrowthInvulnerability(invulnerableDuration + extraProtection);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
            OnDamaged?.Invoke();

            if (CurrentHealth > 0) return;

            _dead = true;
            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Length; i++)
                    if (_renderers[i] != null) _renderers[i].enabled = true;
            }
            OnDeath?.Invoke();
        }

        public void Heal(int amount)
        {
            if (_dead) return;
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        internal void GrantGrowthInvulnerability(float seconds)
        {
            _growthInvulnerableUntil = Math.Max(_growthInvulnerableUntil, Time.timeAsDouble + seconds);
        }

        /// <summary>完美弹反的 0.15s 保护：和成长护盾共用一个无敌计时，不叠扣血逻辑。</summary>
        public void GrantParryInvulnerability(float seconds)
        {
            GrantGrowthInvulnerability(seconds);
        }

        internal void ResetGrowthProtection()
        {
            _growthInvulnerableUntil = 0d;
        }

        internal void SetGrowthMaxHealthBonus(int bonus)
        {
            int delta = bonus - _growthMaxHealth;
            if (delta == 0) return;

            _growthMaxHealth = bonus;
            maxHealth += delta;
            CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + Mathf.Max(0, delta));
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }

        public void ResetState()
        {
            _dead = false;
            CurrentHealth = maxHealth;
            _invulnerableUntil = 0d;
            ResetGrowthProtection();
            DamageTakenCount = 0;
            OnHealthChanged?.Invoke(CurrentHealth, maxHealth);
        }
    }
}
