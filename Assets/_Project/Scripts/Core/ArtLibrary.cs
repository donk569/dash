using UnityEngine;

namespace TiantaiDash
{
    /// <summary>
    /// 素材总表（ScriptableObject）。所有贴图都是**直接引用**，不走 Resources.Load，
    /// 打包时只会带上这里被引用到的图；换素材直接在 Inspector 里拖，不用改代码。
    /// 资产位置：Assets/_Project/Art/ArtLibrary.asset
    /// </summary>
    [CreateAssetMenu(fileName = "ArtLibrary", menuName = "天台疾行/素材总表")]
    public class ArtLibrary : ScriptableObject
    {
        [Header("主角（顺序即播放顺序）")]
        public Sprite[] playerIdle;
        public Sprite[] playerRun;
        public Sprite[] playerRise;
        public Sprite[] playerFall;
        [Tooltip("落地缓冲（蹲姿）")]
        public Sprite[] playerLand;
        public Sprite[] playerShoot;
        public Sprite[] playerHurt;
        [Tooltip("死亡倒地动画帧（留空回退受伤帧）")]
        public Sprite[] playerDeath;
        [Tooltip("居合拔刀蓄力的姿势帧（留空回退 idle）")]
        public Sprite[] playerCharge;

        [Header("敌人")]
        public Sprite[] droneFrames;
        public Sprite[] turretFrames;

        [Header("地形瓦片")]
        public Sprite tileRoof;
        public Sprite tileWall;
        public Sprite tileFloat;
        public Sprite tileNeon;
        public Sprite tilePipe;

        [Header("道具")]
        public Sprite dashArrow;
        public Sprite antenna;
        [Tooltip("楼体侧面的大招牌，会随机挑一张")]
        public Sprite[] banners;
        public Sprite[] torchFrames;

        [Header("终点")]
        public Sprite[] flagFrames;
        public Sprite openSign;
        public Sprite controlBox;
        public Sprite[] bigBanners;

        [Header("特效 / UI")]
        public Sprite[] hitFrames;
        public Sprite[] explosionFrames;
        public Sprite heart;
        [Tooltip("纯白块，昼夜遮罩 / 速度线用")]
        public Sprite white;
        public Sprite[] dustFrames;
        [Tooltip("像素位图数字（0-9 /.smx 一张图）")]
        public Sprite uiDigits;
        [Tooltip("UI 中文字体（Zpix 12px 像素字体）。字号必须是 12 的倍数才是像素完美")]
        public Font pixelFont;
        [Tooltip("2x2 扫描线，用于全屏遮罩")]
        public Sprite uiScanline;
        [Tooltip("蓄力条凹槽（96x10）")]
        public Sprite uiChargeFrame;
        [Tooltip("蓄力条发光填充（96x6）")]
        public Sprite uiChargeFill;

        [Header("战斗 / 拾取")]
        public Sprite sword;
        [Tooltip("刀鞘（与 prop_sword 同尺寸同 pivot，直接套在收刀姿态上）")]
        public Sprite sheath;
        public Sprite coin;

        [Header("居合表现")]
        [Tooltip("刀光条：拉长的渐变刃形，用作残影贴图")]
        public Sprite slashArc;
        [Tooltip("新月弧光：奥义时额外叠的弧光")]
        public Sprite slashCrescent;
        [Tooltip("横向居合刃光：横斩的视觉主体，横贯整个攻击范围")]
        public Sprite iaiHorizontal;
        [Tooltip("蓄力能量环（3 帧循环）")]
        public Sprite[] chargeRing;
        [Tooltip("奥义释放的十字闪光")]
        public Sprite iaiFlash;

        [Header("血")]
        [Tooltip("血滴（多种大小）")]
        public Sprite[] bloodFrames;
        [Tooltip("血雾（击杀时散开）")]
        public Sprite bloodMist;

        [Header("背景动画")]
        public Sprite moonGlow;
        public Sprite meteorHead;
        public Sprite lightCone;
        [Tooltip("漂浮广告牌用的素材")]
        public Sprite billboard;

        [Header("屋顶生活（装饰 / NPC / 招牌）")]
        [Tooltip("屋顶小物件：晾衣绳、空调、水桶、盆栽、桌子、猫")]
        public Sprite[] roofProps;
        [Tooltip("带文字的霓虹招牌")]
        public Sprite[] roofSigns;
        [Tooltip("NPC idle 帧（Biker）")]
        public Sprite[] npcBiker;
        [Tooltip("NPC idle 帧（Cyborg）")]
        public Sprite[] npcCyborg;
        [Tooltip("外墙窗户（玻璃半透明，透出窗里的人）")]
        public Sprite windowProp;
        [Tooltip("窗里的人物（头肩，Biker + Cyborg）")]
        public Sprite[] windowNpc;
        [Tooltip("HUD 冲刺图标")]
        public Sprite dashIcon;

        [Header("楼体立面变体")]
        [Tooltip("多种外墙贴图（16x16 可平铺），运行时分给不同楼")]
        public Sprite[] wallVariants;
        public Sprite fireEscape;
        public Sprite pipes;
        public Sprite neonStrip;
        [Tooltip("悬浮平台用的警示条纹金属台面")]
        public Sprite slabHazard;
        [Tooltip("背景星星")]
        public Sprite starSprite;
        [Tooltip("烟花粒子")]
        public Sprite sparkSprite;

        [Header("背景")]
        public Sprite sky;
        public Sprite bgFar;
        public Sprite bgMid;
        public Sprite bgNear;

        [Header("第二关 · 霓虹雨街")]
        [Tooltip("完美弹反姿势：0 = 横持，1 = 回弹")]
        public Sprite[] playerParry;
        [Tooltip("完美弹反特效 4 帧")]
        public Sprite[] parryFxFrames;
        [Tooltip("射手无人机悬停 4 帧")]
        public Sprite[] shooterDroneFrames;
        [Tooltip("敌方子弹核心")]
        public Sprite projectileCore;
        [Tooltip("敌方子弹尾迹")]
        public Sprite projectileTrail;
        [Tooltip("反射后的青色子弹核心")]
        public Sprite projectileReflectCore;
        [Tooltip("子弹专用无光照材质：避免 2D 灯光把贴图洗成一坨纯色")]
        public Material projectileUnlit;
        [Tooltip("广告牌 Boss 待机 2 帧")]
        public Sprite[] bossBillboardIdle;
        [Tooltip("广告牌 Boss 蓄力 2 帧")]
        public Sprite[] bossBillboardCharge;
        [Tooltip("广告牌 Boss 破碎 2 帧")]
        public Sprite[] bossBillboardBroken;

        static ArtLibrary _cached;

        /// <summary>
        /// 构建版里没有 AssetDatabase 兜底，必须由场景里的 GameBootstrap 在 Awake 里显式绑定。
        /// 编辑器下不调也能用（走下面的 AssetDatabase 查找）。
        /// </summary>
        public static void Bind(ArtLibrary lib)
        {
            if (lib != null) _cached = lib;
        }

        /// <summary>素材总表是否可用。构建版排错时先看这个。</summary>
        public static bool Ready => _cached != null;

        /// <summary>
        /// 编辑器便利入口：预制体 / 场景里的显式引用才是**唯一正式路径**，
        /// 这里只是给"新建对象还没拖引用"时兜底（仅编辑器有效，打包后返回 null）。
        /// </summary>
        public static ArtLibrary Instance
        {
            get
            {
                if (_cached != null) return _cached;
#if UNITY_EDITOR
                string[] guids = UnityEditor.AssetDatabase.FindAssets("t:ArtLibrary");
                if (guids.Length > 0)
                {
                    _cached = UnityEditor.AssetDatabase.LoadAssetAtPath<ArtLibrary>(
                        UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]));
                }
#endif
                return _cached;
            }
        }

        public Sprite FirstFrame(Sprite[] frames, Sprite fallback = null)
        {
            if (frames != null && frames.Length > 0) return frames[0];
            return fallback;
        }

        public static Sprite Pick(Sprite[] frames, float t, float fps)
        {
            if (frames == null || frames.Length == 0) return null;
            if (frames.Length == 1) return frames[0];
            int index = Mathf.Abs(Mathf.FloorToInt(t * fps)) % frames.Length;
            return frames[index];
        }
    }
}
