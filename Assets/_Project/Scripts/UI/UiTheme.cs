using UnityEngine;
using UnityEngine.SceneManagement;

namespace TiantaiDash
{
    /// <summary>
    /// UI 配色主题：第一关 / 主菜单沿用原来的粉色，第二关切霓虹紫。
    /// 只提供颜色，不改布局、字号、动画或任何交互逻辑。
    /// </summary>
    internal static class UiTheme
    {
        static string _sceneName;
        static bool _purple;

        static bool Purple
        {
            get
            {
                string scene = SceneManager.GetActiveScene().name;
                if (scene != _sceneName)
                {
                    _sceneName = scene;
                    _purple = scene == "Level_02";
                }
                return _purple;
            }
        }

        public static Color Ink => Purple ? new Color32(42, 18, 64, 255) : new Color32(65, 36, 65, 255);
        public static Color Paper => Purple ? new Color32(244, 230, 255, 255) : new Color32(255, 245, 232, 255);
        public static Color Rose => Purple ? new Color32(181, 123, 255, 255) : new Color32(219, 100, 138, 255);
        public static Color Gold => Purple ? new Color32(224, 179, 255, 255) : new Color32(255, 204, 112, 255);
        public static Color Mint => Purple ? new Color32(200, 180, 255, 255) : new Color32(183, 227, 212, 255);
        public static Color Lavender => Purple ? new Color32(196, 148, 255, 255) : new Color32(196, 148, 200, 255);
        public static Color Muted => Purple ? new Color32(90, 60, 120, 255) : new Color32(105, 70, 99, 255);
        public static Color Rule => Purple ? new Color32(205, 175, 235, 255) : new Color32(226, 193, 205, 255);
        public static Color ShadowInk => Purple ? new Color32(30, 12, 48, 116) : new Color32(58, 29, 54, 116);
        public static Color Dim => Purple ? new Color32(14, 8, 24, 174) : new Color32(11, 8, 15, 174);
        public static Color Edge => Purple ? new Color32(140, 80, 210, 184) : new Color32(155, 47, 88, 184);

        static readonly Color[] PinkGrowth =
        {
            new Color32(106, 221, 255, 255), new Color32(219, 100, 138, 255),
            new Color32(183, 227, 212, 255), new Color32(255, 204, 112, 255),
        };
        static readonly Color[] PurpleGrowth =
        {
            new Color32(181, 123, 255, 255), new Color32(224, 179, 255, 255),
            new Color32(150, 110, 235, 255), new Color32(200, 150, 255, 255),
        };
        public static Color[] GrowthColors => Purple ? PurpleGrowth : PinkGrowth;

        static readonly Color[] PinkPickup =
        {
            new Color32(118, 229, 255, 255), new Color32(255, 204, 112, 255),
            new Color32(196, 148, 200, 255), new Color32(255, 155, 135, 255),
        };
        static readonly Color[] PurplePickup =
        {
            new Color32(181, 123, 255, 255), new Color32(224, 179, 255, 255),
            new Color32(196, 148, 255, 255), new Color32(230, 150, 255, 255),
        };
        public static Color[] PickupColors => Purple ? PurplePickup : PinkPickup;

        public static Color RewardGold => Purple ? new Color32(224, 179, 255, 255) : new Color32(255, 220, 104, 255);
        public static Color RewardOrange => Purple ? new Color32(196, 130, 255, 255) : new Color32(255, 175, 84, 255);
        public static Color RewardBlue => Purple ? new Color32(210, 200, 255, 255) : new Color32(193, 238, 255, 255);
        public static Color RewardBlueStrong => Purple ? new Color32(181, 123, 255, 255) : new Color32(155, 222, 255, 255);
        public static Color RewardOutline => Purple ? Ink : new Color32(41, 53, 90, 255);

        // 菜单/弹窗的精确值：第一关与主菜单必须和改版前完全一致，第二关才走紫色
        public static Color MenuPrimaryFill => Purple ? new Color32(222, 192, 255, 255) : new Color32(244, 183, 203, 255);
        public static Color MenuCautionFill => Purple ? new Color32(235, 207, 255, 255) : new Color32(245, 220, 231, 255);
        public static Color MenuFocusFill => Purple ? new Color32(229, 214, 255, 255) : new Color32(255, 231, 228, 255);
        public static Color MenuDisabledFill => Purple ? new Color32(180, 160, 200, 255) : new Color32(223, 208, 215, 255);
        public static Color MenuPressFill => Purple ? new Color32(205, 160, 255, 255) : new Color32(239, 167, 194, 255);
        public static Color MenuHomePrimaryInk => Purple ? new Color32(110, 35, 150, 255) : new Color32(120, 35, 70, 255);
        public static Color MenuHomeFocusInk => Purple ? new Color32(150, 38, 160, 255) : new Color32(152, 38, 87, 255);
        public static Color ModalAccent => Purple ? new Color32(224, 179, 255, 255) : new Color32(255, 173, 203, 255);
        public static Color ModalMuted => Purple ? new Color32(210, 190, 235, 255) : new Color32(222, 195, 212, 255);
        public static Color ModalRule => Purple ? new Color32(205, 175, 235, 116) : new Color32(255, 214, 234, 116);
    }
}
