using System.Collections.Generic;
using UnityEngine;

namespace TiantaiDash
{
    public partial class PrototypeUI
    {
        const float KillBurstLifetime = 0.85f;
        const float ScoreRollDuration = 0.30f;
        static Color RewardGold => UiTheme.RewardGold;
        static Color RewardOrange => UiTheme.RewardOrange;
        static Color RewardBlue => UiTheme.RewardBlue;
        static Color RewardBlueStrong => UiTheme.RewardBlueStrong;
        static Color RewardOutline => UiTheme.RewardOutline;

        struct KillScoreBurst
        {
            public Vector2 Viewport;
            public float Born;
            public int Points;
            public int Chain;
            public int Kills;
            public int Lane;
        }

        readonly List<KillScoreBurst> _killScoreBursts = new List<KillScoreBurst>(5);
        ScoreKeeper _scoreArtSource;
        int _scoreRollFrom, _scoreRollTo;
        float _scoreRollAt = -10f;
        bool _scoreArtPlaying;
        int _nextBurstLane;

        void UpdateScoreArt(bool playing)
        {
            if (_scoreArtSource != score)
            {
                UnbindScoreArt();
                _scoreArtSource = score;
                if (_scoreArtSource != null) _scoreArtSource.KillScored += OnKillScored;
            }

            float now = Time.unscaledTime;
            int total = _scoreArtSource != null ? _scoreArtSource.Score : 0;
            if (!playing || !_scoreArtPlaying || total < _scoreRollTo)
            {
                _scoreRollFrom = _scoreRollTo = total;
                _scoreRollAt = -10f;
                if (!playing || total == 0) _killScoreBursts.Clear();
            }
            else if (total != _scoreRollTo)
            {
                _scoreRollFrom = ReadRollingScore(now);
                _scoreRollTo = total;
                _scoreRollAt = now;
            }
            _scoreArtPlaying = playing;

            for (int i = _killScoreBursts.Count - 1; i >= 0; i--)
                if (now - _killScoreBursts[i].Born >= KillBurstLifetime) _killScoreBursts.RemoveAt(i);
        }

        void UnbindScoreArt()
        {
            if (_scoreArtSource != null) _scoreArtSource.KillScored -= OnKillScored;
            _scoreArtSource = null;
            _scoreArtPlaying = false;
            _killScoreBursts.Clear();
        }

        void OnDisable()
        {
            UnbindScoreArt();
            UnbindGrowthArt();
        }

        int ReadRollingScore(float now)
        {
            float remaining = ArtFade(now - _scoreRollAt, ScoreRollDuration);
            double eased = 1.0 - remaining * remaining * remaining;
            return (int)System.Math.Round(_scoreRollFrom + (_scoreRollTo - (double)_scoreRollFrom) * eased);
        }

        void DrawScoreArt(float width, float height, bool compact)
        {
            if (score == null) return;

            float now = Time.unscaledTime;
            float kick = Mathf.Sin(ArtFade(now - _scoreRollAt, 0.23f) * Mathf.PI);
            float y = compact ? height - 98f : 105f;
            float right = width - 26f;
            string total = ReadRollingScore(now).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            int fontSize = 24 + Mathf.RoundToInt(3f * kick);
            float digitsWidth = Mathf.Max(18f, total.Length * fontSize * 0.61f);
            var label = new Rect(right - digitsWidth - 57f, y, 52f, 27f);
            var digits = new Rect(right - digitsWidth, y - kick * 3f, digitsWidth, 27f);
            HudLabel(label, "得分", 15, ArtMuted, TextAnchor.MiddleRight);
            HudLabel(digits, total, fontSize,
                Color.Lerp(ArtInk, RewardOrange, kick * 0.72f), TextAnchor.MiddleRight);
        }

        void OnKillScored(int points, int chain, Vector3 position)
        {
            if (!_scoreArtPlaying || points <= 0 || Camera.main == null) return;

            Vector3 viewport = Camera.main.WorldToViewportPoint(position);
            if (viewport.z <= 0f) return;
            Vector2 anchor = new Vector2(Mathf.Clamp01(viewport.x), 1f - Mathf.Clamp01(viewport.y));
            float now = Time.unscaledTime;

            // 同屏相邻的同一拍击杀合并实得分数，其余击杀独立起跳。
            int last = _killScoreBursts.Count - 1;
            if (last >= 0)
            {
                KillScoreBurst burst = _killScoreBursts[last];
                if (now - burst.Born < 0.045f && (burst.Viewport - anchor).sqrMagnitude < 0.018f)
                {
                    burst.Viewport = (burst.Viewport * burst.Kills + anchor) / (burst.Kills + 1);
                    burst.Points += points;
                    burst.Chain = chain;
                    burst.Kills++;
                    _killScoreBursts[last] = burst;
                    return;
                }
            }

            if (_killScoreBursts.Count >= 5) _killScoreBursts.RemoveAt(0);
            _killScoreBursts.Add(new KillScoreBurst
            {
                Viewport = anchor,
                Born = now,
                Points = points,
                Chain = chain,
                Kills = 1,
                Lane = _nextBurstLane++ % 3
            });
        }

        void DrawKillScoreBursts(float width)
        {
            if (_killScoreBursts.Count == 0) return;

            float now = Time.unscaledTime;
            Camera camera = Camera.main;
            Vector3 player = camera != null && health != null
                ? camera.WorldToViewportPoint(health.transform.position + Vector3.up * 3.1f)
                : Vector3.zero;

            foreach (KillScoreBurst burst in _killScoreBursts)
            {
                float age = now - burst.Born;
                if (age < 0f || age >= KillBurstLifetime) continue;

                float intensity = Mathf.Clamp01((burst.Chain - 1) * 0.15f + (burst.Kills - 1) * 0.22f);
                float lane = burst.Lane == 0 ? 0f : burst.Lane == 1 ? -38f : 38f;
                float margin = Mathf.Min(116f, width * 0.32f);
                float top = width < 560f ? 280f : 164f;
                float headX = player.z > 0f ? player.x : burst.Viewport.x;
                float headY = player.z > 0f ? 1f - player.y : burst.Viewport.y;
                var anchor = new Vector2(
                    Mathf.Clamp(headX * width + lane, margin, width - margin),
                    Mathf.Clamp(headY * VirtualHeight - 83f - Mathf.Abs(lane) * 0.43f, top, VirtualHeight - 112f));

                var impact = new Vector2(burst.Viewport.x * width, burst.Viewport.y * VirtualHeight - 24f);
                DrawKillBurstParticles(impact, age, intensity);

                float enter = Mathf.Clamp01(age / 0.12f);
                float settle = Mathf.Clamp01((age - 0.12f) / 0.18f);
                float scale = age < 0.12f
                    ? Mathf.Lerp(0.61f, 1.34f, 1f - (1f - enter) * (1f - enter))
                    : Mathf.Lerp(1.34f, 1f, 1f - (1f - settle) * (1f - settle));
                float rise = 1f - Mathf.Pow(1f - age / KillBurstLifetime, 2f);
                float fade = 1f - ArtFade(age - 0.64f, KillBurstLifetime - 0.64f);
                float fadeEnd = Mathf.InverseLerp(0.82f, 1f, fade);
                float opacity = (1f - 0.75f * fade) * (1f - fadeEnd * fadeEnd);
                Vector2 point = anchor + Vector2.up * (-rise * 64f);
                Color blue = Color.Lerp(RewardBlue, RewardBlueStrong, intensity);
                blue.a = opacity;
                int fontSize = Mathf.RoundToInt((57f + 13f * intensity) * scale);
                DrawKillNumber(point, "+" + burst.Points, fontSize, blue);

                if (burst.Kills > 1 || burst.Chain > 1)
                {
                    string chain = burst.Kills > 1 ? burst.Kills + " 连杀" : burst.Chain + " 连击";
                    Color cream = ArtPaper;
                    cream.a = 1f - fade;
                    HudLabel(new Rect(point.x - 80f, point.y + 31f, 160f, 25f), chain,
                        19 + Mathf.RoundToInt(3f * intensity), cream, TextAnchor.MiddleCenter);
                }
            }
        }

        void DrawKillNumber(Vector2 point, string value, int size, Color color)
        {
            var box = new Rect(point.x - 125f, point.y - 37f, 250f, 74f);
            Color outline = RewardOutline;
            outline.a = color.a;
            const float edge = 1.75f;
            for (int corner = 0; corner < 4; corner++)
            {
                var offset = new Vector2(corner % 2 == 0 ? -edge : edge, corner < 2 ? -edge : edge);
                ArtLabel(new Rect(box.position + offset, box.size), value, size, outline,
                    TextAnchor.MiddleCenter, bold: true, hud: true);
            }
            ArtLabel(box, value, size, color, TextAnchor.MiddleCenter, bold: true, hud: true);
        }

        void DrawKillBurstParticles(Vector2 anchor, float age, float intensity)
        {
            if (age < 0.32f)
            {
                float t = age / 0.32f;
                float radius = Mathf.Lerp(12f, 68f + 30f * intensity, 1f - (1f - t) * (1f - t));
                Color ring = ArtGold;
                ring.a = (1f - t) * (0.55f + intensity * 0.20f);
                for (int i = 0; i < 12; i++)
                {
                    float angle = i * Mathf.PI / 6f;
                    var a = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.58f);
                    var b = new Vector2(Mathf.Cos(angle + 0.34f), Mathf.Sin(angle + 0.34f) * 0.58f);
                    ArtLine(anchor + a * radius, anchor + b * radius, 2f, ring);
                }
            }

            float flight = Mathf.Clamp01(age / 0.63f);
            if (flight >= 1f) return;
            int count = 6 + Mathf.RoundToInt(intensity * 4f);
            for (int i = 0; i < count; i++)
            {
                float angle = (199f + i * 157f / (count - 1)) * Mathf.Deg2Rad;
                float distance = (48f + i % 3 * 13f + 20f * intensity) * flight;
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
                offset.y += 46f * flight * flight;
                Color sparkle = i % 2 == 0 ? ArtPaper : RewardGold;
                sparkle.a = 1f - flight;
                Vector2 at = anchor + offset;
                if (i % 3 == 0)
                {
                    float r = Mathf.Lerp(6.5f, 2.5f, flight);
                    Color rim = ArtInk;
                    rim.a = sparkle.a;
                    ArtRound(new Rect(at.x - r, at.y - r, 2f * r, 2f * r), r, rim);
                    ArtRound(new Rect(at.x - r + 1.3f, at.y - r + 1.3f, 2f * r - 2.6f, 2f * r - 2.6f),
                        r, sparkle);
                }
                else ArtStar(at, (6f + i % 2 * 2f) * (1f - flight * 0.52f), sparkle);
            }
        }
    }
}
