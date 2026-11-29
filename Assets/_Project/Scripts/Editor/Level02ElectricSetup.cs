using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TiantaiDash.EditorTools
{
    /// <summary>
    /// 第二关陷阱与氛围接入：
    /// 1) 移除原 Boss 门/血量/弹幕组件，6 块广告牌屏改成向下放电的 ElectricBillboard；
    /// 2) 射手无人机补上上下走位参数；
    /// 3) 相机下的两层雨挂上随进度增强的 RainIntensity。
    /// </summary>
    public static class Level02ElectricSetup
    {
        [MenuItem("Tools/天台疾行/第二关陷阱与雨势接入", false, 33)]
        public static void Apply()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/_Project/Scenes/Level_02.unity")
            {
                EditorUtility.DisplayDialog("第二关陷阱接入", "请先打开 Level_02 场景。", "好");
                return;
            }
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("第二关陷阱接入", "请先退出 Play 模式。", "好");
                return;
            }
            Debug.Log(ApplyInternal(scene));
        }

        public static string ApplyInternal(Scene scene)
        {
            PlayerJump player = UnityEngine.Object.FindObjectOfType<PlayerJump>();
            Camera cam = Camera.main;

            GameObject gate = GameObject.Find("Boss Arena Gate");
            if (gate != null) UnityEngine.Object.DestroyImmediate(gate);

            int screens = ConvertBillboards(player != null ? player.transform : null, cam);
            int shooters = ConfigureShooters();
            int rain = ConfigureRain();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return string.Format("[Level02 陷阱接入] 广告牌 {0}/6 改为放电，射手 {1} 只可上下走位，雨层 {2}",
                screens, shooters, rain);
        }

        static int ConvertBillboards(Transform player, Camera cam)
        {
            int count = 0;
            Transform[] all = UnityEngine.Object.FindObjectsOfType<Transform>(true);
            foreach (Transform t in all)
            {
                if (t == null || !t.name.StartsWith("Boss Billboard Screen", StringComparison.Ordinal)) continue;

                // 清掉删除 Boss 脚本后留下的 Missing Script
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);

                NeonRainThreatPreview preview = t.GetComponent<NeonRainThreatPreview>();
                if (preview != null) UnityEngine.Object.DestroyImmediate(preview);
                EnemyHealth health = t.GetComponent<EnemyHealth>();
                if (health != null) UnityEngine.Object.DestroyImmediate(health);
                BoxCollider2D col = t.GetComponent<BoxCollider2D>();
                if (col != null) UnityEngine.Object.DestroyImmediate(col);
                t.gameObject.layer = 0;

                ElectricBillboard electric = t.GetComponent<ElectricBillboard>();
                if (electric == null) electric = t.gameObject.AddComponent<ElectricBillboard>();
                electric.player = player;
                electric.gameplayCamera = cam;
                electric.screen = FindChildComponent<SpriteRenderer>(t, "Screen");
                electric.warning = FindChildContains<SpriteRenderer>(t, "Magenta charge");
                electric.triggerDistance = 28f;
                electric.warningSeconds = 0.7f;
                electric.fireInterval = 1.9f;
                electric.beamWidth = 1.4f;
                electric.beamLength = 26f;
                electric.damage = 1;
                EditorUtility.SetDirty(electric);
                count++;
            }
            return count;
        }

        static int ConfigureShooters()
        {
            int count = 0;
            foreach (ShooterDrone shooter in UnityEngine.Object.FindObjectsOfType<ShooterDrone>(true))
            {
                shooter.verticalRange = 2.5f;
                shooter.verticalSpeed = 2f;
                EditorUtility.SetDirty(shooter);
                count++;
            }
            return count;
        }

        static int ConfigureRain()
        {
            GameObject root = GameObject.Find("Viewport rain");
            if (root == null) return 0;
            RainIntensity rain = root.GetComponent<RainIntensity>();
            if (rain == null) rain = root.AddComponent<RainIntensity>();
            rain.tracker = UnityEngine.Object.FindObjectOfType<DistanceTracker>();
            rain.layers = root.GetComponentsInChildren<ParticleSystem>(true);
            rain.maxRateMultiplier = 2.6f;
            rain.maxSpeedMultiplier = 1.7f;
            EditorUtility.SetDirty(rain);
            return rain.layers != null ? rain.layers.Length : 0;
        }

        static T FindChildComponent<T>(Transform parent, string name) where T : Component
        {
            foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
                if (t != parent && t.name == name) return t.GetComponent<T>();
            return null;
        }

        static T FindChildContains<T>(Transform parent, string part) where T : Component
        {
            foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
                if (t != parent && t.name.IndexOf(part, StringComparison.Ordinal) >= 0) return t.GetComponent<T>();
            return null;
        }
    }
}
