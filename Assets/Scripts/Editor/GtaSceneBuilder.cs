using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace GtaCity.Editor
{
    /// <summary>
    /// Editor utility & CLI entry point to build and save the GTA City directly in SampleScene.unity.
    /// Menu: GTA City -> Build & Save SampleScene
    /// </summary>
    public static class GtaSceneBuilder
    {
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("GTA City/Build & Save SampleScene")]
        public static void BuildAndSaveSampleScene()
        {
            Scene scene = EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

            // Clean old generated objects if re-running
            DestroyIfExists("CityWorld");
            DestroyIfExists("GameManager");

            // Ensure Directional Light looks bright and crisp
            Light dirLight = Object.FindAnyObjectByType<Light>();
            if (dirLight == null)
            {
                var lightGo = new GameObject("Directional Light");
                dirLight = lightGo.AddComponent<Light>();
                dirLight.type = LightType.Directional;
            }
            dirLight.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            dirLight.intensity = 1.6f;
            dirLight.color = new Color(1f, 0.96f, 0.88f);
            dirLight.shadows = LightShadows.Soft;

            // Ensure Main Camera is tagged properly
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.transform.position = new Vector3(-4f, 4.5f, -14f);
            cam.transform.LookAt(new Vector3(-4f, 1.5f, -6f));

            // Build static 3D city geometry into the scene so it's immediately visible in Scene View
            CityWorldGenerator.BuildStaticCity();

            // Add GameManager with GameBootstrap
            var gm = new GameObject("GameManager");
            gm.AddComponent<GameBootstrap>();

            // Ambient lighting polish
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.68f, 0.85f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.45f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.22f, 0.24f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, SampleScenePath);
            Debug.Log("[GTA City] SampleScene built and saved successfully!");
        }

        public static void BuildSceneFromCli()
        {
            BuildAndSaveSampleScene();
            AssetDatabase.SaveAssets();
        }

        private static void DestroyIfExists(string name)
        {
            var existing = GameObject.Find(name);
            if (existing != null)
                Object.DestroyImmediate(existing);
        }
    }
}
