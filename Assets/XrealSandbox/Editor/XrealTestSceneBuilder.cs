using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace XrealSandbox.Editor
{
    /// <summary>
    /// Beam Pro + Air 2 Ultra 用のテストシーンを毎回同じ構成で作り直す。
    /// メニュー: Tools > XREAL Sandbox > Build Test Scene
    /// </summary>
    public static class XrealTestSceneBuilder
    {
        public const string ScenePath = "Assets/XrealSandbox/Scenes/XrealTest.unity";
        const string RigPrefabPath = "Packages/com.xreal.xr/Runtime/Prefabs/XR Interaction Hands Setup.prefab";
        const string MaterialFolder = "Assets/XrealSandbox/Materials";
        const string LitShader = "Universal Render Pipeline/Lit";

        // コンテンツは視野の狭いグラス向けに、正面やや下・1〜1.5m 先へ置く
        static readonly Vector3 TablePosition = new Vector3(0f, -0.45f, 1.0f);
        static readonly Vector3 TableSize = new Vector3(0.8f, 0.04f, 0.5f);
        static readonly Vector3 HudPosition = new Vector3(0f, 0.15f, 1.5f);
        const float CubeSize = 0.08f;

        [MenuItem("Tools/XREAL Sandbox/Build Test Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateLight();
            var head = CreateRig();
            var cubes = CreateTableAndCubes();
            var resetter = new GameObject("Sandbox Resetter").AddComponent<SandboxResetter>();
            SetTargets(resetter, cubes);
            CreateSpinner();
            CreateHud(head, resetter);

            EnsureFolder("Assets/XrealSandbox/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild(ScenePath);
            Debug.Log($"[XrealSandbox] Test scene saved: {ScenePath}");
        }

        static void CreateLight()
        {
            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        static Transform CreateRig()
        {
            AssetDatabase.ImportAsset(RigPrefabPath, ImportAssetOptions.ForceUpdate);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigPrefabPath);
            if (prefab == null) throw new System.InvalidOperationException($"Rig prefab not found: {RigPrefabPath}");

            var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var cam = rig.GetComponentInChildren<Camera>(true);
            if (cam == null) throw new System.InvalidOperationException("Rig has no Camera.");
            return cam.transform;
        }

        static Rigidbody[] CreateTableAndCubes()
        {
            var table = GameObject.CreatePrimitive(PrimitiveType.Cube);
            table.name = "Table";
            table.transform.position = TablePosition;
            table.transform.localScale = TableSize;
            table.GetComponent<Renderer>().sharedMaterial = GetMaterial("Table", new Color(0.35f, 0.75f, 1f));

            var colors = new[] { new Color(1f, 0.4f, 0.3f), new Color(0.4f, 1f, 0.5f), new Color(1f, 0.9f, 0.3f) };
            var cubes = new Rigidbody[colors.Length];
            for (int i = 0; i < colors.Length; i++)
            {
                var x = (i - 1) * 0.2f;
                var pos = TablePosition + new Vector3(x, TableSize.y / 2f + CubeSize / 2f + 0.01f, 0f);
                cubes[i] = CreateGrabbableCube($"Grab Cube {i + 1}", pos, GetMaterial($"Cube{i + 1}", colors[i]));
            }
            return cubes;
        }

        static Rigidbody CreateGrabbableCube(string name, Vector3 position, Material material)
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.position = position;
            cube.transform.localScale = Vector3.one * CubeSize;
            cube.GetComponent<Renderer>().sharedMaterial = material;

            var rb = cube.AddComponent<Rigidbody>();
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var grab = cube.AddComponent<XRGrabInteractable>();
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            grab.throwOnDetach = true;
            return rb;
        }

        static void CreateSpinner()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Spinner";
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = new Vector3(0.45f, 0.15f, 1.5f);
            go.transform.localScale = Vector3.one * 0.12f;
            go.GetComponent<Renderer>().sharedMaterial = GetMaterial("Spinner", new Color(0.9f, 0.4f, 1f));
            go.AddComponent<Spinner>();
        }

        static void CreateHud(Transform head, SandboxResetter resetter)
        {
            var canvasGo = new GameObject("Status HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(TrackedDeviceGraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = head.GetComponent<Camera>();
            var rt = (RectTransform)canvasGo.transform;
            rt.sizeDelta = new Vector2(600f, 420f);
            rt.position = HudPosition;
            rt.localScale = Vector3.one * 0.001f;

            var panel = CreateUiChild<Image>("Panel", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            panel.color = new Color(0.1f, 0.15f, 0.3f, 0.85f);

            var text = CreateUiChild<Text>("Status Text", rt, new Vector2(0f, 0.25f), Vector2.one, new Vector2(24f, 0f), new Vector2(-24f, -16f));
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 26;
            text.color = Color.white;
            text.supportRichText = true;
            text.text = "Starting...";

            var hud = canvasGo.AddComponent<XrealStatusHud>();
            var so = new SerializedObject(hud);
            so.FindProperty("output").objectReferenceValue = text;
            so.FindProperty("head").objectReferenceValue = head;
            so.ApplyModifiedPropertiesWithoutUndo();

            CreateResetButton(rt, resetter);
        }

        static void CreateResetButton(RectTransform parent, SandboxResetter resetter)
        {
            var image = CreateUiChild<Image>("Reset Button", parent, new Vector2(0.3f, 0.04f), new Vector2(0.7f, 0.2f), Vector2.zero, Vector2.zero);
            image.color = new Color(1f, 0.6f, 0.2f);
            var button = image.gameObject.AddComponent<Button>();
            UnityEventTools.AddPersistentListener(button.onClick, resetter.ResetAll);

            var label = CreateUiChild<Text>("Label", (RectTransform)image.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 30;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.black;
            label.text = "Reset Cubes";
        }

        static T CreateUiChild<T>(string name, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax) where T : Component
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return go.AddComponent<T>();
        }

        static void SetTargets(SandboxResetter resetter, Rigidbody[] cubes)
        {
            var so = new SerializedObject(resetter);
            var prop = so.FindProperty("targets");
            prop.arraySize = cubes.Length;
            for (int i = 0; i < cubes.Length; i++) prop.GetArrayElementAtIndex(i).objectReferenceValue = cubes[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Material GetMaterial(string name, Color color)
        {
            EnsureFolder(MaterialFolder);
            var path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;

            var shader = Shader.Find(LitShader);
            if (shader == null) throw new System.InvalidOperationException($"Shader not found: {LitShader}");
            mat = new Material(shader) { color = color };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        static void AddSceneToBuild(string path)
        {
            // テストシーンを先頭（起動シーン）にし、他は残す
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(path, true) };
            foreach (var s in EditorBuildSettings.scenes)
            {
                if (s.path != path) scenes.Add(s);
            }
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
