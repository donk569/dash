using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TiantaiDash.EditorTools
{
    /// <summary>
    /// 第二关「霓虹雨街」重建器。
    /// 沿用第一关 LevelBuilder 的段落语法（直道 / 跳缝 / 悬空链 / 敌人段 / 爬升 / 双印记），
    /// 但段落顺序、随机种子、楼高与立面全部重排，避免和第一关看起来同一条街。
    /// 不生成双层上层路线，只有屋顶 + 少量悬空小平台。
    /// </summary>
    public static class Level02Rebuild
    {
        const string ScenePath = "Assets/_Project/Scenes/Level_02.unity";
        const string SpriteRoot = "Assets/_Project/Art/Sprites/";
        const float LevelLength = 1600f;
        const int Seed = 20261127;

        sealed class Plat
        {
            public float X, Width, Y;
            public bool IsFloat;
            public GameObject Go;
        }

        static readonly List<Plat> Platforms = new List<Plat>();
        static System.Random _rng;
        static Transform _root;
        static Transform _section;
        static float _x, _y;

        static ArtLibrary _art;
        static Sprite _tileRoof, _tileWall, _white;
        static Sprite[] _facades;
        static Sprite _puddle, _shooterFrame, _bossIdle;
        static Sprite _pickupScore, _pickupShield, _pickupSpeed, _pickupCoins;
        static Sprite _exitApproach, _exitThreshold, _exitField, _exitFrame;
        static Transform _player;
        static Camera _camera;

        [MenuItem("Tools/天台疾行/构建第二关（1600u 屋顶跑酷）", false, 30)]
        public static void RebuildLevel02()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.name != "Level_02")
            {
                EditorUtility.DisplayDialog("构建第二关", "请先打开并保存 Level_02 场景。", "好");
                return;
            }
            if (!EditorUtility.DisplayDialog("构建第二关",
                    "会删除当前 Level 根节点并用第一关段落语法重画。\nPlayer / Camera / Backdrop / Game 保留。\n继续？",
                    "重建", "取消"))
                return;

            RebuildInternal(scene);
        }

        /// <summary>供命令行 / 自动化调用，跳过确认框。</summary>
        public static void RebuildInternal(Scene scene)
        {
            LoadAssets();

            GameObject oldLevel = GameObject.Find("Level");
            if (oldLevel != null) UnityEngine.Object.DestroyImmediate(oldLevel);

            _root = new GameObject("Level").transform;
            _root.position = Vector3.zero;
            _rng = new System.Random(Seed);
            Platforms.Clear();
            _x = 0f;
            _y = 0f;

            // 开场直道（比第一关短，先给一段 6u 宽缝，再进入段落循环）
            BeginSection("01 Rain Arrival");
            Roof(30f, 0f);
            Gap(6f);
            Roof(20f, 0f);

            string[] order = new string[]
            {
                "Float", "Leap", "Double", "Gauntlet", "Climb", "Leap",
                "Float", "Double", "Leap", "Gauntlet", "Climb", "Float",
            };
            int step = 0;
            int guard = 0;
            while (_x < LevelLength && guard++ < 60)
            {
                BeginSection(string.Format("{0:D2} {1}", step + 2, SegmentLabel(order[step % order.Length])));
                switch (order[step % order.Length])
                {
                    case "Float": FloatChain(step % 3 == 0 ? 4 : 3); break;
                    case "Leap": LeapGap(); break;
                    case "Double": DoubleDash(); break;
                    case "Gauntlet": Gauntlet(); break;
                    case "Climb": ClimbDash(); break;
                }
                step++;
            }

            // 终点安全直道 + 霓虹门
            BeginSection(string.Format("{0:D2} Neon Gate", step + 2));
            Gap(5f);
            _y = Mathf.Clamp(_y, -2f, 6f);
            float portalStart = _x;
            Roof(38f, _y);
            float portalX = portalStart + 24f;
            float portalY = Platforms[Platforms.Count - 1].Y;
            CreatePortal(portalX, portalY);

            PlaceShooters(portalX);
            PlaceGrowthPickups(portalX);
            PlaceBossScreens(portalX);
            PlaceCoinTrail();

            // 预览射手 → 实体射手 / 子弹，并放入第一关的两种怪物（自动避让重叠）
            Level02CombatSetup.ApplyInternal(scene);
            // 广告牌屏改为放电陷阱，雨势随距离增强
            Level02ElectricSetup.ApplyInternal(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = _root.gameObject;
            Debug.Log(string.Format(
                "[Level02] 重建完成：{0} 平台 / {1} 射手 / 6 拾取 / Boss 屏 6 / 终点 x={2:F0}",
                Platforms.Count, 9, portalX));
        }

        // ---------------------------------------------------------------- 段落语法

        static string SegmentLabel(string key)
        {
            switch (key)
            {
                case "Float": return "Float Chain";
                case "Leap": return "Leap Gap";
                case "Double": return "Double Dash";
                case "Gauntlet": return "Rooftop Pressure";
                case "Climb": return "Climb and Drop";
                default: return key;
            }
        }

        static void LeapGap()
        {
            Gap(Range(4.5f, 6f));
            Roof(Range(20f, 26f), _y);
            Plat run = Platforms[Platforms.Count - 1];
            AddMarker(run.X + run.Width - 5f, run.Y);

            Gap(Range(14f, 16f));
            _y = Mathf.Clamp(_y + Range(-1.5f, 2f), -2f, 9f);
            Roof(Range(18f, 24f), _y);
        }

        static void FloatChain(int count)
        {
            for (int i = 0; i < count; i++)
            {
                Gap(Range(4.5f, 6f));
                _y = Mathf.Clamp(_y + Range(1f, 1.6f), -2f, 11f);
                Float(Range(8f, 10f), _y);
                if (i == 1)
                {
                    Plat f = Platforms[Platforms.Count - 1];
                    AddMarker(f.X + f.Width * 0.5f, f.Y);
                }
            }

            Gap(Range(8f, 10f));
            _y = Mathf.Clamp(_y - Range(3f, 5f), -2f, 6f);
            Roof(Range(16f, 22f), _y);
        }

        static void ClimbDash()
        {
            for (int i = 0; i < 3; i++)
            {
                Gap(Range(7f, 9f));
                _y = Mathf.Clamp(_y + 2.2f, -2f, 12f);
                Roof(Range(8f, 11f), _y);
            }

            Plat top = Platforms[Platforms.Count - 1];
            AddMarker(top.X + top.Width - 5f, top.Y);

            Gap(Range(20f, 23f));
            _y = Mathf.Clamp(_y - Range(7f, 10f), -2f, 4f);
            Roof(Range(20f, 26f), _y);
        }

        static void DoubleDash()
        {
            Gap(Range(4f, 5f));
            Roof(13f, _y);
            Plat a = Platforms[Platforms.Count - 1];
            AddMarker(a.X + a.Width - 5f, a.Y);

            Gap(Range(18f, 20f));
            Roof(11f, _y);
            Plat b = Platforms[Platforms.Count - 1];
            AddMarker(b.X + b.Width - 5f, b.Y);

            Gap(Range(20f, 22f));
            Roof(Range(18f, 24f), _y);
        }

        static void Gauntlet()
        {
            Gap(Range(5f, 6.5f));
            Roof(Range(15f, 19f), _y);

            Gap(Range(5f, 7f));
            Float(Range(7f, 9f), Mathf.Clamp(_y + Range(1f, 1.6f), -1f, 10f));

            Gap(Range(5f, 7f));
            Roof(Range(15f, 19f), _y);

            Gap(Range(4f, 5f));
            Roof(Range(20f, 24f), _y);
            Plat p = Platforms[Platforms.Count - 1];
            AddMarker(p.X + 3f, p.Y);
        }

        // ---------------------------------------------------------------- 基础构件

        static void BeginSection(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            _section = go.transform;
        }

        static void Gap(float gap) { _x += gap; }

        static void Roof(float width, float y)
        {
            CreatePlatform(width, y, false);
            _x += width;
        }

        static void Float(float width, float y)
        {
            CreatePlatform(width, y, true);
            _x += width;
        }

        static float Range(float a, float b)
        {
            return a + (float)_rng.NextDouble() * (b - a);
        }

        static void CreatePlatform(float width, float y, bool isFloat)
        {
            var go = new GameObject((isFloat ? "Float_" : "Roof_") + _x.ToString("F0"));
            go.layer = GameLayers.Ground;
            go.transform.SetParent(_section, false);
            go.transform.localPosition = new Vector3(_x + width * 0.5f, y, 0f);

            var col = go.AddComponent<BoxCollider2D>();
            var pp = go.AddComponent<PlatformPiece>();
            pp.width = width;
            pp.thickness = 1f;
            pp.bodyDepth = Level02BuildingDepth.BodyDepth;
            pp.isFloating = isFloat;
            pp.surfaceTint = new Color(0.35f, 0.55f, 0.85f, 1f);
            pp.solid = col;

            var slab = new GameObject("Slab");
            slab.transform.SetParent(go.transform, false);
            var slabSr = slab.AddComponent<SpriteRenderer>();
            slabSr.sprite = _tileRoof;
            slabSr.drawMode = SpriteDrawMode.Tiled;
            slabSr.sortingOrder = 0;
            pp.slab = slabSr;

            if (!isFloat)
            {
                var body = new GameObject("Body");
                body.transform.SetParent(go.transform, false);
                var bodySr = body.AddComponent<SpriteRenderer>();
                // 楼体只做纯色底板，窗户全部交给立面；否则 tile_wall 的紫色窗户会从立面缝隙里露出
                bodySr.sprite = _white;
                bodySr.drawMode = SpriteDrawMode.Tiled;
                bodySr.sortingOrder = -7;
                bodySr.color = new Color(0.16f, 0.26f, 0.46f, 1f);
                pp.body = bodySr;

                var depth = new GameObject("Wall depth");
                depth.transform.SetParent(go.transform, false);
                depth.transform.localPosition = new Vector3(0f, -1f - Level02BuildingDepth.BodyDepth * 0.5f, 0f);
                depth.transform.localScale = new Vector3(width, Level02BuildingDepth.BodyDepth, 1f);
                var depthSr = depth.AddComponent<SpriteRenderer>();
                depthSr.sprite = _white;
                depthSr.sortingOrder = -8;
                depthSr.color = new Color(0.10f, 0.16f, 0.30f, 1f);

                DecorateFacades(go.transform, width);
                DecoratePuddles(go.transform, width);
            }

            pp.Apply();

            Platforms.Add(new Plat { X = _x, Width = width, Y = y, IsFloat = isFloat, Go = go });
        }

        static void DecorateFacades(Transform parent, float width)
        {
            if (_facades == null || _facades.Length == 0) return;
            int index = 0;
            // 立面原始 96x64px = 96x4? 实际 scale 1 为 96x64u；
            // 横向按列数均分整块楼宽，纵向 2 行盖满 16u 楼体，保证没有缝。
            int cols = Mathf.Max(1, Mathf.CeilToInt(width / 12f));
            float tileW = width / cols;
            float scaleX = tileW / 96f;
            float scaleY = 8f / 64f;
            for (int row = 0; row < Level02BuildingDepth.FacadeRows; row++)
            {
                for (int col = 0; col < cols; col++, index++)
                {
                    float wx = -width * 0.5f + tileW * (col + 0.5f);
                    var go = new GameObject("Facade " + (index + 1));
                    go.transform.SetParent(parent, false);
                    go.transform.localPosition = new Vector3(wx, -4f - row * 8f, 0f);
                    go.transform.localScale = new Vector3(scaleX, scaleY, 1f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    int pick = (Mathf.Abs((int)(parent.position.x + wx)) + index * 3 + row * 2) % _facades.Length;
                    sr.sprite = _facades[pick];
                    sr.sortingOrder = -6;
                }
            }
        }

        static void DecoratePuddles(Transform parent, float width)
        {
            if (width < 12f || _puddle == null) return;
            int count = width > 24f ? 2 : 1;
            for (int i = 0; i < count; i++)
            {
                float wx = Range(-width * 0.5f + 3f, width * 0.5f - 3f);
                var go = new GameObject("Puddle reflection");
                go.transform.SetParent(parent, false);
                go.transform.localPosition = new Vector3(wx, -0.07f, 0f);
                go.transform.localScale = new Vector3(0.563f, 0.016f, 1f);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = _puddle;
                sr.sortingOrder = -5;
                sr.color = new Color(0.62f, 0.55f, 0.90f, 0.17f);
            }
        }

        static void AddMarker(float x, float y)
        {
            var go = new GameObject("Dash Marker");
            go.layer = GameLayers.Trigger;
            go.transform.SetParent(_section, false);
            go.transform.localPosition = new Vector3(x, y, 0f);

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.65f, 2.6f);
            col.offset = new Vector2(0f, 1.3f);
            go.AddComponent<DashMarker>();

            var arrow = new GameObject("Arrow");
            arrow.transform.SetParent(go.transform, false);
            arrow.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            var sr = arrow.AddComponent<SpriteRenderer>();
            sr.sprite = _art != null ? _art.dashArrow : null;
            sr.sortingOrder = 3;
        }

        // ---------------------------------------------------------------- 敌人 / Boss / 拾取

        static void PlaceShooters(float portalX)
        {
            float first = 150f;
            float last = Mathf.Max(first + 200f, portalX - 420f);
            for (int i = 0; i < 9; i++)
            {
                float target = Mathf.Lerp(first, last, i / 8f);
                Plat p = NearestPlatform(target, true);
                if (p == null) continue;
                float sx = p.X + p.Width * 0.5f;
                float sy = p.Y + 1.45f;
                CreateShooter(i + 1, sx, sy);
            }
        }

        static void CreateShooter(int index, float sx, float sy)
        {
            var go = new GameObject("PLACEHOLDER Shooter " + index.ToString("D2") + " x" + sx.ToString("F0"));
            go.transform.SetParent(_section, false);
            go.transform.localPosition = new Vector3(sx, sy, 0f);

            var preview = go.AddComponent<NeonRainThreatPreview>();
            preview.player = _player;
            preview.gameplayCamera = _camera;
            preview.triggerX = sx - 27f;
            preview.warningSeconds = 0.5f;
            preview.previewSpeed = -12f;
            preview.previewSeconds = 1.2f;

            var muzzleAnchor = new GameObject("Muzzle anchor");
            muzzleAnchor.transform.SetParent(go.transform, false);
            muzzleAnchor.transform.localPosition = new Vector3(-0.9f, 0f, 0f);

            var trigger = new GameObject("Trigger x" + (sx - 27f).ToString("F0") + " — warning 0.5 sec");
            trigger.transform.SetParent(go.transform, false);
            trigger.transform.localPosition = new Vector3(-27f, 0f, 0f);

            var drone = new GameObject("Shooter drone stand-in");
            drone.transform.SetParent(go.transform, false);
            drone.transform.localScale = new Vector3(0.85f, 0.85f, 1f);
            var droneSr = drone.AddComponent<SpriteRenderer>();
            droneSr.sprite = _shooterFrame;
            droneSr.sortingOrder = 6;

            var muzzle = new GameObject("Magenta muzzle — timed cosmetic preview");
            muzzle.transform.SetParent(go.transform, false);
            muzzle.transform.localPosition = new Vector3(-0.9f, 0f, 0f);
            muzzle.transform.localScale = new Vector3(0.11f, 0.08f, 1f);
            var muzzleSr = muzzle.AddComponent<SpriteRenderer>();
            muzzleSr.sprite = _puddle;
            muzzleSr.sortingOrder = 7;
            muzzleSr.color = new Color(1f, 0.19f, 0.68f, 0.68f);
            muzzleSr.enabled = false;

            var shot = new GameObject("PLACEHOLDER Cosmetic projectile — no collision");
            shot.transform.SetParent(go.transform, false);
            shot.transform.localPosition = new Vector3(-0.9f, 0f, 0f);
            shot.transform.localScale = new Vector3(0.08f, 0.03f, 1f);
            var shotSr = shot.AddComponent<SpriteRenderer>();
            shotSr.sprite = _puddle;
            shotSr.sortingOrder = 8;
            shotSr.color = new Color(1f, 0.31f, 0.85f, 1f);
            shotSr.enabled = false;

            preview.warning = muzzleSr;
            preview.trajectory = shotSr;
            preview.triggerX = sx - 27f;
        }

        static void PlaceBossScreens(float portalX)
        {
            float start = Mathf.Max(900f, portalX - 440f);
            for (int i = 0; i < 6; i++)
            {
                float bx = Mathf.Lerp(start, portalX - 40f, i / 5f);
                Plat p = NearestPlatform(bx, false);
                float by = (p != null ? p.Y : 0f) + 9.5f;
                CreateBossScreen(i + 1, bx, by);
            }
        }

        static void CreateBossScreen(int index, float bx, float by)
        {
            var go = new GameObject("Boss Billboard Screen " + index + " x" + bx.ToString("F0"));
            go.transform.SetParent(_section, false);
            go.transform.localPosition = new Vector3(bx, by, 0f);

            var preview = go.AddComponent<NeonRainThreatPreview>();
            preview.player = _player;
            preview.gameplayCamera = _camera;
            preview.triggerX = bx - 35f;
            preview.warningSeconds = 1.4f;

            var screen = new GameObject("Screen");
            screen.transform.SetParent(go.transform, false);
            var screenSr = screen.AddComponent<SpriteRenderer>();
            screenSr.sprite = _bossIdle;
            screenSr.sortingOrder = 3;

            var charge = new GameObject("Magenta charge — timed cosmetic preview");
            charge.transform.SetParent(go.transform, false);
            charge.transform.localScale = new Vector3(1.38f, 0.63f, 1f);
            var chargeSr = charge.AddComponent<SpriteRenderer>();
            chargeSr.sprite = _puddle;
            chargeSr.sortingOrder = 5;
            chargeSr.color = new Color(1f, 0.19f, 0.68f, 0.68f);
            chargeSr.enabled = false;

            var reveal = new GameObject("Reveal x" + (bx - 35f).ToString("F0"));
            reveal.transform.SetParent(go.transform, false);
            reveal.transform.localPosition = new Vector3(-35f, 0f, 0f);

            preview.warning = chargeSr;
            preview.trajectory = null;
        }

        static void PlaceGrowthPickups(float portalX)
        {
            float[] fractions = new float[] { 0.16f, 0.32f, 0.48f, 0.63f, 0.77f, 0.9f };
            PickupKind[] kinds = new PickupKind[]
            {
                PickupKind.ScoreFever, PickupKind.EnergyShield, PickupKind.ScoreFever,
                PickupKind.EnergyShield, PickupKind.SpeedCore, PickupKind.ScoreFever
            };

            var used = new List<Plat>();
            for (int i = 0; i < fractions.Length; i++)
            {
                Plat p = NearestPlatform(portalX * fractions[i], false, used);
                if (p == null) continue;
                used.Add(p);
                float px = p.X + Mathf.Clamp(p.Width * 0.5f, 3f, p.Width - 3f);
                CreatePickup(i + 1, px, p.Y + GrowthPickup.HeightAboveRoof, kinds[i]);
            }
        }

        static void CreatePickup(int index, float px, float py, PickupKind kind)
        {
            var go = new GameObject("Pickup " + kind + " x" + px.ToString("F0"));
            go.transform.SetParent(_section, false);
            go.transform.localPosition = new Vector3(px, py, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = PickupSprite(kind);
            sr.sortingOrder = 16;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.05f, 0.9f);

            var pickup = go.AddComponent<GrowthPickup>();
            var so = new SerializedObject(pickup);
            var prop = so.FindProperty("kind");
            if (prop != null)
            {
                prop.enumValueIndex = (int)kind;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        static Sprite PickupSprite(PickupKind kind)
        {
            switch (kind)
            {
                case PickupKind.ScoreFever: return _pickupScore;
                case PickupKind.EnergyShield: return _pickupShield;
                case PickupKind.SpeedCore: return _pickupSpeed;
                default: return _pickupCoins;
            }
        }

        static void PlaceCoinTrail()
        {
            if (_art == null || _art.coin == null) return;

            var roofs = new List<Plat>();
            foreach (Plat p in Platforms) if (!p.IsFloat && p.Width >= 12f) roofs.Add(p);
            roofs.Sort(delegate(Plat a, Plat b) { return b.Width.CompareTo(a.Width); });

            int trails = Mathf.Min(3, roofs.Count);
            for (int t = 0; t < trails; t++)
            {
                Plat roof = roofs[t];
                int count = 8;
                float spacing = 2.2f;
                float startX = roof.X + 3f;
                for (int i = 0; i < count; i++)
                {
                    float cx = startX + i * spacing;
                    if (cx > roof.X + roof.Width - 2f) break;
                    var go = new GameObject("Coin");
                    go.transform.SetParent(_section, false);
                    go.transform.localPosition = new Vector3(cx, roof.Y + 1.15f, 0f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = _art.coin;
                    sr.sortingOrder = 7;
                    var col = go.AddComponent<BoxCollider2D>();
                    col.isTrigger = true;
                    col.size = new Vector2(1.1f, 1.1f);
                    go.AddComponent<Coin>();
                }
            }
        }

        static Plat NearestPlatform(float x, bool preferFloat, List<Plat> exclude = null)
        {
            Plat best = null;
            float bestScore = float.MaxValue;
            foreach (Plat p in Platforms)
            {
                if (exclude != null && exclude.Contains(p)) continue;
                float center = p.X + p.Width * 0.5f;
                float score = Mathf.Abs(center - x);
                if (preferFloat && p.IsFloat && score < 25f) score -= 8f;
                if (!preferFloat && !p.IsFloat && score < 30f) score -= 10f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = p;
                }
            }
            return best;
        }

        // ---------------------------------------------------------------- 终点

        static void CreatePortal(float x, float y)
        {
            var go = new GameObject("Portal Exit x" + x.ToString("F0") + " — neon rain gate");
            go.layer = GameLayers.Trigger;
            go.transform.SetParent(_root, false);
            go.transform.localPosition = new Vector3(x, y, 0f);

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(3f, 8f);
            col.offset = new Vector2(0f, 4f);
            var portal = go.AddComponent<PortalExit>();
            portal.Configure(3f, 8f);

            AddChildSprite(go.transform, "Banner", new Vector3(0f, 7f, 0f), _art != null && _art.bigBanners.Length > 0 ? _art.bigBanners[0] : null, 2, Vector3.one);
            AddChildSprite(go.transform, "Open", new Vector3(-5f, 3f, 0f), _art != null ? _art.openSign : null, 2, Vector3.one);
            AddChildSprite(go.transform, "Box", new Vector3(5f, 1.2f, 0f), _art != null ? _art.controlBox : null, 1, Vector3.one);

            AddChildTiled(go.transform, "Approach Rail and Beacons", new Vector3(-14f, 2.25f, 0f), new Vector2(17f, 4.5f), _exitApproach, 2);
            AddChildTiled(go.transform, "Threshold and Rain Reflections", new Vector3(-9f, -0.5f, 0f), new Vector2(26f, 2f), _exitThreshold, 2);
            AddChildTiled(go.transform, "Cyan Transit Field", new Vector3(-1f, 2.63f, 0f), new Vector2(6f, 5.3f), _exitField, 3);
            AddChildTiled(go.transform, "Industrial Gate Frame", new Vector3(-1f, 3.5f, 0f), new Vector2(10f, 7f), _exitFrame, 4);

            var visuals = new GameObject("Neon Rain Checkpoint Visuals");
            visuals.transform.SetParent(go.transform, false);
        }

        static void AddChildSprite(Transform parent, string name, Vector3 local, Sprite sprite, int order, Vector3 scale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
        }

        static void AddChildTiled(Transform parent, string name, Vector3 local, Vector2 size, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.tileMode = SpriteTileMode.Continuous;
            sr.size = size;
            sr.sortingOrder = order;
        }

        // ---------------------------------------------------------------- 素材

        static void LoadAssets()
        {
            _art = AssetDatabase.LoadAssetAtPath<ArtLibrary>("Assets/_Project/Art/ArtLibrary.asset");
            _tileRoof = Load("Tiles/tile_roof");
            _tileWall = Load("Tiles/tile_wall");
            _white = _art != null ? _art.white : Load("UI/ui_white");
            _facades = new Sprite[]
            {
                Load("Tiles/NeonRain/Blue/facade_neon_rain_old_apartment_blue_v01"),
                Load("Tiles/NeonRain/Blue/facade_neon_rain_mixed_use_blue_v01"),
                Load("Tiles/NeonRain/Blue/facade_neon_rain_glass_office_blue_v01"),
                Load("Tiles/NeonRain/Blue/facade_neon_rain_repair_block_blue_v01"),
                Load("Tiles/NeonRain/Blue/facade_neon_rain_retrofitted_plant_blue_v01"),
            };
            _puddle = _art != null ? _art.moonGlow : Load("Props/prop_moon_glow");
            _shooterFrame = _art != null && _art.shooterDroneFrames.Length > 0 ? _art.shooterDroneFrames[0] : null;
            _bossIdle = _art != null && _art.bossBillboardIdle.Length > 0 ? _art.bossBillboardIdle[0] : null;
            _pickupScore = Load("Props/Growth/pickup_score_fever");
            _pickupShield = Load("Props/Growth/pickup_energy_shield");
            _pickupSpeed = Load("Props/Growth/pickup_speed_core");
            _pickupCoins = Load("Props/Growth/pickup_coin_field");
            _exitApproach = Load("Props/NeonRain/exit_checkpoint_approach");
            _exitThreshold = Load("Props/NeonRain/exit_checkpoint_threshold");
            _exitField = Load("Props/NeonRain/exit_checkpoint_field");
            _exitFrame = Load("Props/NeonRain/exit_checkpoint_frame");

            PlayerJump jump = UnityEngine.Object.FindObjectOfType<PlayerJump>();
            _player = jump != null ? jump.transform : null;
            _camera = Camera.main;
        }

        static Sprite Load(string relative)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(SpriteRoot + relative + ".png");
        }
    }
}
