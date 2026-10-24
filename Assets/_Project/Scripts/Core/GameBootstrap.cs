using UnityEngine;

namespace TiantaiDash
{
    /// <summary>
    /// 场景装配入口。**运行时不再生成任何东西**——关卡、玩家、敌人、背景全是场景里的真实对象。
    /// 这里只做三件事：把引用串起来、绑事件、开声音。
    /// 所有字段都摆在 Inspector 里，留空会自动在场景里找，也可以手动拖。
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameBootstrap : MonoBehaviour
    {
        [Header("核心模块（留空自动在场景里找）")]
        public GameManager gameManager;
        public InputHandler input;
        public LevelManager levelManager;
        public DistanceTracker tracker;
        public UpgradeManager upgrades;
        public ScoreKeeper score;
        public FallDetector fallDetector;
        public AudioManager audioManager;

        [Header("玩家")]
        public PlayerHealth playerHealth;
        public PlayerRunner playerRunner;
        public PlayerJump playerJump;
        public PlayerCombat playerCombat;
        public DashController dashController;
        public IaiCharge iaiCharge;
        public KillReward killReward;

        [Header("镜头 / 表现")]
        public CameraFollow cameraFollow;
        public ParallaxBackdrop backdrop;
        public PrototypeUI ui;

        [Header("素材")]
        [Tooltip("素材总表。构建版没有编辑器兜底，这里不拖上，打包后角色/刀光/特效会静默退回预制体里的旧素材")]
        public ArtLibrary artLibrary;

        [Header("启动设置")]
        public bool playBgmOnStart = true;
        [Tooltip("关卡结束后自动重开的时间（0 = 不自动）")]
        public float autoRestartDelay;

        void Awake()
        {
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
            Application.runInBackground = true;   // 编辑器失焦时也继续跑（也方便自测读数）

            // 素材总表必须抢在其它组件 Awake 之前绑好：构建版里没有 AssetDatabase 兜底，
            // 晚一步就会有一批组件拿不到素材，静默退回预制体里烘焙时的旧数据
            // （最典型的症状：编辑器里换了角色，打出来的包还是旧角色）。
            if (artLibrary == null) artLibrary = Resources.Load<ArtLibrary>("ArtLibrary");
            ArtLibrary.Bind(artLibrary);
            if (artLibrary != null)
            {
                Sprite firstIdle = artLibrary.FirstFrame(artLibrary.playerIdle);
                Debug.Log("[Art] ArtLibrary bound, playerIdle[0]=" +
                          (firstIdle == null ? "null" : firstIdle.name));
            }
            else
            {
                Debug.LogError("[Art] ArtLibrary is NOT bound. Assign ArtLibrary.asset on " +
                               "GameBootstrap (Game object), otherwise builds fall back to the " +
                               "stale art baked into prefabs.");
            }

            ResolveRefs();
            Wire();
        }

        void Start()
        {
            if (playBgmOnStart) AudioManager.PlayBgm();
        }

        static T Pick<T>(T a, T b) where T : Object
        {
            return a != null ? a : b;
        }

        /// <summary>把没拖的引用按类型补上，方便临时搭场景。</summary>
        void ResolveRefs()
        {
            if (gameManager == null) gameManager = Pick(GetComponent<GameManager>(), FindObjectOfType<GameManager>());
            if (input == null) input = Pick(GetComponent<InputHandler>(), FindObjectOfType<InputHandler>());
            if (levelManager == null) levelManager = Pick(GetComponent<LevelManager>(), FindObjectOfType<LevelManager>());
            if (tracker == null) tracker = Pick(GetComponent<DistanceTracker>(), FindObjectOfType<DistanceTracker>());
            if (upgrades == null) upgrades = Pick(GetComponent<UpgradeManager>(), FindObjectOfType<UpgradeManager>());
            if (score == null) score = Pick(GetComponent<ScoreKeeper>(), FindObjectOfType<ScoreKeeper>());
            if (fallDetector == null) fallDetector = Pick(GetComponent<FallDetector>(), FindObjectOfType<FallDetector>());
            if (audioManager == null) audioManager = Pick(GetComponent<AudioManager>(), FindObjectOfType<AudioManager>());

            if (playerHealth == null) playerHealth = FindObjectOfType<PlayerHealth>();
            if (playerHealth != null)
            {
                Transform p = playerHealth.transform;
                if (playerRunner == null) playerRunner = p.GetComponent<PlayerRunner>();
                if (playerJump == null) playerJump = p.GetComponent<PlayerJump>();
                if (playerCombat == null) playerCombat = p.GetComponent<PlayerCombat>();
                if (dashController == null) dashController = p.GetComponent<DashController>();
                if (iaiCharge == null) iaiCharge = p.GetComponent<IaiCharge>();
            }

            if (iaiCharge == null) iaiCharge = FindObjectOfType<IaiCharge>();
            if (killReward == null) killReward = Pick(GetComponent<KillReward>(), FindObjectOfType<KillReward>());

            if (cameraFollow == null) cameraFollow = FindObjectOfType<CameraFollow>();
            if (backdrop == null) backdrop = FindObjectOfType<ParallaxBackdrop>();
            if (ui == null) ui = Pick(GetComponent<PrototypeUI>(), FindObjectOfType<PrototypeUI>());
        }

        void Wire()
        {
            if (gameManager == null) gameManager = gameObject.AddComponent<GameManager>();
            gameManager.Input = input;

            if (playerHealth != null && playerRunner != null && playerJump != null &&
                playerCombat != null && dashController != null)
            {
                playerJump.SetInput(input);
                playerCombat.SetInput(input);
                playerCombat.SetDash(dashController);
                dashController.SetRunner(playerRunner);
                dashController.SetInput(input);
            }

            // InputHandler 挂在 Game 上，不是 Player 的父级 —— 必须显式注入，
            // 否则 IaiCharge 的 GetComponentInParent 会拿到 null，左键蓄力整个不响应。
            if (iaiCharge != null && input != null) iaiCharge.SetInput(input);

            if (tracker != null && playerHealth != null)
            {
                tracker.player = playerHealth.transform;
                tracker.CollectFromScene();
            }

            if (fallDetector != null && playerHealth != null) fallDetector.player = playerHealth.transform;

            if (upgrades != null && playerJump != null && dashController != null &&
                playerCombat != null && playerHealth != null)
            {
                upgrades.Configure(playerJump, dashController, playerCombat, playerHealth);
            }

            if (ui != null)
            {
                ui.health = playerHealth;
                ui.tracker = tracker;
                ui.upgrades = upgrades;
                ui.dash = dashController;
                ui.combat = playerCombat;
                ui.input = input;
                ui.levelManager = levelManager;
                ui.iai = iaiCharge;
                ui.killReward = killReward;
            }

            // 计分器：场景里没挂就补一个（纯叠加，不依赖场景布置）
            if (score == null) score = gameObject.AddComponent<ScoreKeeper>();
            if (ui != null) ui.score = score;

            // 离店后的 3-2-1-GO 流程（组件挂在 Game 上，不需要额外往场景里拖东西）
            RunFlow flow = GetComponent<RunFlow>();
            if (flow == null) flow = gameObject.AddComponent<RunFlow>();
            if (playerHealth != null) flow.player = playerHealth.transform;

            // 屋顶生活 / 楼体立面：已经烘焙进场景（Tools/Bake Decor），运行时不再生成

            // 星星 + 烟花
            if (GetComponent<SkyLife>() == null) gameObject.AddComponent<SkyLife>();

            if (killReward != null)
            {
                killReward.dash = dashController;
                killReward.iai = iaiCharge;
            }

            // 增益节点已移除：升级只能通过商店买（ShopIcon → UpgradeManager.RollUpgrades）

            if (playerHealth != null)
            {
                playerHealth.OnDeath += () =>
                {
                    if (gameManager != null) gameManager.SetState(GameState.Failed);
                };
            }

            if (cameraFollow != null && playerHealth != null)
            {
                cameraFollow.target = playerHealth.transform;
            }

            AttachGroundShadows();
            AttachPointLights();
        }

        /// <summary>
        /// 交互物点光（M1 §3.2）：印记脉冲青、商店金色、终点青色。
        /// 霓虹招牌没在这里挂 —— 数量太大，先看这层效果够不够。
        /// </summary>
        void AttachPointLights()
        {
            Color cyan = new Color(0.44f, 0.90f, 1f, 1f);
            Color gold = new Color(1f, 0.84f, 0.45f, 1f);

            DashMarker[] markers = FindObjectsOfType<DashMarker>(true);
            for (int i = 0; i < markers.Length; i++)
                if (markers[i] != null)
                    AddGlow(markers[i].gameObject, cyan, 5f, 0.8f, 1.1f, 0.83f, 0.8f, 1.4f);

            ShopIcon[] shops = FindObjectsOfType<ShopIcon>(true);
            for (int i = 0; i < shops.Length; i++)
                if (shops[i] != null)
                    AddGlow(shops[i].gameObject, gold, 7f, 1.5f, 1.1f, 0f, 1.1f, 1.1f);

            PortalExit[] portals = FindObjectsOfType<PortalExit>(true);
            for (int i = 0; i < portals.Length; i++)
                if (portals[i] != null)
                    AddGlow(portals[i].gameObject, cyan, 10f, 1.5f, 1.3f, 0f, 1.3f, 1.3f);
        }

        static void AddGlow(GameObject go, Color color, float outer, float inner,
                            float intensity, float pulseHz, float pulseMin, float pulseMax)
        {
            if (go == null || go.GetComponent<PointGlow>() != null) return;

            PointGlow glow = go.AddComponent<PointGlow>();
            glow.color = color;
            glow.outerRadius = outer;
            glow.innerRadius = inner;
            glow.intensity = intensity;
            glow.pulseSpeed = pulseHz;
            glow.pulseMin = pulseMin;
            glow.pulseMax = pulseMax;
        }

        /// <summary>
        /// 接地阴影：玩家 / 敌人 / 金币统一挂上（M1 §3.3）。
        /// 宽度按各自 collider 的横向尺寸推，金币不至于拖一块大黑影。
        /// </summary>
        void AttachGroundShadows()
        {
            if (playerHealth != null) AddShadow(playerHealth.gameObject);

            EnemyHealth[] enemies = FindObjectsOfType<EnemyHealth>(true);
            for (int i = 0; i < enemies.Length; i++)
                if (enemies[i] != null) AddShadow(enemies[i].gameObject);

            Coin[] coins = FindObjectsOfType<Coin>(true);
            for (int i = 0; i < coins.Length; i++)
                if (coins[i] != null) AddShadow(coins[i].gameObject);
        }

        static void AddShadow(GameObject go)
        {
            if (go == null || go.GetComponent<GroundShadow>() != null) return;

            GroundShadow shadow = go.AddComponent<GroundShadow>();

            var col = go.GetComponent<Collider2D>();
            if (col != null)
            {
                float w = col.bounds.size.x;
                shadow.baseWidth = Mathf.Clamp(w * 1.35f, 0.55f, 2.8f);
                shadow.baseAlpha = Mathf.Clamp(0.30f + w * 0.08f, 0.25f, 0.50f);
            }
        }
    }
}
