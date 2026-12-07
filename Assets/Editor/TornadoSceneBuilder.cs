using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class TornadoSceneBuilder
{
    private const string AtlasPath = "Assets/TornadoAtlas.png";
    private const string ParticleMaterialPath = "Assets/TornadoMaterial.mat";
    private const string GroundMaterialPath = "Assets/TornadoGround.mat";

    [MenuItem("GameObject/Effects/Rebuild Tornado (Single Particle System) %#t", false, 40)]
    private static void RebuildTornado()
    {
        Texture2D atlas = CreateAtlas();
        Material particleMaterial = CreateParticleMaterial(atlas);
        GameObject old = GameObject.Find("Tornado");
        if (old != null)
            Undo.DestroyObjectImmediate(old);

        GameObject tornado = new GameObject("Tornado");
        Undo.RegisterCreatedObjectUndo(tornado, "Create Tornado");
        tornado.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

        ParticleSystem ps = tornado.AddComponent<ParticleSystem>();
        ConfigureParticleSystem(ps, particleMaterial);
        ConfigureCamera();
        ConfigureGround();
        ConfigureLight();

        Selection.activeGameObject = tornado;
        EditorGUIUtility.PingObject(tornado);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("Tornado rebuilt: one Particle System, rising cone, dust atlas, and leaves.", tornado);
    }

    [MenuItem("GameObject/Effects/Orient Tornado Upright (No Rebuild)", false, 41)]
    private static void OrientTornadoUpright()
    {
        GameObject tornado = GameObject.Find("Tornado");
        ParticleSystem ps = tornado != null ? tornado.GetComponent<ParticleSystem>() : null;
        if (ps == null)
        {
            Debug.LogWarning("Tornado Particle System was not found.");
            return;
        }
        var shape = ps.shape;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        EditorUtility.SetDirty(ps);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("Tornado cone rotated upright and scene saved.", tornado);
    }
    [MenuItem("GameObject/Effects/Boost Tornado Visibility (No Rebuild)", false, 42)]
    private static void BoostTornadoVisibility()
    {
        GameObject tornado = GameObject.Find("Tornado");
        ParticleSystem ps = tornado != null ? tornado.GetComponent<ParticleSystem>() : null;
        if (ps == null)
        {
            Debug.LogWarning("Tornado Particle System was not found.");
            return;
        }
        ApplyVisibilityBoost(ps);
        EditorUtility.SetDirty(ps);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("Tornado density and dust contrast increased; scene saved.", tornado);
    }
    [MenuItem("GameObject/Effects/Make Tornado Read As Vortex (No Rebuild)", false, 43)]
    private static void MakeTornadoReadAsVortex()
    {
        GameObject tornado = GameObject.Find("Tornado");
        ParticleSystem ps = tornado != null ? tornado.GetComponent<ParticleSystem>() : null;
        if (ps == null)
        {
            Debug.LogWarning("Tornado Particle System was not found.");
            return;
        }

        Texture2D atlas = CreateAtlas();
        Material material = CreateParticleMaterial(atlas);
        ApplyVortexTuning(ps, material);
        EditorUtility.SetDirty(ps);
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("Tornado spiral tightened; rising funnel and leaf debris saved in the existing Particle System.", tornado);
    }

    [MenuItem("GameObject/Effects/Regenerate Tornado Atlas (No Rebuild)", false, 44)]
    private static void RegenerateTornadoAtlas()
    {
        CreateAtlas();
        AssetDatabase.SaveAssets();
        Debug.Log("Tornado dust and leaf atlas regenerated.");
    }
    private static Texture2D CreateAtlas()
    {
        const int tileSize = 128;
        const int columns = 8;
        var atlas = new Texture2D(tileSize * columns, tileSize, TextureFormat.RGBA32, false, false)
        {
            name = "Tornado Dust and Leaves Atlas",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            anisoLevel = 2
        };
        var pixels = new Color32[tileSize * columns * tileSize];
        for (int tile = 0; tile < columns; tile++)
        {
            for (int y = 0; y < tileSize; y++)
            {
                for (int x = 0; x < tileSize; x++)
                {
                    Color c = tile < 7 ? DustPixel(tile, x, y, tileSize) : LeafPixel(0, x, y, tileSize);
                    pixels[y * (tileSize * columns) + tile * tileSize + x] = (Color32)c;
                }
            }
        }
        atlas.SetPixels32(pixels);
        atlas.Apply(false, false);
        string absolutePath = Path.Combine(Application.dataPath, "TornadoAtlas.png");
        File.WriteAllBytes(absolutePath, atlas.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(atlas);
        AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceUpdate);
        var importer = AssetImporter.GetAtPath(AtlasPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
    }

    private static Color DustPixel(int frame, int x, int y, int size)
    {
        float px = (x + .5f) / size;
        float py = (y + .5f) / size;
        float phase = frame * 1.047f;
        float centerline = .5f + .17f * Mathf.Sin(py * Mathf.PI * 1.55f + phase);
        float taper = Mathf.Sin(Mathf.PI * py);
        float width = (.025f + .075f * taper) * (.9f + .04f * frame);
        float dx = px - centerline;

        float core = Mathf.Exp(-Mathf.Pow(dx / width, 2f) * 2.5f);
        float sideOffset = .07f * Mathf.Sin(py * 7.5f + phase * 1.7f);
        float side = Mathf.Exp(-Mathf.Pow((dx - sideOffset) / (width * .34f), 2f) * 3f);

        float n1 = Mathf.PerlinNoise(px * 8f + phase, py * 5f + phase * .3f);
        float n2 = Mathf.PerlinNoise(px * 18f - phase * .2f, py * 13f + phase);
        float turbulence = Mathf.Lerp(.70f, 1.05f, n1) * Mathf.Lerp(.78f, 1.08f, n2);
        float fade = Mathf.SmoothStep(0f, .09f, py) * (1f - Mathf.SmoothStep(.88f, 1f, py));
        float alpha = Mathf.Clamp01((core * .72f + side * .24f) * turbulence * fade);

        if (alpha <= .008f)
            return Color.clear;
        float shade = Mathf.Lerp(.44f, .78f, n2);
        return new Color(shade, shade * .96f, shade * .87f, alpha);
    }

    private static Color LeafPixel(int leaf, int x, int y, int size)
    {
        float u = (x + .5f) / size - .5f;
        float v = (y + .5f) / size - .5f;
        float angle = leaf == 0 ? -.38f : .45f;
        float longitudinal = -u * Mathf.Sin(angle) + v * Mathf.Cos(angle);
        float lateral = u * Mathf.Cos(angle) + v * Mathf.Sin(angle);
        float t = longitudinal / .68f + .5f;
        if (t <= 0f || t >= 1f)
            return Color.clear;
        float serration = .93f + .07f * Mathf.Cos(t * Mathf.PI * 16f);
        float width = .135f * Mathf.Pow(Mathf.Sin(Mathf.PI * t), .78f) * serration;
        float edge = Mathf.Abs(lateral) - width;
        float alpha = 1f - Mathf.SmoothStep(-.012f, .012f, edge);
        alpha *= Mathf.SmoothStep(0f, .035f, t) * (1f - Mathf.SmoothStep(.965f, 1f, t));
        if (alpha <= .005f)
            return Color.clear;

        Color baseColor = leaf == 0
            ? Color.Lerp(new Color(.22f, .34f, .08f), new Color(.76f, .70f, .18f), t)
            : Color.Lerp(new Color(.42f, .10f, .035f), new Color(.91f, .43f, .07f), t);
        float veinDistance = Mathf.Abs(lateral);
        if (veinDistance < .014f)
            baseColor = Color.Lerp(baseColor, new Color(.88f, .78f, .45f), .8f);
        else
        {
            float veinT = t * 7f;
            float nearest = Mathf.Abs(veinT - Mathf.Round(veinT));
            float sideVein = Mathf.Abs(veinDistance - width * .72f * (1f - nearest * .65f));
            if (sideVein < .009f && nearest < .34f)
                baseColor = Color.Lerp(baseColor, new Color(.9f, .73f, .36f), .48f);
        }
        return new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
    }

    private static Material CreateParticleMaterial(Texture2D atlas)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
            shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null)
            shader = Shader.Find("Particles/Standard Unlit");
        Material material = AssetDatabase.LoadAssetAtPath<Material>(ParticleMaterialPath);
        if (material == null)
        {
            material = new Material(shader) { name = "Tornado Dust and Leaves" };
            AssetDatabase.CreateAsset(material, ParticleMaterialPath);
        }
        else
        {
            material.shader = shader;
        }
        material.SetTexture("_BaseMap", atlas);
        material.SetTexture("_MainTex", atlas);
        material.SetColor("_BaseColor", Color.white);
        material.SetColor("_Color", Color.white);
        if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
        if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
        if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
        if (material.HasProperty("_Cull")) material.SetFloat("_Cull", 0f);
        material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        material.EnableKeyword("_ALPHABLEND_ON");
        material.DisableKeyword("_ALPHATEST_ON");
        material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        material.SetOverrideTag("RenderType", "Transparent");
        material.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void ConfigureParticleSystem(ParticleSystem ps, Material material)
    {
        var main = ps.main;
        main.duration = 7f;
        main.loop = true;
        main.prewarm = false;
        main.playOnAwake = true;
        main.startDelay = 0f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3.65f, 4.55f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.05f, 2.65f);
        main.startSize = new ParticleSystem.MinMaxCurve(.24f, .56f);
        main.startColor = Color.white;
        main.gravityModifier = 0f;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;
        main.maxParticles = 3200;
        main.startRotation3D = true;
        main.startRotationX = new ParticleSystem.MinMaxCurve(-.35f, .35f);
        main.startRotationY = new ParticleSystem.MinMaxCurve(-.35f, .35f);
        main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        ps.useAutoRandomSeed = false;
        ps.randomSeed = 47321;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = new ParticleSystem.MinMaxCurve(145f);
        emission.SetBursts(Array.Empty<ParticleSystem.Burst>());

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 16f;
        shape.radius = .12f;
        shape.length = 9f;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        shape.arc = 360f;
        shape.radiusThickness = 1f;
        
        shape.randomDirectionAmount = .10f;
        shape.sphericalDirectionAmount = 0f;
        shape.alignToDirection = false;

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(-.10f, .10f);
        velocity.y = new ParticleSystem.MinMaxCurve(.08f, .22f);
        velocity.z = new ParticleSystem.MinMaxCurve(-.10f, .10f);
        velocity.orbitalX = new ParticleSystem.MinMaxCurve(0f);
        velocity.orbitalY = new ParticleSystem.MinMaxCurve(1.35f);
        velocity.orbitalZ = new ParticleSystem.MinMaxCurve(0f);
        velocity.radial = new ParticleSystem.MinMaxCurve(-.05f, .12f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.separateAxes = true;
        noise.strengthX = new ParticleSystem.MinMaxCurve(.36f);
        noise.strengthY = new ParticleSystem.MinMaxCurve(.20f);
        noise.strengthZ = new ParticleSystem.MinMaxCurve(.36f);
        noise.frequency = .36f;
        noise.scrollSpeed = .18f;
        noise.damping = true;
        noise.octaveCount = 2;
        noise.quality = ParticleSystemNoiseQuality.High;

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, .35f), new Keyframe(.24f, .92f),
            new Keyframe(.68f, 1.12f), new Keyframe(1f, .55f)));

        var color = ps.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] {
                new GradientColorKey(new Color(.42f,.39f,.35f), 0f),
                new GradientColorKey(new Color(.61f,.58f,.52f), .32f),
                new GradientColorKey(new Color(.72f,.73f,.72f), .78f),
                new GradientColorKey(new Color(.83f,.84f,.83f), 1f)
            },
            new[] {
                new GradientAlphaKey(.08f, 0f), new GradientAlphaKey(.62f, .11f),
                new GradientAlphaKey(.46f, .70f), new GradientAlphaKey(0f, 1f)
            });
        color.color = new ParticleSystem.MinMaxGradient(gradient);

        var rotation = ps.rotationOverLifetime;
        rotation.enabled = true;
        rotation.separateAxes = true;
        rotation.x = new ParticleSystem.MinMaxCurve(-.7f, .7f);
        rotation.y = new ParticleSystem.MinMaxCurve(-.7f, .7f);
        rotation.z = new ParticleSystem.MinMaxCurve(-2.6f, 2.6f);

        var textureSheet = ps.textureSheetAnimation;
        textureSheet.enabled = true;
        textureSheet.mode = ParticleSystemAnimationMode.Grid;
        textureSheet.numTilesX = 8;
        textureSheet.numTilesY = 1;
        textureSheet.animation = ParticleSystemAnimationType.WholeSheet;
        textureSheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
        textureSheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 7f);
        textureSheet.cycleCount = 1;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.alignment = ParticleSystemRenderSpace.View;
        renderer.sortMode = ParticleSystemSortMode.Distance;
        renderer.maxParticleSize = .6f;
        renderer.minParticleSize = .01f;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.sharedMaterial = material;
        ApplyVortexTuning(ps, material);
    }

    private static void ApplyVortexTuning(ParticleSystem ps, Material material)
    {
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(3.55f, 4.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.35f, 2.9f);
        main.startSize = new ParticleSystem.MinMaxCurve(.38f, .68f);
        main.maxParticles = 1800;
        main.startRotation3D = true;
        main.startRotationX = new ParticleSystem.MinMaxCurve(-.18f, .18f);
        main.startRotationY = new ParticleSystem.MinMaxCurve(-.18f, .18f);
        main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = new ParticleSystem.MinMaxCurve(105f);
        emission.SetBursts(Array.Empty<ParticleSystem.Burst>());

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 16f;
        shape.radius = .11f;
        shape.length = 9f;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        shape.arc = 360f;
        shape.radiusThickness = .08f;
        shape.randomDirectionAmount = .025f;
        shape.sphericalDirectionAmount = 0f;
        shape.alignToDirection = false;

        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(-.05f, .05f);
        velocity.y = new ParticleSystem.MinMaxCurve(.04f, .14f);
        velocity.z = new ParticleSystem.MinMaxCurve(-.05f, .05f);
        velocity.orbitalX = new ParticleSystem.MinMaxCurve(0f);
        velocity.orbitalY = new ParticleSystem.MinMaxCurve(4.8f);
        velocity.orbitalZ = new ParticleSystem.MinMaxCurve(0f);
        velocity.radial = new ParticleSystem.MinMaxCurve(.04f, .20f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.separateAxes = true;
        noise.strengthX = new ParticleSystem.MinMaxCurve(.12f);
        noise.strengthY = new ParticleSystem.MinMaxCurve(.08f);
        noise.strengthZ = new ParticleSystem.MinMaxCurve(.12f);
        noise.frequency = .48f;
        noise.scrollSpeed = .22f;
        noise.damping = true;
        noise.octaveCount = 2;
        noise.quality = ParticleSystemNoiseQuality.High;

        var color = ps.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] {
                new GradientColorKey(new Color(.40f,.31f,.22f), 0f),
                new GradientColorKey(new Color(.64f,.52f,.37f), .27f),
                new GradientColorKey(new Color(.79f,.75f,.66f), .78f),
                new GradientColorKey(new Color(.83f,.83f,.78f), 1f)
            },
            new[] {
                new GradientAlphaKey(.10f, 0f),
                new GradientAlphaKey(.58f, .12f),
                new GradientAlphaKey(.40f, .72f),
                new GradientAlphaKey(0f, 1f)
            });
        color.color = new ParticleSystem.MinMaxGradient(gradient);

        var rotation = ps.rotationOverLifetime;
        rotation.enabled = true;
        rotation.separateAxes = true;
        rotation.x = new ParticleSystem.MinMaxCurve(-.45f, .45f);
        rotation.y = new ParticleSystem.MinMaxCurve(-.45f, .45f);
        rotation.z = new ParticleSystem.MinMaxCurve(-3.8f, 3.8f);

        var textureSheet = ps.textureSheetAnimation;
        textureSheet.enabled = true;
        textureSheet.mode = ParticleSystemAnimationMode.Grid;
        textureSheet.numTilesX = 8;
        textureSheet.numTilesY = 1;
        textureSheet.animation = ParticleSystemAnimationType.WholeSheet;
        textureSheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
        textureSheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 7f);
        textureSheet.cycleCount = 1;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        if (renderer != null)
        {
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.alignment = ParticleSystemRenderSpace.View;
            renderer.sortMode = ParticleSystemSortMode.Distance;
            renderer.maxParticleSize = 1.1f;
            renderer.minParticleSize = .01f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.sharedMaterial = material;
        }
    }

    private static void ApplyVisibilityBoost(ParticleSystem ps)
    {
        var main = ps.main;
        main.startSize = new ParticleSystem.MinMaxCurve(.30f, .66f);

        var emission = ps.emission;
        emission.rateOverTime = new ParticleSystem.MinMaxCurve(210f);

        var color = ps.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] {
                new GradientColorKey(new Color(.78f, .68f, .54f), 0f),
                new GradientColorKey(new Color(.91f, .84f, .72f), .28f),
                new GradientColorKey(new Color(.91f, .92f, .90f), .76f),
                new GradientColorKey(new Color(.96f, .95f, .91f), 1f)
            },
            new[] {
                new GradientAlphaKey(.18f, 0f),
                new GradientAlphaKey(.82f, .12f),
                new GradientAlphaKey(.70f, .70f),
                new GradientAlphaKey(0f, 1f)
            });
        color.color = new ParticleSystem.MinMaxGradient(gradient);

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        if (renderer != null)
            renderer.maxParticleSize = .9f;
    }
    private static void ConfigureCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject cameraObject = GameObject.Find("Main Camera");
            if (cameraObject != null) cam = cameraObject.GetComponent<Camera>();
        }
        if (cam == null) return;
        Vector3 target = new Vector3(0f, 4.65f, 0f);
        cam.transform.position = new Vector3(0f, 5.15f, -21f);
        cam.transform.rotation = Quaternion.LookRotation(target - cam.transform.position, Vector3.up);
        cam.fieldOfView = 43f;
        cam.nearClipPlane = .1f;
        cam.farClipPlane = 180f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.14f, .18f, .21f, 1f);
        cam.allowHDR = true;
    }

    private static void ConfigureGround()
    {
        GameObject ground = GameObject.Find("Tornado Ground");
        if (ground == null)
        {
            ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            Undo.RegisterCreatedObjectUndo(ground, "Create Tornado Ground");
            ground.name = "Tornado Ground";
        }
        ground.transform.position = new Vector3(0f, -.10f, 0f);
        ground.transform.localScale = new Vector3(8f, 1f, 8f);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(GroundMaterialPath);
        if (mat == null)
        {
            mat = new Material(shader) { name = "Tornado Ground" };
            AssetDatabase.CreateAsset(mat, GroundMaterialPath);
        }
        else mat.shader = shader;
        Color groundColor = new Color(.19f, .205f, .19f, 1f);
        mat.SetColor("_BaseColor", groundColor);
        mat.SetColor("_Color", groundColor);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", .18f);
        EditorUtility.SetDirty(mat);
        Renderer groundRenderer = ground.GetComponent<Renderer>();
        if (groundRenderer != null)
        {
            groundRenderer.sharedMaterial = mat;
            groundRenderer.shadowCastingMode = ShadowCastingMode.On;
            groundRenderer.receiveShadows = true;
        }
    }

    private static void ConfigureLight()
    {
        Light light = GameObject.Find("Directional Light")?.GetComponent<Light>();
        if (light == null) return;
        light.transform.rotation = Quaternion.Euler(38f, -32f, 0f);
        light.color = new Color(1f, .91f, .79f, 1f);
        light.intensity = 1.15f;
    }
}



