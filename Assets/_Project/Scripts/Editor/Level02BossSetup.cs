using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TiantaiDash.EditorTools
{
    /// <summary>
    /// 把关卡二最后一块广告牌屏接入真正的 Boss 战；前五块只保留预警闪烁。
    /// 对现有场景就地修改，不重建关卡。
    /// </summary>
    public static class Level02BossSetup
    {
        [MenuItem("Tools/天台疾行/第二关 Boss 接入（广告牌狙击手）", false, 32)]
        public static void Apply()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/_Project/Scenes/Level_02.unity")
            {
                EditorUtility.DisplayDialog("第二关 Boss 接入", "请先打开 Level_02 场景。", "好");
                return;
            }
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("第二关 Boss 接入", "请先退出 Play 模式。", "好");
                return;
            }
            Debug.Log(ApplyInternal(scene));
        }

        public static string ApplyInternal(Scene scene)
        {
            PlayerJump player = UnityEngine.Object.FindObjectOfType<PlayerJump>();
            Transform bossT = null;
            float bestX = float.NegativeInfinity;
            foreach (Transform t in UnityEngine.Object.FindObjectsOfType<Transform>(true))
            {
                if (!t.name.StartsWith("Boss Billboard Screen", StringComparison.Ordinal)) continue;
                if (t.position.x > bestX) { bestX = t.position.x; bossT = t; }
            }
            if (bossT == null) return "[Level02 Boss] 找不到广告牌屏";

            // 前五块只是预警：清掉预览组件的 BGM 触发，避免提前切歌
            foreach (NeonRainThreatPreview preview in UnityEngine.Object.FindObjectsOfType<NeonRainThreatPreview>(true))
                if (preview.gameObject != bossT.gameObject) preview.bgmOnTrigger = null;

            NeonRainThreatPreview old = bossT.GetComponent<NeonRainThreatPreview>();
            if (old != null) UnityEngine.Object.DestroyImmediate(old);

            BillboardBoss boss = bossT.GetComponent<BillboardBoss>();
            if (boss == null) boss = bossT.gameObject.AddComponent<BillboardBoss>();
            boss.player = player != null ? player.transform : null;
            boss.gameplayCamera = Camera.main;
            boss.triggerX = bossT.position.x - 40f;
            boss.bulletSpeed = 12f;
            boss.warningSeconds = 0.6f;
            boss.introSeconds = 0.8f;

            Transform screenT = FindChild(bossT, "Screen");
            boss.screen = screenT != null ? screenT.GetComponent<SpriteRenderer>() : null;
            Transform chargeT = FindChildContains(bossT, "Magenta charge");
            boss.warning = chargeT != null ? chargeT.GetComponent<SpriteRenderer>() : null;

            EnemyHealth health = bossT.GetComponent<EnemyHealth>();
            if (health == null) health = bossT.gameObject.AddComponent<EnemyHealth>();
            health.SetMaxHealth(BillboardBoss.MaxHealth);
            boss.health = health;

            BoxCollider2D col = bossT.GetComponent<BoxCollider2D>();
            if (col == null) col = bossT.gameObject.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(6f, 3f);
            col.offset = Vector2.zero;
            bossT.gameObject.layer = GameLayers.Enemy;

            // 终点前的隐形门：Boss 没死就过不去，死了自动放行
            GameObject gateGo = GameObject.Find("Boss Arena Gate");
            if (gateGo == null) gateGo = new GameObject("Boss Arena Gate");
            gateGo.layer = GameLayers.Ground;
            Transform level = GameObject.Find("Level") != null ? GameObject.Find("Level").transform : bossT.parent;
            gateGo.transform.SetParent(level, true);
            gateGo.transform.position = new Vector3(bossT.position.x - 14f, bossT.position.y - 8f, 0f);
            BoxCollider2D gate = gateGo.GetComponent<BoxCollider2D>();
            if (gate == null) gate = gateGo.AddComponent<BoxCollider2D>();
            gate.isTrigger = false;
            gate.size = new Vector2(1f, 16f);
            boss.arenaGate = gate;

            EditorUtility.SetDirty(boss);
            EditorUtility.SetDirty(health);
            EditorUtility.SetDirty(col);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return string.Format("[Level02 Boss] 已接入 {0} x={1:F0}，血量 {2}，门 x={3:F0}",
                bossT.name, bossT.position.x, health.CurrentHealth, gateGo.transform.position.x);
        }

        static Transform FindChild(Transform parent, string name)
        {
            foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
                if (t != parent && t.name == name) return t;
            return null;
        }

        static Transform FindChildContains(Transform parent, string part)
        {
            foreach (Transform t in parent.GetComponentsInChildren<Transform>(true))
                if (t != parent && t.name.IndexOf(part, StringComparison.Ordinal) >= 0) return t;
            return null;
        }
    }
}
