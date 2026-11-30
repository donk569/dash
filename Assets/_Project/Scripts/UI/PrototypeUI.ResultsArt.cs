using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TiantaiDash
{
    public partial class PrototypeUI
    {
        /// <summary>死亡动画播放完再弹失败面板，避免动画被面板盖住。</summary>
        const float DeathPanelDelay = 0.78f;

        GameState _resultState;
        float _resultEnteredAt;
        float _resultLeavingAt = -1f;
        GUIStyle _modalTextStyle;
        readonly GUIContent _modalTextContent = new GUIContent();

        float ResultAge => Time.unscaledTime - _resultEnteredAt;
        float ResultExit => _resultLeavingAt < 0f ? 0f
            : ModalArt.Ease((Time.unscaledTime - _resultLeavingAt) / ModalArt.CloseSeconds);

        void TrackResultPresentation(GameState state)
        {
            if (_resultState == state) return;
            _resultState = state;
            _resultEnteredAt = Time.unscaledTime;
            _resultLeavingAt = -1f;
        }

        float Reveal(float delay, float seconds = ModalArt.OpenSeconds) =>
            ModalArt.Ease((ResultAge - delay) / seconds);

        Rect ResultFrame(float vw, float preferredWidth)
        {
            float gutter = Mathf.Min(28f, vw * .08f);
            float width = Mathf.Min(preferredWidth, vw - 2f * gutter);
            return new Rect((vw - width) * .5f, 0f, width, VirtualHeight);
        }

        void DrawResultBackdrop(float vw)
        {
            if (Event.current.type != EventType.Repaint) return;
            float opacity = Reveal(0f);
            if (_resultLeavingAt >= 0f)
            {
                var transition = pauseMenu != null ? pauseMenu.transition : null;
                if (transition != null && transition.group != null)
                {
                    // Hand the darkening over to the scene fade without exposing a brighter frame.
                    float cover = transition.group.alpha;
                    float opacityTarget = ModalArt.Dim.a * opacity;
                    opacity = Mathf.Max(0f, opacityTarget - cover)
                        / (ModalArt.Dim.a * Mathf.Max(.001f, 1f - cover));
                }
                else opacity *= 1f - ResultExit;
            }
            Fill(new Rect(0f, 0f, vw, VirtualHeight), ModalArt.Fade(ModalArt.Dim, opacity));
        }

        void ResultText(Rect rect, string text, int size, Color color, float opacity, string fitTo = null)
        {
            float exit = ResultExit;
            if (Event.current.type != EventType.Repaint || opacity <= 0f || exit >= 1f) return;
            if (_modalTextStyle == null)
            {
                _modalTextStyle = new GUIStyle
                {
                    font = MenuArt.SharedFont != null ? MenuArt.SharedFont : _font,
                    alignment = TextAnchor.MiddleCenter,
                    clipping = TextClipping.Clip
                };
            }

            _modalTextStyle.fontSize = size;
            _modalTextContent.text = fitTo ?? text;
            float width = _modalTextStyle.CalcSize(_modalTextContent).x;
            if (width > rect.width)
                _modalTextStyle.fontSize = Mathf.Max(1, Mathf.FloorToInt(size * rect.width / width));
            _modalTextContent.text = text;
            _modalTextStyle.normal.textColor = ModalArt.Fade(color, opacity * (1f - exit));
            rect.y += 8f * (1f - opacity) - 5f * exit;
            GUI.Label(rect, _modalTextContent, _modalTextStyle);
        }

        void ResultHeading(Rect frame, string title, float top)
        {
            float fade = Reveal(.06f);
            ResultText(ResultRow(frame, top, 84f), title, ModalArt.HeadingSize, ModalArt.Ink, fade);
            ResultRule(frame, top + 95f, 144f, fade);
        }

        void ResultRule(Rect frame, float top, float preferredWidth, float opacity)
        {
            if (Event.current.type != EventType.Repaint) return;
            float width = Mathf.Min(preferredWidth, frame.width);
            Fill(new Rect(frame.center.x - width * .5f, top, width, 1f),
                ModalArt.Fade(ModalArt.Rule, opacity * (1f - ResultExit)));
        }

        static Rect ResultRow(Rect frame, float y, float height) => new Rect(frame.x, y, frame.width, height);

        bool ResultAction(Rect rect, string title, float opacity)
        {
            bool available = _resultLeavingAt < 0f;
            bool hover = available && rect.Contains(Event.current.mousePosition);
            bool pressed = hover && Input.GetMouseButton(0);
            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            rect.x += hover ? 3f : 0f;
            int size = ModalArt.ActionSize + (pressed ? -2 : hover ? 1 : 0);
            ResultText(rect, title, size, hover ? ModalArt.Accent : ModalArt.Ink, opacity);
            return available && clicked;
        }

        void DrawFailed(GameManager gm, float vw)
        {
            if (ResultAge < DeathPanelDelay) return;

            string reason = !string.IsNullOrEmpty(gm.FailReason)
                ? gm.FailReason
                : (health != null && health.CurrentHealth <= 0) ? "生命归零" : "掉落屋顶";
            DrawResultBackdrop(vw);
            Rect frame = ResultFrame(vw, 580f);
            ResultHeading(frame, "失败", 215f);
            ResultText(ResultRow(frame, 335f, 53f), reason, ModalArt.BodySize, ModalArt.Ink, Reveal(.19f));

            if (levelManager == null) return;
            float actions = Reveal(.36f);
            float actionWidth = Mathf.Min(frame.width, 252f);
            if (ResultAction(new Rect(frame.center.x - actionWidth * .5f, 426f, actionWidth, 48f), "重新开始", actions))
            {
                levelManager.RestartLevel();
                return;
            }
            if (ResultAction(new Rect(frame.center.x - actionWidth * .5f, 486f, actionWidth, 44f), "返回主菜单", actions))
                ReturnToMenuFromResult();
        }

        void DrawPauseFallback(float vw)
        {
            DrawResultBackdrop(vw);
            Rect frame = ResultFrame(vw, 580f);
            ResultHeading(frame, "暂停", 263f);
        }

        void DrawCompleted(GameManager gm, float vw)
        {
            DrawResultBackdrop(vw);
            Rect frame = ResultFrame(vw, 960f);
            bool compact = frame.width < 680f;
            ResultHeading(frame, "通关", 48f);

            float col = frame.width * (compact ? .5f : .22f);
            float right = frame.xMax - col;
            float statTop = compact ? 373f : 272f;
            float statBottom = compact ? 458f : 369f;
            Rect scoreFrame = compact ? frame : new Rect(frame.x + col, 0f, frame.width - 2f * col, VirtualHeight);
            DrawFinalScore(scoreFrame, compact);

            DrawResultStat(frame.x, statTop, col, "最高连击", FormatResultNumber(score != null ? score.BestChain : 0), 0);
            DrawResultStat(right, statTop, col, "击杀数量",
                FormatResultNumber(killReward != null ? killReward.KillCount : 0), 1);
            DrawResultStat(frame.x, statBottom, col, "受伤次数",
                FormatResultNumber(health != null ? health.DamageTakenCount : 0), 2);
            DrawResultStat(right, statBottom, col,
                "完成用时", gm.RunTime.ToString("0.0", CultureInfo.InvariantCulture) + " s", 3);

            float footerFade = Reveal(.88f, .17f);
            ResultRule(frame, compact ? 553f : 562f, 620f, footerFade);
            DrawResultActions(frame, compact, footerFade);
        }

        void DrawFinalScore(Rect frame, bool compact)
        {
            int target = score != null ? score.Score : 0;
            float roll = Reveal(.19f, .48f);
            int display = (int)System.Math.Round(target * (double)roll);
            float bounce = Mathf.Sin(Mathf.Clamp01((ResultAge - .67f) / .19f) * Mathf.PI);
            string title = score != null && score.NewRecord ? "最终得分 · 新纪录" : "最终得分";
            ResultText(ResultRow(frame, compact ? 158f : 221f, 33f),
                title, ModalArt.HintSize + 4, ModalArt.Muted, Reveal(.17f));
            Rect hero = ResultRow(frame, compact ? 188f : 253f, compact ? 130f : 161f);
            int size = (compact ? 102 : 123) + Mathf.RoundToInt(bounce * 6f);
            ResultText(hero, FormatResultNumber(display), size,
                ModalArt.Accent, Reveal(.19f), FormatResultNumber(target));

            ScoreRank rank = score != null ? score.Rank : ScoreRank.C;
            string rankWord = rank == ScoreRank.S ? "完美" : rank == ScoreRank.A ? "优秀"
                : rank == ScoreRank.B ? "良好" : "合格";
            string record = score != null ? "     最高分 " + FormatResultNumber(score.HighScore) : "";
            ResultText(ResultRow(frame, compact ? 319f : 416f, 31f),
                "评级 " + rank + " · " + rankWord + record, ModalArt.HintSize, ModalArt.Muted, Reveal(.52f));
            int coins = wallet != null ? wallet.TotalCollected : PlayerWallet.Coins;
            ResultText(ResultRow(frame, compact ? 347f : 446f, 24f),
                "金币 " + FormatResultNumber(coins), ModalArt.HintSize, ModalArt.Muted, Reveal(.57f));
        }

        void DrawResultStat(float x, float y, float width, string label, string value, int index)
        {
            float fade = Reveal(.65f + index * .055f, .18f);
            ResultText(new Rect(x + 5f, y, width - 10f, 28f), label, ModalArt.HintSize, ModalArt.Muted, fade);
            ResultText(new Rect(x + 5f, y + 29f, width - 10f, 44f), value, ModalArt.BodySize, ModalArt.Ink, fade);
        }

        void DrawResultActions(Rect frame, bool compact, float opacity)
        {
            float width = Mathf.Min(frame.width, compact ? 440f : 720f);
            float left = frame.center.x - width * .5f;
            float col = width / (compact ? 2f : 3f);
            float actionsTop = compact ? 619f : 581f;
            Rect forward = new Rect(compact ? left + (width - col) * .5f : left + col * 2f,
                compact ? 574f : actionsTop, col, compact ? 42f : 48f);
            Rect restart = new Rect(left, actionsTop, col, compact ? 42f : 48f);
            Rect menu = new Rect(left + col, actionsTop, col, compact ? 42f : 48f);

            if (levelManager != null && ResultAction(forward, "继续", opacity)) levelManager.LoadNextLevel();
            else if (levelManager != null && ResultAction(restart, "重新开始", opacity)) levelManager.RestartLevel();
            else if (ResultAction(menu, "返回主菜单", opacity))
                ReturnToMenuFromResult();
        }

        void ReturnToMenuFromResult()
        {
            if (pauseMenu != null)
            {
                pauseMenu.ReturnToMenu();
                if (pauseMenu.IsReturning) _resultLeavingAt = Time.unscaledTime;
            }
            else if (Application.CanStreamedLevelBeLoaded("MainMenu"))
            {
                Time.timeScale = 1f;
                MenuArrival.MarkReturnToMenu();
                SceneManager.LoadScene("MainMenu");
            }
        }

        static string FormatResultNumber(int number) => number.ToString("N0", CultureInfo.InvariantCulture);
    }
}
