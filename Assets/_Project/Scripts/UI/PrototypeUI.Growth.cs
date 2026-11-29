using System.Collections.Generic;
using UnityEngine;

namespace TiantaiDash
{
    public partial class PrototypeUI
    {
        const float GrowthNoticeLife = 0.84f;
        const int GrowthNoticeLimit = 4;

        struct GrowthNotice
        {
            public Sprite Icon;
            public string Text;
            public Color Color;
            public float At;
        }
        static readonly string[] GrowthNames = { "冲刺强化", "攻击强化", "跑酷强化", "生存强化" };
        static readonly string[] PickupNames = { "疾行核心", "金币磁场", "能量护盾", "得分狂热" };
        // 用属性而不是静态字段：partial class 的静态字段初始化顺序不保证跨文件按源码顺序，
        // 直接引用别的文件的静态字段会拿到默认 (0,0,0,0) 导致文字完全透明。
        static Color[] GrowthColors => UiTheme.GrowthColors;
        static Color[] PickupColors => UiTheme.PickupColors;

        UpgradeManager _growthArtSource;
        AudioSource _growthAudio;
        readonly int[] _lastPickupLevels = new int[4];
        readonly List<GrowthNotice> _growthNotices = new List<GrowthNotice>(GrowthNoticeLimit);
        float _growthEnergyAt = float.NegativeInfinity;
        int _lastEnergy;

        void UpdateGrowthArt(GameState state)
        {
            UpgradeManager source = UpgradeManager.Instance;
            if (_growthArtSource != source)
            {
                UnbindGrowthArt();
                _growthArtSource = source;
                if (source != null)
                {
                    for (int i = 0; i < _lastPickupLevels.Length; i++)
                        _lastPickupLevels[i] = source.GetLevel((PickupKind)i);
                    source.GrowthChanged += OnGrowthChanged;
                    source.PickupChanged += OnPickupChanged;
                    source.EnergyGained += OnGrowthEnergy;
                    source.GrowthBonusScored += OnGrowthBonus;
                }
            }
            if (state != GameState.Playing && state != GameState.Paused)
            {
                _growthNotices.Clear();
                _growthEnergyAt = float.NegativeInfinity;
            }
        }

        void UnbindGrowthArt()
        {
            if (_growthArtSource != null)
            {
                _growthArtSource.GrowthChanged -= OnGrowthChanged;
                _growthArtSource.PickupChanged -= OnPickupChanged;
                _growthArtSource.EnergyGained -= OnGrowthEnergy;
                _growthArtSource.GrowthBonusScored -= OnGrowthBonus;
            }
            _growthArtSource = null;
            _growthNotices.Clear();
            _growthEnergyAt = float.NegativeInfinity;
        }

        void OnGrowthEnergy(int energy)
        {
            _lastEnergy = energy;
            _growthEnergyAt = Time.time;
        }

        void OnGrowthBonus(int points)
        {
            if (GrowthFeedbackActive())
                ShowGrowthNotice(GrowthArt.Instance?.spark, $"成长得分 +{points}", ArtGold);
        }

        void OnGrowthChanged(GrowthKind kind, int level)
        {
            if (level <= 0 || !GrowthFeedbackActive()) return;
            GrowthArt art = GrowthArt.Instance;
            Color color = GrowthColors[(int)kind];
            ShowGrowthNotice(art != null ? art.Icon(kind, level) : null, GrowthNames[(int)kind] + " Lv." + level, color);
            if (art == null) return;
            Sprite accent = kind switch
            {
                GrowthKind.Dash => art.speedTrail,
                GrowthKind.Attack => art.attackBurst,
                GrowthKind.Survival => art.shieldFlash,
                _ => art.shockwave
            };
            PlayGrowthEffects(art, accent, color, level, true);
        }

        void OnPickupChanged(PickupKind kind, int level)
        {
            int index = (int)kind;
            int previous = _lastPickupLevels[index];
            _lastPickupLevels[index] = level;
            if (!GrowthFeedbackActive()) return;
            GrowthArt art = GrowthArt.Instance;
            Sprite icon = art != null ? art.Icon(kind) : null;
            Color color = PickupColors[index];
            if (level <= 0)
            {
                ShowGrowthNotice(icon, PickupNames[index] + " 已结束", ArtPaper);
                return;
            }

            float duration = _growthArtSource != null ? _growthArtSource.Settings.pickupDuration : 7f;
            ShowGrowthNotice(icon, PickupNames[index] + " Lv." + level
                + "  " + Mathf.CeilToInt(duration) + "s", color);
            if (art == null) return;
            Sprite accent = kind switch
            {
                PickupKind.SpeedCore => art.speedTrail,
                PickupKind.CoinField => art.coinAttract,
                PickupKind.EnergyShield => art.shieldFlash,
                _ => art.shockwave
            };
            PlayGrowthEffects(art, accent, color, level > previous ? level : 1, false);
        }

        static bool GrowthFeedbackActive()
        {
            GameManager gm = GameManager.Instance;
            return gm != null && gm.IsPlaying;
        }

        void ShowGrowthNotice(Sprite icon, string text, Color color)
        {
            if (_growthNotices.Count >= GrowthNoticeLimit)
                _growthNotices.RemoveAt(0);

            _growthNotices.Add(new GrowthNotice
            {
                Icon = icon,
                Text = text,
                Color = color,
                At = Time.time,
            });
        }

        void PlayGrowthEffects(GrowthArt art, Sprite accent, Color tint, int level, bool converge)
        {
            if (art.pickupSound != null)
            {
                if (_growthAudio == null)
                {
                    _growthAudio = gameObject.AddComponent<AudioSource>();
                    _growthAudio.playOnAwake = false;
                    _growthAudio.spatialBlend = 0f;
                }
                _growthAudio.pitch = 0.95f + 0.075f * level;
                AudioManager audio = AudioManager.Instance;
                float volume = audio != null ? audio.masterVolume : 1f;
                _growthAudio.PlayOneShot(art.pickupSound, volume * 0.48f);
            }
            if (health == null) return;

            Vector3 center = health.transform.position + Vector3.up;
            if (art.spark != null)
            {
                int count = 3 + level;
                for (int i = 0; i < count; i++)
                {
                    float angle = 0.4f + 2f * Mathf.PI * i / count;
                    Vector2 ray = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    Vector3 pos = center + (Vector3)(ray * (converge ? 1.6f : 0.26f));
                    Vector2 velocity = ray * (converge ? -4.2f : 3.3f);
                    FxSprite fx = FxSprite.Spawn(art.spark, pos, velocity, tint, 0.46f, 0.28f, 24);
                    fx.drag = converge ? 0f : 2.8f;
                }
            }
            if (accent != null)
            {
                FxSprite fx = FxSprite.Spawn(accent, center, Vector2.zero, Color.white,
                    0.56f, level == 3 ? 0.72f : 0.53f, 21);
                fx.grow = 0.35f + 0.14f * level;
            }
            if (level >= 2 && art.shockwave != null && accent != art.shockwave)
            {
                FxSprite ring = FxSprite.Spawn(art.shockwave, center, Vector2.zero, tint,
                    level == 3 ? 0.73f : 0.54f, 0.47f, 19);
                ring.grow = level == 3 ? 1.4f : 0.8f;
            }
        }

        void DrawGrowthProgress(float x, float y)
        {
            UpgradeManager growth = _growthArtSource;
            if (growth == null) return;

            float energyAge = Time.time - _growthEnergyAt;
            float energyPulse = ArtFade(energyAge, 0.42f);
            int energy = growth.BattleEnergy;
            if (energy == 0 && _lastEnergy == 3 && energyAge < 0.20f) energy = 3;
            HudLabel(new Rect(x, y, 84f, 21f), $"连杀 {growth.KillStreak}/3", 15, ArtInk);
            ArtStar(new Vector2(x + 89f, y + 10f), 4f + 2f * energyPulse, ArtGold);
            HudLabel(new Rect(x + 99f, y, 77f, 21f), $"能量 {energy}/3", 15, Color.Lerp(ArtInk, ArtGold, energyPulse));
        }

        void DrawActivePickups(float width, float height)
        {
            UpgradeManager growth = _growthArtSource;
            if (growth == null) return;

            int count = 0;
            for (int i = 0; i < PickupNames.Length; i++)
                if (growth.GetLevel((PickupKind)i) > 0) count++;
            if (count == 0) return;

            // 左下角只列临时强化；永久强化只在玩家头顶播报。
            GrowthArt art = GrowthArt.Instance;
            const float step = 27f;
            float centerY = height - 128f;
            float y = centerY - (count - 1) * step * 0.5f;
            int slot = 0;

            for (int i = 0; i < PickupNames.Length; i++)
            {
                PickupKind kind = (PickupKind)i;
                int level = growth.GetLevel(kind);
                if (level <= 0) continue;

                float rowY = y + slot * step;
                DrawGrowthIcon(art != null ? art.Icon(kind) : null,
                    new Rect(25f, rowY, 24f, 24f), 1f);
                HudLabel(new Rect(53f, rowY, 210f, 24f),
                    PickupNames[i] + " Lv." + level + " " + Mathf.CeilToInt(growth.Remaining(kind)) + "s",
                    14, PickupColors[i]);
                slot++;
            }
        }

        void DrawGrowthNoticeWorld()
        {
            // 队列逐条播放：新强化排队，不覆盖上一条。
            while (_growthNotices.Count > 0 && Time.time - _growthNotices[0].At >= GrowthNoticeLife)
                _growthNotices.RemoveAt(0);
            if (_growthNotices.Count == 0 || health == null) return;

            Camera camera = Camera.main;
            if (camera == null) return;

            Vector3 screen = camera.WorldToScreenPoint(health.transform.position + Vector3.up * 4.15f);
            if (screen.z <= 0f) return;

            GrowthNotice notice = _growthNotices[0];
            float age = Time.time - notice.At;
            float fade = Mathf.Clamp01((GrowthNoticeLife - age) / 0.26f);
            float pop = Mathf.SmoothStep(0.72f, 1.08f, age / 0.13f)
                        - 0.08f * Mathf.Clamp01((age - 0.13f) / 0.15f);

            float scale = Mathf.Max(0.001f, GUI.matrix.m00);
            Vector2 at = new Vector2(screen.x / scale, (Screen.height - screen.y) / scale);
            const float boxWidth = 210f;
            float iconSize = 29f * pop;
            float boxX = at.x - boxWidth * 0.5f;
            float boxY = at.y - 16f - age * 8f;
            float textX = boxX + 6f + iconSize + 6f;

            DrawGrowthIcon(notice.Icon, new Rect(boxX + 6f, boxY + 14f - iconSize * 0.5f,
                iconSize, iconSize), fade);
            Color color = notice.Color;
            color.a = fade;
            HudLabel(new Rect(textX, boxY, boxWidth - (textX - boxX) - 4f, 28f),
                notice.Text, 17, color, TextAnchor.MiddleLeft);
        }

        static void DrawGrowthIcon(Sprite sprite, Rect destination, float opacity)
        {
            if (sprite == null) return;
            Texture2D texture = sprite.texture;
            Rect pixels = sprite.textureRect;
            var uv = new Rect(pixels.x / texture.width, pixels.y / texture.height,
                pixels.width / texture.width, pixels.height / texture.height);
            Color saved = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, opacity);
            GUI.DrawTextureWithTexCoords(destination, texture, uv, true);
            GUI.color = saved;
        }
    }
}
