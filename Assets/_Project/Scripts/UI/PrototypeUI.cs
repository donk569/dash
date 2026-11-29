using UnityEngine;

namespace TiantaiDash
{
    /// <summary>
    /// 关卡的 IMGUI 状态分发和交互。HUD 与结算绘制位于各自的 partial 文件。
    /// </summary>
    public partial class PrototypeUI : MonoBehaviour
    {
        public PlayerHealth health;
        public DistanceTracker tracker;
        public KillReward killReward;
        public DashController dash;
        public PlayerCombat combat;
        public InputHandler input;
        public LevelManager levelManager;
        public PlayerWallet wallet;
        public IaiCharge iai;
        public ScoreKeeper score;
        [Tooltip("游戏内新的 Canvas 暂停菜单；存在时不再绘制旧 IMGUI 暂停面板")]
        public PauseMenuController pauseMenu;

        const float VirtualHeight = 720f;

        [Header("像素 UI 贴图（留空用素材总表）")]
        public Sprite heart;
        public Sprite coinSprite;
        public Sprite digitSheet;
        public Sprite scanline;
        [Tooltip("UI 中文字体（Zpix 12px 像素字体）。字号必须是 12 的倍数")]
        public Font uiFont;
        [Tooltip("蓄力条凹槽 / 发光填充（留空用素材总表）")]
        public Sprite uiChargeFrame;
        public Sprite uiChargeFill;

        Texture2D _white;
        Font _font;

        void EnsureInit()
        {
            if (_white == null)
            {
                _white = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                _white.SetPixel(0, 0, Color.white);
                _white.Apply();
                _white.filterMode = FilterMode.Point;
            }

            if (wallet == null) wallet = FindObjectOfType<PlayerWallet>();
            if (pauseMenu == null) pauseMenu = FindObjectOfType<PauseMenuController>();

            if (_font == null)
            {
                // 优先用场景/素材总表里的 Zpix 像素字体（12px 点阵，中文也是像素的）
                _font = uiFont;
                if (_font == null && ArtLibrary.Instance != null) _font = ArtLibrary.Instance.pixelFont;
                // 兜底：系统字体（点采样后边缘偏硬，但字形不是像素的）
                if (_font == null)
                    _font = Font.CreateDynamicFontFromOSFont(
                        new[] { "Microsoft YaHei UI", "Microsoft YaHei", "SimHei", "Arial" }, 24);
            }
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            SampleHudArt(gm.CurrentState);
            UpdateGrowthArt(gm.CurrentState);
            if (input == null) return;

            if (pauseMenu != null && pauseMenu.IsReturning) return;

            if (gm.CurrentState == GameState.Paused ||
                gm.CurrentState == GameState.Failed ||
                gm.CurrentState == GameState.Completed)
            {
                if (input.RestartPressed && levelManager != null) levelManager.RestartLevel();
            }

            if (gm.CurrentState == GameState.Completed && input.ConfirmPressed && levelManager != null)
                levelManager.LoadNextLevel();
        }

        void OnGUI()
        {
            EnsureInit();

            var gm = GameManager.Instance;
            if (gm == null) return;

            TrackResultPresentation(gm.CurrentState);
            float scale = Screen.height / VirtualHeight;
            Matrix4x4 originalMatrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float vw = Screen.width / scale;

            // 暂停和结算期间隐藏游戏 HUD。
            bool panelOpen = gm.CurrentState == GameState.Paused
                          || gm.CurrentState == GameState.Failed
                          || gm.CurrentState == GameState.Completed;
            if (!panelOpen && Event.current.type == EventType.Repaint)
            {
                DrawHudArt(gm, vw);
                DrawBossBar(vw);
                DrawChaseAlert(vw);
            }

            switch (gm.CurrentState)
            {
                case GameState.Paused:
                    if (pauseMenu == null)
                        DrawPauseFallback(vw);
                    break;
                case GameState.Failed: DrawFailed(gm, vw); break;
                case GameState.Completed: DrawCompleted(gm, vw); break;
            }

            GUI.matrix = originalMatrix;
        }

        // ============================================================ 绘制原语

        void Fill(Rect r, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, _white);
            GUI.color = old;
        }

        void DrawChaseAlert(float vw)
        {
            ChaseZone zone = ChaseZone.Current;
            if (zone == null || !zone.IsHot) return;

            Color edge = UiTheme.Edge;
            Fill(new Rect(0f, 0f, 3f, VirtualHeight), edge);
            if (!zone.IsWarning && !zone.IsChasing) return;

            string label = zone.IsWarning
                ? "紧急情况 · " + Mathf.Max(1, Mathf.CeilToInt(zone.WarnLeft))
                : "Rush!";
            float width = vw / HudMagnification;
            float y = width < 520f ? (HudDashY(3, width < 350f) + 130f) * HudMagnification : 136f;
            ArtStar(new Vector2(vw * 0.5f - 110f, y + 25f), 9f, ArtGold);
            HudLabel(new Rect(0f, y, vw, 50f), label, 36, ArtInk, TextAnchor.MiddleCenter);
        }

    }
}
