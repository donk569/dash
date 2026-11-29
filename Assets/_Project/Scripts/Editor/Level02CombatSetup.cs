using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TiantaiDash.EditorTools
{
    /// <summary>
    /// 第二关战斗接入（对现有场景就地改，不重建关卡）：
    /// 1) 9 个无碰撞射手预览 → 真正的 ShooterDrone（有血、会预警、会射弹）；
    /// 2) 复用第一关的 Drone / Turret 预制体，挑选互相不重叠、也不压在印记/拾取/射手/广告牌上的平台落位。
    /// </summary>
    public static class Level02CombatSetup
    {
        const string ScenePath = "Assets/_Project/Scenes/Level_02.unity";

        [MenuItem("Tools/天台疾行/第二关战斗接入（射手+子弹+老怪）", false, 31)]
        public static void Apply()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                EditorUtility.DisplayDialog("第二关战斗接入", "请先打开 Level_02 场景。", "好");
                return;
            }
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("第二关战斗接入", "请先退出 Play 模式。", "好");
                return;
            }
            string report = ApplyInternal(scene);
            Debug.Log(report);
        }

        /// <summary>供生成器 / MCP 调用，跳过确认框。返回落位报告。</summary>
        public static string ApplyInternal(Scene scene)
        {
            ArtLibrary art = AssetDatabase.LoadAssetAtPath<ArtLibrary>("Assets/_Project/Art/ArtLibrary.asset");
            PlayerJump player = UnityEngine.Object.FindObjectOfType<PlayerJump>();
            Camera cam = Camera.main;

            int shooters = ConvertShooters(player != null ? player.transform : null, cam);
            int moved = DeoverlapShooters();
            string classic = PlaceClassicEnemies(art);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return string.Format("[Level02 战斗接入] 射手 {0}/9 已转为实体，{1} 个避开印记；经典怪物：{2}",
                shooters, moved, classic);
        }

        /// <summary>原生成器把 3 个射手摆在了疾行印记正上方，这里把它们横向挪开。</summary>
        static int DeoverlapShooters()
        {
            var blockers = new List<float>();
            foreach (Transform t in GameObject.Find("Level").transform.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("Dash Marker", StringComparison.Ordinal) ||
                    t.name.StartsWith("Pickup ", StringComparison.Ordinal) ||
                    t.name.StartsWith("Boss Billboard Screen", StringComparison.Ordinal))
                    blockers.Add(t.position.x);
            }

            int moved = 0;
            ShooterDrone[] shooters = UnityEngine.Object.FindObjectsOfType<ShooterDrone>(true);
            foreach (ShooterDrone shooter in shooters)
            {
                float x = shooter.transform.position.x;
                bool tooClose = false;
                for (int i = 0; i < blockers.Count; i++)
                    if (Mathf.Abs(x - blockers[i]) < 9f) { tooClose = true; break; }
                if (!tooClose) continue;

                float bestShift = 0f;
                float bestClearance = -1f;
                float[] candidates = { 9f, -9f, 12f, -12f, 15f, -15f, -18f, 18f };
                for (int c = 0; c < candidates.Length; c++)
                {
                    float test = x + candidates[c];
                    float clearance = 999f;
                    for (int i = 0; i < blockers.Count; i++)
                        clearance = Mathf.Min(clearance, Mathf.Abs(test - blockers[i]));
                    foreach (ShooterDrone other in shooters)
                    {
                        if (other == shooter || other == null) continue;
                        clearance = Mathf.Min(clearance, Mathf.Abs(test - other.transform.position.x));
                    }
                    if (clearance > bestClearance) { bestClearance = clearance; bestShift = candidates[c]; }
                }
                if (Mathf.Abs(bestShift) < 0.01f || bestClearance < 9f) continue;

                shooter.transform.position += Vector3.right * bestShift;
                shooter.triggerX += bestShift;
                shooter.name = "Shooter Drone x" + shooter.transform.position.x.ToString("F0");
                moved++;
            }
            return moved;
        }

        static int ConvertShooters(Transform player, Camera cam)
        {
            int count = 0;
            Transform[] all = UnityEngine.Object.FindObjectsOfType<Transform>(true);
            foreach (Transform t in all)
            {
                if (t == null || !t.name.StartsWith("PLACEHOLDER Shooter", StringComparison.Ordinal)) continue;
                if (t.GetComponent<ShooterDrone>() != null) continue;

                NeonRainThreatPreview preview = t.GetComponent<NeonRainThreatPreview>();
                SpriteRenderer muzzle = preview != null ? preview.warning : null;
                Transform anchor = t.Find("Muzzle anchor");
                Transform droneT = t.Find("Shooter drone stand-in");
                SpriteRenderer visual = droneT != null ? droneT.GetComponent<SpriteRenderer>() : null;
                float triggerX = preview != null ? preview.triggerX : t.position.x - 27f;
                float warn = preview != null ? preview.warningSeconds : 0.5f;

                if (preview != null) UnityEngine.Object.DestroyImmediate(preview);

                ShooterDrone shooter = t.gameObject.AddComponent<ShooterDrone>();
                shooter.player = player;
                shooter.gameplayCamera = cam;
                shooter.muzzle = muzzle;
                shooter.muzzleAnchor = anchor;
                shooter.droneVisual = visual;
                shooter.triggerX = triggerX;
                shooter.warningSeconds = warn;
                shooter.fireInterval = 1.8f;
                shooter.bulletSpeed = 12f;

                EnemyHealth health = t.GetComponent<EnemyHealth>();
                if (health == null) health = t.gameObject.AddComponent<EnemyHealth>();
                health.SetMaxHealth(1);
                shooter.health = health;

                EnemyController ctrl = t.GetComponent<EnemyController>();
                if (ctrl == null) ctrl = t.gameObject.AddComponent<EnemyController>();
                ctrl.contactDamage = 1;
                ctrl.chase = false;
                ctrl.patrolRange = 0f;
                ctrl.patrolSpeed = 0f;

                BoxCollider2D col = t.GetComponent<BoxCollider2D>();
                if (col == null) col = t.gameObject.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(1.4f, 1.2f);
                t.gameObject.layer = GameLayers.Enemy;
                t.name = "Shooter Drone " + (++count).ToString("D2") + " x" + t.position.x.ToString("F0");

                // 预览用的空 Trigger 子节点不再需要，留着只会误导场景阅读
                for (int i = t.childCount - 1; i >= 0; i--)
                {
                    Transform child = t.GetChild(i);
                    if (child.name.StartsWith("Trigger x", StringComparison.Ordinal) ||
                        child.name.StartsWith("Reveal x", StringComparison.Ordinal))
                        UnityEngine.Object.DestroyImmediate(child.gameObject);
                }
            }
            return count;
        }

        static string PlaceClassicEnemies(ArtLibrary art)
        {
            Transform level = GameObject.Find("Level") != null ? GameObject.Find("Level").transform : null;
            if (level == null) return "找不到 Level 根节点";

            // 怪物实例挂在分组下，重复运行时先整组清掉，绝不能留出两份重叠的怪
            foreach (Transform t in level.GetComponentsInChildren<Transform>(true))
            {
                if (t != null && (t.name.StartsWith("Drone L2", StringComparison.Ordinal) ||
                                  t.name.StartsWith("Turret L2", StringComparison.Ordinal)))
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
            }
            GameObject old = GameObject.Find("Level 02 Classic Enemies");
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
            Transform group = new GameObject("Level 02 Classic Enemies").transform;
            group.SetParent(level, false);

            // 所有已占用的横向位置：新怪必须离它们足够远，才不会出现怪物重叠
            var occupied = new List<Vector2>();   // x, 需要保留的横向距离
            Collect(level, "Shooter Drone", 16f, occupied);
            Collect(level, "Boss Billboard Screen", 18f, occupied);
            Collect(level, "Dash Marker", 10f, occupied);
            Collect(level, "Pickup ", 10f, occupied);
            Collect(level, "Coin", 6f, occupied);
            Collect(level, "Portal Exit", 45f, occupied);

            GameObject dronePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Drone.prefab");
            GameObject turretPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Turret.prefab");
            if (dronePrefab == null || turretPrefab == null) return "Drone / Turret 预制体缺失";

            var candidates = new List<PlatformSlot>();
            for (int i = 0; i < level.childCount; i++)
            {
                Transform section = level.GetChild(i);
                if (section == group) continue;
                for (int j = 0; j < section.childCount; j++)
                {
                    Transform t = section.GetChild(j);
                    PlatformPiece pp = t.GetComponent<PlatformPiece>();
                    if (pp == null) continue;
                    bool roof = t.name.StartsWith("Roof_", StringComparison.Ordinal);
                    bool floating = t.name.StartsWith("Float_", StringComparison.Ordinal);
                    if (!roof && !floating) continue;
                    float x = t.position.x;
                    if (x < 120f || x > 1540f || (roof ? pp.width < 10f : pp.width < 7f)) continue;
                    candidates.Add(new PlatformSlot { X = x, Y = t.position.y, Section = section });
                }
            }
            candidates.Sort((a, b) => a.X.CompareTo(b.X));

            var placed = new List<string>();
            int count = 0;
            foreach (PlatformSlot slot in candidates)
            {
                if (count >= 11) break;
                bool blocked = false;
                foreach (Vector2 o in occupied)
                    if (Mathf.Abs(slot.X - o.x) < o.y) { blocked = true; break; }
                if (blocked) continue;

                bool drone = count % 2 == 0;
                GameObject prefab = drone ? dronePrefab : turretPrefab;
                GameObject go = PrefabUtility.InstantiatePrefab(prefab, level.gameObject.scene) as GameObject;
                if (go == null) continue;
                go.transform.SetParent(group, true);
                go.transform.position = new Vector3(slot.X, slot.Y + (drone ? 4.5f : 1.1f), 0f);
                go.name = (drone ? "Drone L2 " : "Turret L2 ") + (count + 1).ToString("D2") + " x" + slot.X.ToString("F0");
                ConfigureEnemy(go, art, drone);
                occupied.Add(new Vector2(slot.X, 18f));   // 怪物彼此至少隔 18u
                placed.Add(go.name + " @x" + slot.X.ToString("F0") + ",y" + go.transform.position.y.ToString("F1"));
                count++;
            }

            return count + " 只（" + string.Join(" | ", placed.ToArray()) + "）";
        }

        static void Collect(Transform root, string prefix, float clearance, List<Vector2> occupied)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t != null && t.name.StartsWith(prefix, StringComparison.Ordinal))
                    occupied.Add(new Vector2(t.position.x, clearance));
        }

        static void ConfigureEnemy(GameObject go, ArtLibrary art, bool drone)
        {
            go.layer = GameLayers.Enemy;

            BoxCollider2D col = go.GetComponent<BoxCollider2D>();
            if (col == null) col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = drone ? new Vector2(1.6f, 1.2f) : new Vector2(1.4f, 1.8f);

            Transform visual = go.transform.Find("Visual");
            if (visual == null)
            {
                var v = new GameObject("Visual");
                v.transform.SetParent(go.transform, false);
                visual = v.transform;
            }
            if (visual.GetComponent<SpriteRenderer>() == null) visual.gameObject.AddComponent<SpriteRenderer>();
            EnemyVisual enemyVisual = visual.GetComponent<EnemyVisual>();
            if (enemyVisual == null) enemyVisual = visual.gameObject.AddComponent<EnemyVisual>();
            enemyVisual.SetFrames(drone ? (art != null ? art.droneFrames : null)
                                        : (art != null ? art.turretFrames : null), drone ? 8f : 10f);

            EnemyHealth health = go.GetComponent<EnemyHealth>();
            if (health == null) health = go.AddComponent<EnemyHealth>();
            health.SetMaxHealth(drone ? 2 : 3);

            EnemyController ctrl = go.GetComponent<EnemyController>();
            if (ctrl == null) ctrl = go.AddComponent<EnemyController>();
            ctrl.contactDamage = 1;
            ctrl.chase = false;
            ctrl.patrolRange = drone ? 3.5f : 0f;
            ctrl.patrolSpeed = drone ? 1.8f : 0f;

            if (drone && go.GetComponent<HoverBob>() == null) go.AddComponent<HoverBob>();
        }

        sealed class PlatformSlot
        {
            public float X;
            public float Y;
            public Transform Section;
        }
    }
}
