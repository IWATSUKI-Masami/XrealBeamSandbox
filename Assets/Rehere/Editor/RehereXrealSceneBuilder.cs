using System.Linq;
using Rehere.Editor;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace XrealSandbox.Rehere.Editor
{
    /// <summary>
    /// Builds the Rehere demo scene for Beam Pro + Air 2 Ultra / One Pro + Eye (XREAL SDK).
    /// The device-independent part comes from the shared package (RehereSceneSetup).
    /// Menu: Tools > Rehere > Build XREAL Scene
    /// </summary>
    public static class RehereXrealSceneBuilder
    {
        public const string ScenePath = "Assets/Rehere/Scenes/RehereXreal.unity";
        const string RigPrefabPath = "Packages/com.xreal.xr/Runtime/Prefabs/XR Interaction Hands Setup.prefab";
        const string BundledScenesFolder = "Assets/Rehere/Scenes";
        // glTFast creates its materials at runtime, so the build has to contain the shader
        static readonly string[] RuntimeShaders = { "Shader Graphs/glTF-pbrMetallicRoughness", "Shader Graphs/glTF-unlit" };
        // The control panel: low and to the left, within reach of the controller ray and the hands
        static readonly Vector3 PanelPosition = new Vector3(-0.35f, -0.3f, 0.75f);

        [MenuItem("Tools/Rehere/Build XREAL Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var light = new GameObject("Directional Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            var (head, planes) = CreateRig();
            new GameObject("AR Session").AddComponent<ARSession>();
            RehereSceneSetup.Create(head, planes, PanelPosition, LoadBundledScenes());

            IncludeShaders(RuntimeShaders);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild(ScenePath);
            Debug.Log($"[Rehere] XREAL scene saved: {ScenePath}");
        }

        static (Camera head, ARPlaneManager planes) CreateRig()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigPrefabPath)
                ?? throw new System.InvalidOperationException($"Rig prefab not found: {RigPrefabPath}");
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            var head = rig.GetComponentInChildren<Camera>(true)
                ?? throw new System.InvalidOperationException("The rig has no Camera.");
            var origin = rig.GetComponentInChildren<XROrigin>(true)
                ?? throw new System.InvalidOperationException("The rig has no XR Origin.");

            // Floor detection (Air 2 Ultra). On One Pro + Eye the subsystem is missing and the floor falls back to the eye height
            var planes = origin.gameObject.AddComponent<ARPlaneManager>();
            planes.requestedDetectionMode = PlaneDetectionMode.Horizontal;
            return (head, planes);
        }

        static TextAsset[] LoadBundledScenes() =>
            AssetDatabase.FindAssets("t:TextAsset", new[] { BundledScenesFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.EndsWith(".bytes"))
                .Select(AssetDatabase.LoadAssetAtPath<TextAsset>)
                .ToArray();

        static void IncludeShaders(string[] names)
        {
            var settings = new SerializedObject(AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset"));
            var list = settings.FindProperty("m_AlwaysIncludedShaders");
            foreach (var name in names)
            {
                var shader = Shader.Find(name);
                if (shader == null) { Debug.LogWarning($"[Rehere] Shader not found: {name}"); continue; }
                var present = Enumerable.Range(0, list.arraySize).Any(i => list.GetArrayElementAtIndex(i).objectReferenceValue == shader);
                if (present) continue;
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = shader;
            }
            settings.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        static void AddSceneToBuild(string path)
        {
            // The Rehere scene first (the start scene); the others stay
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(path, true) };
            scenes.AddRange(EditorBuildSettings.scenes.Where(s => s.path != path));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
