using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TiantaiDash.EditorTools
{
    /// <summary>
    /// 加深关卡二的屋顶楼体，避免相机拉远/玩家下坠时看到楼的底边。
    /// 只改楼体深度与立面的行数，不动屋顶宽度、平台高度和碰撞。
    /// </summary>
    public static class Level02BuildingDepth
    {
        public const float BodyDepth = 48f;
        public const int FacadeRows = 6;

        [MenuItem("Tools/天台疾行/第二关加深楼体（避免露底）", false, 34)]
        public static void Apply()
        {
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/_Project/Scenes/Level_02.unity")
            {
                EditorUtility.DisplayDialog("第二关加深楼体", "请先打开 Level_02 场景。", "好");
                return;
            }
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("第二关加深楼体", "请先退出 Play 模式。", "好");
                return;
            }
            Debug.Log(ApplyInternal(scene));
        }

        public static string ApplyInternal(Scene scene)
        {
            int roofs = 0;
            foreach (PlatformPiece pp in UnityEngine.Object.FindObjectsOfType<PlatformPiece>(true))
            {
                if (pp == null || pp.isFloating) continue;
                if (!pp.gameObject.name.StartsWith("Roof_", StringComparison.Ordinal)) continue;
                Deepen(pp);
                EditorUtility.SetDirty(pp);
                roofs++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return string.Format("[Level02 楼体] {0} 栋已加深到 {1}u / {2} 行立面", roofs, BodyDepth, FacadeRows);
        }

        static void Deepen(PlatformPiece pp)
        {
            Transform root = pp.transform;
            List<Sprite> sprites = new List<Sprite>();
            int cols = 0;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (!child.name.StartsWith("Facade ", StringComparison.Ordinal)) continue;
                SpriteRenderer sr = child.GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite != null) sprites.Add(sr.sprite);
                if (child.localPosition.y > -8f) cols++;
            }
            if (cols <= 0) cols = Mathf.Max(1, Mathf.CeilToInt(pp.width / 12f));

            for (int i = root.childCount - 1; i >= 0; i--)
            {
                Transform child = root.GetChild(i);
                if (child.name.StartsWith("Facade ", StringComparison.Ordinal))
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
            }

            pp.bodyDepth = BodyDepth;
            pp.Apply();

            if (sprites.Count == 0) return;
            float tileW = pp.width / cols;
            float scaleX = tileW / 96f;
            float scaleY = 8f / 64f;
            int index = 0;
            for (int row = 0; row < FacadeRows; row++)
            {
                for (int col = 0; col < cols; col++, index++)
                {
                    var go = new GameObject("Facade " + (index + 1));
                    go.transform.SetParent(root, false);
                    go.transform.localPosition = new Vector3(-pp.width * 0.5f + tileW * (col + 0.5f), -4f - row * 8f, 0f);
                    go.transform.localScale = new Vector3(scaleX, scaleY, 1f);
                    var sr = go.AddComponent<SpriteRenderer>();
                    int pick = (Mathf.Abs((int)(root.position.x + col * 3)) + row * 2 + col) % sprites.Count;
                    sr.sprite = sprites[pick];
                    sr.sortingOrder = -6;
                }
            }
        }
    }
}
