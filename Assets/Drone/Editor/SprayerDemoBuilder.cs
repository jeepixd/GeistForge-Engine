using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Builds SprayerDrone.prefab and SprayerDroneDemo.unity deterministically
/// from Assets/Drone/Models/SprayerDrone/CropSprayingDrone.fbx.
/// </summary>
public static class SprayerDemoBuilder
{
    private const string FbxPath = "Assets/Drone/Models/SprayerDrone/CropSprayingDrone.fbx";
    private const string AssetDir = "Assets/Drone/Models/SprayerDrone";
    private const string PrefabPath = "Assets/Drone/prefabs/SprayerDrone.prefab";
    private const string ScenePath = "Assets/Drone/Scene/SprayerDroneDemo.unity";

    [MenuItem("Tools/GeistForge/Build Sprayer Demo")]
    public static void BuildAll()
    {
        EnsureFolder(AssetDir);
        EnsureFolder("Assets/Drone/prefabs");
        EnsureFolder("Assets/Drone/Scene");

        Material mistMat = CreateOrLoadSprayMaterial();
        Material soilMat = CreateOrLoadLitMaterial($"{AssetDir}/FieldSoil.mat", new Color(0.28f, 0.20f, 0.13f, 1f), 0.1f);
        Material stemMat = CreateOrLoadLitMaterial($"{AssetDir}/PlantStem.mat", new Color(0.24f, 0.16f, 0.09f, 1f), 0.1f);
        Material leafMat = CreateOrLoadLitMaterial($"{AssetDir}/PlantLeaf.mat", new Color(0.18f, 0.56f, 0.20f, 1f), 0.25f);

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Lighting
        GameObject lightGo = new GameObject("Directional Light");
        Light sun = lightGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.3f;
        sun.color = new Color(1f, 0.96f, 0.90f, 1f);
        sun.shadows = LightShadows.Soft;
        lightGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

        // Ground
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.position = Vector3.zero;
        ground.transform.localScale = new Vector3(2.4f, 1f, 2.4f);
        ground.GetComponent<MeshRenderer>().sharedMaterial = soilMat;

        // Crop Field: 3 rows x 7 plants
        GameObject fieldRoot = new GameObject("CropField");
        float[] rowXs = { -3f, 0f, 3f };
        for (int r = 0; r < rowXs.Length; r++)
        {
            GameObject row = new GameObject($"CropRow_{r + 1}");
            row.transform.SetParent(fieldRoot.transform, false);
            for (int p = 0; p < 7; p++)
            {
                float z = -6f + p * 2f;
                GameObject plant = CreatePlantCluster($"Plant_{r + 1}_{p + 1}", new Vector3(rowXs[r], 0f, z), stemMat, leafMat);
                plant.transform.SetParent(row.transform, true);
            }
        }

        // SprayerDrone root (zero rotation, clean wrapper around unbaked FBX)
        GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (fbxAsset == null)
        {
            Debug.LogError($"[SprayerDemoBuilder] Missing FBX at {FbxPath}");
            return;
        }

        GameObject droneRoot = new GameObject("SprayerDrone");
        droneRoot.transform.position = Vector3.zero;
        droneRoot.transform.rotation = Quaternion.identity;

        GameObject modelInstance = (GameObject)PrefabUtility.InstantiatePrefab(fbxAsset);
        modelInstance.name = "Model";
        modelInstance.transform.SetParent(droneRoot.transform, false);
        modelInstance.transform.localPosition = Vector3.zero;

        List<Transform> rotorList = new List<Transform>(6);
        List<ParticleSystem> nozzlePsList = new List<ParticleSystem>(6);

        GameObject emittersGroup = new GameObject("SprayEmitters");
        emittersGroup.transform.SetParent(droneRoot.transform, false);

        for (int i = 1; i <= 6; i++)
        {
            Transform rotor = modelInstance.transform.Find($"Rotor_{i}");
            if (rotor != null) rotorList.Add(rotor);

            Transform nozzleAnchor = modelInstance.transform.Find($"Nozzle_{i}");
            Vector3 emitterLocalPos = nozzleAnchor != null
                ? droneRoot.transform.InverseTransformPoint(nozzleAnchor.position)
                : Vector3.up * 0.57f;

            // Fresh child rotated (90, 0, 0) so local +Z points straight world DOWN,
            // decoupled from the FBX root's 270-degree X rotation.
            GameObject emitterGo = new GameObject($"SprayEmitter_{i}");
            emitterGo.transform.SetParent(emittersGroup.transform, false);
            emitterGo.transform.localPosition = emitterLocalPos;
            emitterGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            ParticleSystem ps = ConfigureSprayParticleSystem(emitterGo, mistMat);
            nozzlePsList.Add(ps);
        }

        SprayerDroneVisuals visuals = droneRoot.AddComponent<SprayerDroneVisuals>();
        visuals.ConfigureReferences(rotorList.ToArray(), nozzlePsList.ToArray());

        // Save reusable prefab (without demo patrol attached)
        GameObject prefabAsset = PrefabUtility.SaveAsPrefabAssetAndConnect(droneRoot, PrefabPath, InteractionMode.AutomatedAction);

        // Place drone at start of row 1 and attach demo patrol ONLY on the scene instance
        droneRoot.transform.position = new Vector3(-3f, 2.1f, -6f);
        droneRoot.AddComponent<SprayerRowPassDemo>();

        // Camera framed on 3/4 view of drone and crop rows
        GameObject camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        Camera cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.fieldOfView = 50f;
        camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(-7.4f, 4.0f, -9.2f);
        camGo.transform.LookAt(new Vector3(-2.0f, 1.4f, -3.5f));

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Debug.Log($"[SprayerDemoBuilder] Built prefab={prefabAsset != null} ({PrefabPath}), rotors={rotorList.Count}, nozzles={nozzlePsList.Count}, scene={ScenePath}");
    }

    private static GameObject CreatePlantCluster(string name, Vector3 pos, Material stemMat, Material leafMat)
    {
        GameObject root = new GameObject(name);
        root.transform.position = pos;

        GameObject stem = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        stem.name = "Stem";
        stem.transform.SetParent(root.transform, false);
        stem.transform.localPosition = new Vector3(0f, 0.25f, 0f);
        stem.transform.localScale = new Vector3(0.08f, 0.25f, 0.08f);
        stem.GetComponent<MeshRenderer>().sharedMaterial = stemMat;

        Vector3[] offsets =
        {
            new Vector3(0f, 0.62f, 0f),
            new Vector3(0.18f, 0.50f, 0.12f),
            new Vector3(-0.18f, 0.52f, -0.10f),
        };
        float[] scales = { 0.52f, 0.36f, 0.34f };

        for (int i = 0; i < offsets.Length; i++)
        {
            GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            leaf.name = $"Canopy_{i + 1}";
            leaf.transform.SetParent(root.transform, false);
            leaf.transform.localPosition = offsets[i];
            leaf.transform.localScale = new Vector3(scales[i], scales[i] * 0.72f, scales[i]);
            leaf.GetComponent<MeshRenderer>().sharedMaterial = leafMat;
        }

        return root;
    }

    private static ParticleSystem ConfigureSprayParticleSystem(GameObject go, Material mistMat)
    {
        ParticleSystem ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.playOnAwake = true;
        main.prewarm = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.70f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.8f, 3.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
        main.startColor = new Color(0.84f, 0.98f, 0.95f, 0.55f);
        main.gravityModifier = 0.15f;
        main.maxParticles = 180;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 45f;

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 22f;
        shape.radius = 0.03f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve(
            new Keyframe(0f, 0.4f),
            new Keyframe(0.6f, 1.0f),
            new Keyframe(1f, 1.6f));
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.86f, 1.0f, 0.96f), 0f),
                new GradientColorKey(new Color(0.75f, 0.95f, 0.88f), 1f),
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.55f, 0.15f),
                new GradientAlphaKey(0.32f, 0.7f),
                new GradientAlphaKey(0f, 1f),
            });
        colorOverLifetime.color = grad;

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = mistMat;
        psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        psr.receiveShadows = false;

        return ps;
    }

    private static Material CreateOrLoadSprayMaterial()
    {
        string texPath = $"{AssetDir}/SprayMistDot.png";
        if (!File.Exists(texPath))
        {
            const int size = 64;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - dist);
                    alpha = alpha * alpha;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            File.WriteAllBytes(texPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceUpdate);
        }

        string matPath = $"{AssetDir}/SprayMist.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, matPath);
        }

        Texture2D importedTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", importedTex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", importedTex);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.88f, 1f, 0.96f, 0.65f));
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
        if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateOrLoadLitMaterial(string path, Color color, float smoothness)
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static void EnsureFolder(string assetPath)
    {
        if (AssetDatabase.IsValidFolder(assetPath)) return;
        string parent = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
        string name = Path.GetFileName(assetPath);
        if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }
}
