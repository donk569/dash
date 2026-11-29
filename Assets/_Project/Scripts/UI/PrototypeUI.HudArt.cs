using System.Collections.Generic;
using UnityEngine;

namespace TiantaiDash
{
    public partial class PrototypeUI
    {
        const float HudMagnification = 1.30f;
        static Color ArtInk => UiTheme.Ink;
        static Color ArtPaper => UiTheme.Paper;
        static Color ArtRose => UiTheme.Rose;
        static Color ArtGold => UiTheme.Gold;
        static Color ArtMint => UiTheme.Mint;
        static Color ArtLavender => UiTheme.Lavender;
        static Color ArtMuted => UiTheme.Muted;

        readonly Dictionary<int, GUIStyle> _artStyles = new Dictionary<int, GUIStyle>();
        Font _artDisplayFont;
        Font _artTextFont;
        Font _hudRoundFont;
        Texture2D _artHeart;
        Texture2D _artSpark;
        Texture2D _healthFacet;
        bool _hudWasPlaying;
        int _shownHp, _oldHp, _shownCoins, _coinGain, _artChain;
        float _hpAt = -10f, _coinAt = -10f, _chainAt = -10f, _chainLostAt = -10f;
        float _dashReadyAt = -10f, _dashShown, _distanceShown;
        bool _dashWasReady;
        int _fadingChain;

        void ArtLabel(Rect rect, string text, int size, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, bool bold = false, bool outline = false, bool hud = false)
        {
            int key = size * 40 + (int)align * 4 + (bold ? 2 : 0) + (hud ? 1 : 0);
            if (!_artStyles.TryGetValue(key, out var style))
            {
                bool display = !hud && size >= 34;
                if (hud && _hudRoundFont == null)
                    _hudRoundFont = Resources.Load<Font>("UI/TiantaiHUDRound-Medium");
                if (display && _artDisplayFont == null)
                    _artDisplayFont = Resources.Load<Font>("UI/ZCOOLKuaiLe-Regular");
                if (!display && _artTextFont == null)
                    _artTextFont = Resources.Load<Font>("UI/TiantaiUIText-Regular");
                Font face = hud && _hudRoundFont != null ? _hudRoundFont : display ? _artDisplayFont : _artTextFont;
                style = new GUIStyle
                {
                    font = face != null ? face : _font,
                    fontSize = size,
                    alignment = align,
                    fontStyle = bold && !display && size >= 20 ? FontStyle.Bold : FontStyle.Normal,
                    clipping = TextClipping.Overflow
                };
                _artStyles.Add(key, style);
            }
            if (outline)
            {
                Color halo = color.grayscale > 0.65f ? ArtInk : ArtPaper;
                halo.a = color.a * 0.84f;
                style.normal.textColor = halo;
                GUI.Label(new Rect(rect.x - 0.75f, rect.y + 0.6f, rect.width, rect.height), text, style);
                GUI.Label(new Rect(rect.x + 0.75f, rect.y + 0.6f, rect.width, rect.height), text, style);
            }
            style.normal.textColor = color;
            GUI.Label(rect, text, style);
        }

        void HudLabel(Rect rect, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            ArtLabel(rect, text, size, color, align, outline: true, hud: true);
        }

        static void ArtRound(Rect rect, float radius, Color color)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
        }

        void ArtLine(Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 delta = b - a;
            if (delta.sqrMagnitude < 0.001f) return;
            Matrix4x4 matrix = GUI.matrix;
            GUI.matrix = matrix * Matrix4x4.TRS(a, Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg), Vector3.one);
            Fill(new Rect(0f, -width * 0.5f, delta.magnitude, width), color);
            GUI.matrix = matrix;
        }

        void ArtStar(Vector2 point, float size, Color color)
        {
            if (_artSpark == null)
            {
                const int side = 48;
                _artSpark = new Texture2D(side, side, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[side * side];
                for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    float dx = Mathf.Abs((x + 0.5f) / side * 2f - 1f);
                    float dy = Mathf.Abs((y + 0.5f) / side * 2f - 1f);
                    float contour = Mathf.Sqrt(dx) + Mathf.Sqrt(dy);
                    byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01((1.08f - contour) * 17f) * 255f);
                    pixels[y * side + x] = new Color32(255, 255, 255, alpha);
                }
                _artSpark.SetPixels32(pixels);
                _artSpark.Apply(false, true);
            }
            GUI.DrawTexture(new Rect(point.x - size * 0.78f, point.y - size, size * 1.56f, size * 2f),
                _artSpark, ScaleMode.StretchToFill, true, 0f, color, 0f, 0f);
        }

        void ArtCoin(Vector2 point, float radius, Color color)
        {
            ArtRound(new Rect(point.x - radius, point.y - radius + 2f, radius * 2f, radius * 2f), radius, ArtInk);
            ArtRound(new Rect(point.x - radius, point.y - radius, radius * 2f, radius * 2f), radius, ArtInk);
            ArtRound(new Rect(point.x - radius + 1.5f, point.y - radius + 1.5f, radius * 2f - 3f, radius * 2f - 3f), radius, color);
            ArtStar(point, radius * 0.52f, ArtInk);
        }

        static float ArtFade(float age, float duration) => 1f - Mathf.Clamp01(age / duration);

        float DashRatio()
        {
            if (dash == null || !dash.allowManualDash) return 0f;
            return dash.ManualDashReady ? 1f : Mathf.Clamp01(1f - dash.ManualDashCooldownLeft / dash.ManualCooldown);
        }

        void SampleHudArt(GameState state)
        {
            UpdateScoreArt(state == GameState.Playing);
            bool playing = state == GameState.Playing;
            bool animate = playing && _hudWasPlaying;
            float now = Time.unscaledTime;
            int hp = health != null ? health.CurrentHealth : 0;
            int coins = wallet != null ? wallet.TotalCollected : PlayerWallet.Coins;
            int chain = score != null ? score.Chain : 0;
            bool ready = dash != null && dash.ManualDashReady;
            float route = tracker != null ? tracker.Progress01 : 0f;
            if (animate)
            {
                if (hp != _shownHp) { _hpAt = now; _oldHp = _shownHp; }
                if (coins > _shownCoins) { _coinAt = now; _coinGain = coins - _shownCoins; }
                if (chain > _artChain) _chainAt = now;
                if (chain == 0 && _artChain > 0) { _chainLostAt = now; _fadingChain = _artChain; }
                if (ready && !_dashWasReady) _dashReadyAt = now;
                _dashShown = Mathf.Lerp(_dashShown, DashRatio(), 1f - Mathf.Exp(-Time.unscaledDeltaTime * 21f));
                _distanceShown = Mathf.Lerp(_distanceShown, route, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 16f));
            }
            else
            {
                _hpAt = _coinAt = _chainAt = _chainLostAt = _dashReadyAt = -10f;
                _dashShown = DashRatio();
                _distanceShown = route;
            }
            _shownHp = hp;
            _shownCoins = coins;
            _artChain = chain;
            _dashWasReady = ready;
            _hudWasPlaying = playing;
        }

        Texture2D BuildHeart()
        {
            const int side = 64;
            var tex = new Texture2D(side, side, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[side * side];
            for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                float px = (x + 0.5f) / side * 2.62f - 1.31f;
                float py = (y + 0.5f) / side * 2.62f - 1.29f;
                float baseTerm = px * px + py * py - 1f;
                float implicitValue = baseTerm * baseTerm * baseTerm - px * px * py * py * py;
                byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - implicitValue * 22f) * 255f);
                pixels[y * side + x] = new Color32(255, 255, 255, alpha);
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        void HeartStamp(Vector2 at, float size, float fill)
        {
            if (_artHeart == null) _artHeart = BuildHeart();
            var rect = new Rect(at.x - size / 2f, at.y - size / 2f, size, size);
            GUI.DrawTexture(new Rect(rect.x, rect.y + 2f, size, size), _artHeart, ScaleMode.StretchToFill, true, 0f, ArtInk, 0f, 0f);
            GUI.DrawTexture(rect, _artHeart, ScaleMode.StretchToFill, true, 0f, ArtPaper, 0f, 0f);
            GUI.DrawTexture(new Rect(rect.x + 2f, rect.y + 2f, size - 4f, size - 4f), _artHeart,
                ScaleMode.StretchToFill, true, 0f, Color.Lerp(ArtLavender, ArtRose, fill), 0f, 0f);
            if (fill > 0.65f) ArtRound(new Rect(at.x - size * 0.22f, at.y - size * 0.22f, 4.5f, 2.7f), 2f, ArtPaper);
        }

        void DrawHealthFacets(float now, int columns)
        {
            if (health == null) return;
            int max = Mathf.Min(health.maxHealth, 12);
            float age = now - _hpAt;
            float fade = ArtFade(age, 0.26f);
            int hp = health.CurrentHealth;

            for (int i = 0; i < max; i++)
            {
                bool changed = (i < hp) != (i < _oldHp);
                float fill = i < hp ? 1f : 0f;
                if (changed) fill = Mathf.Lerp(fill, i < _oldHp ? 1f : 0f, fade);
                float lift = changed ? Mathf.Sin(fade * Mathf.PI) * 3.5f : 0f;
                Vector2 at = new Vector2(26f + i % columns * 29f, 25f + i / columns * 17f - lift);
                DrawHealthFacet(at, fill);
                if (lift > 0f && hp > _oldHp)
                    ArtStar(at + new Vector2(13f, -4f - lift), 3f * fade, ArtGold);
                if (i >= hp && i < _oldHp && age >= 0f && age < 0.35f)
                    DrawHealthBreak(at, age);
            }
        }

        void DrawHealthBreak(Vector2 point, float age)
        {
            float flash = ArtFade(age, 0.13f);
            if (flash > 0f)
            {
                Color light = ArtPaper;
                light.a = flash;
                GUI.DrawTexture(new Rect(point.x, point.y, 23f, 14f), _healthFacet,
                    ScaleMode.StretchToFill, true, 0f, light, 0f, 0f);
                ArtLine(point + new Vector2(13f, 0f), point + new Vector2(8f, 13f), 1.8f,
                    new Color(ArtInk.r, ArtInk.g, ArtInk.b, flash));
            }
            float remaining = ArtFade(age, 0.35f);
            float spread = 1f - remaining * remaining;
            Color chip = ArtRose;
            chip.a = remaining;
            Vector2 left = point + new Vector2(6f - 9f * spread, 4f - 8f * spread);
            Vector2 right = point + new Vector2(16f + 10f * spread, 7f + 7f * spread);
            ArtLine(left, left + new Vector2(-4f, 5f) * remaining, 3f, chip);
            ArtLine(right, right + new Vector2(4f, -5f) * remaining, 3f, chip);
        }

        void DrawHealthFacet(Vector2 point, float filled)
        {
            if (_healthFacet == null)
            {
                const int width = 42;
                const int height = 24;
                _healthFacet = new Texture2D(width, height, TextureFormat.RGBA32, false)
                    { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
                var pixels = new Color32[width * height];
                for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    float cut = y * 0.37f;
                    float edge = Mathf.Min(x - cut, width - 1 - x - (height - 1 - y) * 0.37f);
                    byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(edge + 0.5f) * 255f);
                    pixels[y * width + x] = new Color32(255, 255, 255, alpha);
                }
                _healthFacet.SetPixels32(pixels);
                _healthFacet.Apply(false, true);
            }
            var shape = new Rect(point.x, point.y, 21f, 13f);
            GUI.DrawTexture(shape, _healthFacet, ScaleMode.StretchToFill, true, 0f, ArtInk, 0f, 0f);
            var face = new Rect(point.x + 1.25f, point.y + 1.15f, 18.5f, 10.5f);
            Color empty = Color.Lerp(UiTheme.Rule, UiTheme.Paper, 0.25f);
            Color active = Color.Lerp(UiTheme.Rose, UiTheme.Ink, 0.25f);
            GUI.DrawTexture(face, _healthFacet, ScaleMode.StretchToFill, true, 0f,
                Color.Lerp(empty, active, filled), 0f, 0f);
            ArtLine(point + new Vector2(4.5f, 3.1f), point + new Vector2(16f, 3.1f), 1f,
                Color.Lerp(ArtLavender, ArtPaper, filled));
        }

        void DrawDashFeathers(float now, float y, bool narrow)
        {
            if (dash == null || !dash.allowManualDash) return;
            bool ready = dash.ManualDashReady;
            float punch = ArtFade(now - _dashReadyAt, 0.26f);
            HudLabel(new Rect(26f, y - 12f, 46f, 24f), "冲刺", 17, ArtInk);
            for (int i = 0; i < 5; i++)
            {
                float fade = Mathf.Clamp01(_dashShown * 5f - i);
                float x = 78f + i * (narrow ? 13f : 16f);
                Vector2 top = new Vector2(x + 7f, y - 7f);
                Vector2 tip = new Vector2(x, y + 4f);
                ArtLine(tip, top, 8f, ArtInk);
                ArtLine(tip, top, 5.5f, Color.Lerp(ArtLavender, ArtMint, fade));
                ArtLine(tip, Vector2.Lerp(tip, top, fade), 2f, ArtPaper);
            }
            HudLabel(new Rect(narrow ? 148f : 164f, y - 12f, 64f, 24f),
                ready ? "就绪" : Mathf.CeilToInt(dash.ManualDashCooldownLeft) + "秒",
                16 + Mathf.RoundToInt(2f * punch), ready ? ArtInk : ArtMuted);
            if (punch > 0f) ArtStar(new Vector2(narrow ? 184f : 201f, y - 7f), 5f * punch, ArtPaper);
        }

        static Vector2 RoofPoint(float x, float width, float y, float t)
        {
            float rise = Mathf.Max(0f, 1f - Mathf.Abs(t - 0.5f) * 2f) * 13f;
            return new Vector2(x + width * t, y - rise);
        }

        void DrawRoofRoute(float x, float width, float y)
        {
            if (tracker == null || width < 35f) return;
            float p = _distanceShown;
            const int steps = 12;
            for (int i = 0; i < steps; i++)
            {
                float from = i / (float)steps;
                float to = (i + 1f) / steps;
                Vector2 start = RoofPoint(x, width, y, from);
                Vector2 end = RoofPoint(x, width, y, to);
                ArtLine(start, end - Vector2.right * 4f, 3.8f, ArtPaper);
                ArtLine(start, end - Vector2.right * 4f, 1.55f, ArtMuted);
                if (p > from)
                    ArtLine(start, p >= to ? end - Vector2.right * 4f : RoofPoint(x, width, y, p), 2.5f, ArtRose);
            }
            Vector2 flag = RoofPoint(x, width, y, 1f);
            ArtLine(flag, flag + Vector2.up * -15f, 2f, ArtInk);
            ArtLine(flag + new Vector2(1f, -12f), flag + new Vector2(9f, -12f), 5f, ArtInk);
            ArtLine(flag + new Vector2(1f, -12f), flag + new Vector2(8f, -12f), 3f, ArtPaper);
            Vector2 player = RoofPoint(x, width, y, p);
            ArtRound(new Rect(player.x - 7f, player.y - 7f, 14f, 14f), 7f, ArtInk);
            ArtRound(new Rect(player.x - 5f, player.y - 5f, 10f, 10f), 5f, ArtPaper);
            ArtStar(player, 3.7f, ArtRose);

            string distance = $"{Mathf.RoundToInt(tracker.CurrentDistance)} / {Mathf.RoundToInt(tracker.TotalDistance)} 米";
            HudLabel(new Rect(x - 18f, y - 54f, width + 36f, 31f), distance, 22,
                ArtInk, TextAnchor.MiddleCenter);
        }

        /// <summary>广告牌 Boss 的 9 段血条，只在 Boss 战进行中显示。</summary>
        void DrawBossBar(float vw)
        {
            BillboardBoss boss = BillboardBoss.Current;
            if (boss == null || !boss.IsActive) return;

            const int segments = BillboardBoss.MaxHealth;
            const float segW = 22f;
            const float gap = 3f;
            float total = segments * segW + (segments - 1) * gap;
            float x = (vw - total) * 0.5f;
            float y = 200f;   // 720 虚拟高度下，避开车程条（约 y=55 屏幕像素）

            HudLabel(new Rect(x, y - 20f, total, 18f),
                "广告牌狙击手 · 阶段 " + boss.Phase, 13, UiTheme.Rose, TextAnchor.MiddleCenter);
            for (int i = 0; i < segments; i++)
            {
                Color color = i < boss.Health ? UiTheme.Rose : Color.Lerp(UiTheme.Ink, UiTheme.Paper, 0.18f);
                color.a = i < boss.Health ? 0.95f : 0.45f;
                Fill(new Rect(x + i * (segW + gap), y, segW, 6f), color);
            }
            HudLabel(new Rect(x, y + 8f, total, 16f),
                "反射弹命中 " + boss.Health + "/" + segments, 12, UiTheme.Paper, TextAnchor.MiddleCenter);
        }

        void DrawHudArt(GameManager gm, float vw)
        {
            float now = Time.unscaledTime;
            Matrix4x4 worldMatrix = GUI.matrix;
            GUI.matrix = worldMatrix * Matrix4x4.Scale(new Vector3(HudMagnification, HudMagnification, 1f));
            float width = vw / HudMagnification;
            float height = VirtualHeight / HudMagnification;
            bool narrow = width < 900f;
            int columns = narrow ? 3 : 5;
            bool stacked = width < 350f;
            float dashY = HudDashY(columns, stacked);
            DrawHealthFacets(now, columns);
            DrawDashFeathers(now, dashY, narrow);

            DrawGrowthProgress(25f, dashY + 11f);
            DrawActivePickups(width, height);

            if (width >= 520f)
            {
                float x = narrow ? 212f : Mathf.Max(238f, width * 0.25f);
                float right = narrow ? 120f : Mathf.Max(140f, width * 0.145f);
                DrawRoofRoute(x, width - x - right, 76f);
            }
            else DrawRoofRoute(40f, Mathf.Max(35f, width - 80f), dashY + 112f);

            DrawTimeAndWallet(gm, width, now, stacked ? 22f : 0f);
            DrawScoreArt(width, height, width < 520f);
            DrawChainMeter(width, width < 520f ? dashY + 150f : 162f);
            if (gm.CurrentState == GameState.Playing && dash != null && dash.IsDashing)
                HudLabel(new Rect(width - 173f, height - 55f, 146f, 28f),
                    "冲刺中", 20, ArtGold, TextAnchor.MiddleRight);

            GUI.matrix = worldMatrix;
            DrawWorldHud(now);
            DrawGrowthNoticeWorld();
            DrawKillScoreBursts(vw);
        }

        float HudDashY(int columns, bool stacked)
        {
            int maxFacets = health != null ? Mathf.Min(health.maxHealth, 12) : 0;
            return (stacked ? 84f : 58f) + 17f * Mathf.Max(0, (maxFacets - 1) / columns);
        }

        void DrawTimeAndWallet(GameManager gm, float vw, float now, float clockOffset)
        {
            float age = now - _coinAt;
            float kick = Mathf.Sin(ArtFade(age, 0.27f) * Mathf.PI);
            Vector2 coinAt = new Vector2(vw - 102f, 37f - 4f * kick);
            ArtCoin(coinAt, 13f + 2f * kick, ArtGold);
            HudLabel(new Rect(vw - 79f, 18f - 2f * kick, 60f, 36f), _shownCoins.ToString(),
                26 + Mathf.RoundToInt(2f * kick), ArtInk);
            Vector2 watch = new Vector2(vw - 103f, 67f + clockOffset);
            ArtRound(new Rect(watch.x - 7f, watch.y - 7f, 14f, 14f), 7f, ArtMuted);
            ArtRound(new Rect(watch.x - 5f, watch.y - 5f, 10f, 10f), 5f, ArtPaper);
            ArtLine(watch + new Vector2(0f, -4f), watch, 1.4f, ArtMuted);
            ArtLine(watch, watch + new Vector2(3f, 1f), 1.4f, ArtMuted);
            HudLabel(new Rect(vw - 87f, 56f + clockOffset, 78f, 24f), gm.RunTime.ToString("0.0") + "s", 17, ArtMuted);
            HudLabel(new Rect(vw - 117f, 83f + clockOffset, 91f, 22f), "v" + Application.version, 13,
                ArtMuted, TextAnchor.MiddleRight);
            float remaining = ArtFade(age, 0.53f);
            if (remaining <= 0f) return;
            Color rise = ArtInk;
            rise.a = remaining;
            HudLabel(new Rect(coinAt.x - 50f, 24f - 17f * (1f - remaining), 35f, 23f),
                "+" + _coinGain, 17, rise, TextAnchor.MiddleRight);
            ArtStar(coinAt + new Vector2(-13f - 6f * (1f - remaining), -10f), 5f * remaining, ArtPaper);
        }

        void DrawChainMeter(float vw, float y)
        {
            if (score == null || score.Chain <= 0) return;
            HudLabel(new Rect(vw - 105f, y - 24f, 79f, 23f), "×" + score.Multiplier.ToString("0.0"),
                21, ArtInk, TextAnchor.MiddleRight);
            for (int i = 0; i < 5; i++)
                ArtStar(new Vector2(vw - 27f - i * 13f, y), 4f,
                    score.ChainRatio * 5f > i ? ArtInk : ArtPaper);
        }

        void DrawWorldHud(float now)
        {
            if (health == null || Camera.main == null) return;
            Camera camera = Camera.main;
            Vector3 screen = camera.WorldToScreenPoint(health.transform.position + Vector3.up * 3.1f);
            if (screen.z <= 0f) return;
            float scale = GUI.matrix.m00;
            Vector2 at = new Vector2(screen.x / scale, (Screen.height - screen.y) / scale);

            float tail = ArtFade(now - _chainLostAt, 0.22f);
            if (score != null && (score.Chain > 0 || tail > 0f))
            {
                float lift = ArtFade(now - _chainAt, 0.21f);
                Color comboColor = score.ChainWarning ? ArtGold : ArtPaper;
                comboColor.a = score.Chain > 0 ? 1f : tail;
                int chain = score.Chain > 0 ? score.Chain : _fadingChain;
                HudLabel(new Rect(at.x - 64f, at.y - 28f - 8f * lift - (1f - comboColor.a) * 7f, 128f, 32f),
                    "×" + chain, 26 + Mathf.RoundToInt(lift * 6f), comboColor, TextAnchor.MiddleCenter);
            }
            if (iai == null || !iai.IsCharging) return;
            Vector3 charge = camera.WorldToScreenPoint(iai.transform.position + Vector3.up * 2.05f);
            if (charge.z <= 0f) return;
            const float barWidth = 50f * HudMagnification;
            Vector2 begin = new Vector2(charge.x / scale - barWidth * 0.5f, (Screen.height - charge.y) / scale);
            float p = Mathf.Clamp01(iai.ChargeRatio);
            ArtLine(begin, begin + Vector2.right * barWidth, 5f * HudMagnification, ArtInk);
            ArtLine(begin, begin + Vector2.right * (barWidth * p), 3f * HudMagnification,
                iai.IsFull ? ArtPaper : Color.Lerp(ArtMint, ArtGold, p));
            if (iai.Stages == null) return;
            for (int i = 1; i < iai.Stages.Length; i++)
                ArtStar(begin + Vector2.right * (barWidth * Mathf.Clamp01(iai.Stages[i].threshold)),
                    2.8f * HudMagnification, ArtPaper);
        }

        void OnDestroy()
        {
            if (_artHeart != null) Destroy(_artHeart);
            if (_artSpark != null) Destroy(_artSpark);
            if (_healthFacet != null) Destroy(_healthFacet);
            if (_white != null) Destroy(_white);
        }
    }
}
