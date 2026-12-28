using UnityEngine;
using Aetheria.Core;
using Aetheria.Enemies;
using Aetheria.Player;

namespace Aetheria.Maze
{
    /// <summary>
    /// El çizimi konsept sanat karakterlerini (Assets/Resources/Art/Characters/*.png) HD-2D billboard
    /// olarak 3D labirentin içine yerleştirir; zemin gölgesi ve gerçek zamanlı fener/rün ışıklarıyla birleştirir.
    /// Ayrıca el çizimi biyom dokularını (Assets/Resources/Art/Biomes/*.png) 3D duvar ve zeminlere uygular.
    /// </summary>
    public static class CharacterVisualBuilder
    {
        public static Material CreateStylizedMaterial(Color baseColor, float metallic = 0.05f, float smoothness = 0.35f, Color? emission = null, float emissionIntensity = 1.6f)
        {
            return CreateTexturedMaterial(null, baseColor, metallic, smoothness, emission, emissionIntensity);
        }

        public static Material CreateTexturedMaterial(Texture2D texture, Color tint, float metallic = 0.05f, float smoothness = 0.25f, Color? emission = null, float emissionIntensity = 1.6f)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            Material mat = new Material(shader);
            mat.color = tint;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

            if (texture != null)
            {
                texture.wrapMode = TextureWrapMode.Repeat;
                mat.mainTexture = texture;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
            }

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value * emissionIntensity);
            }

            return mat;
        }

        public static Material CreateSpriteBillboardMaterial(Texture2D texture)
        {
            // Sprites/Default hem Built-in RP hem URP (Unity 6) içinde şeffaf PNG'leri kusursuz gösterir.
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");

            Material mat = new Material(shader);
            mat.color = Color.white;
            if (texture != null)
            {
                texture.wrapMode = TextureWrapMode.Clamp;
                mat.mainTexture = texture;
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texture);
            }
            return mat;
        }

        private static SpriteBillboard AttachHandPaintedBillboard(
            Transform visualRoot,
            string resourcePath,
            float width,
            float height,
            bool isFloating,
            Color shadowTint)
        {
            Texture2D tex = Resources.Load<Texture2D>(resourcePath);

            // Yumuşak zemin temas gölgesi (karakteri 3D zemine oturtur)
            GameObject shadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            shadow.name = "GroundShadow";
            shadow.transform.SetParent(visualRoot, false);
            shadow.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            shadow.transform.localScale = new Vector3(width * 0.52f, 0.01f, width * 0.36f);
            Object.Destroy(shadow.GetComponent<Collider>());
            shadow.GetComponent<Renderer>().sharedMaterial = CreateStylizedMaterial(shadowTint, 0f, 0.1f);

            // HD-2D El Çizimi Karakter Quad'ı
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "CharacterArtwork";
            quad.transform.SetParent(visualRoot, false);
            quad.transform.localPosition = new Vector3(0f, height * 0.48f, 0f);
            quad.transform.localScale = new Vector3(width, height, 1f);
            Object.Destroy(quad.GetComponent<Collider>());

            Renderer r = quad.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sharedMaterial = CreateSpriteBillboardMaterial(tex);

            SpriteBillboard billboard = quad.AddComponent<SpriteBillboard>();
            billboard.baseWidth = width;
            billboard.baseHeight = height;
            billboard.isFloating = isFloating;
            return billboard;
        }

        /// <summary>
        /// Lira, Fener Muhafızı — El çizimi HD-2D karakter + sıcak kehribar ruh feneri ışığı.
        /// </summary>
        public static PlayerController BuildHeroLira(Vector3 spawnPosition, Transform parent)
        {
            GameObject root = new GameObject("Hero_Lira");
            root.transform.SetParent(parent, false);
            root.transform.position = spawnPosition;

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.85f, 0f);
            col.radius = 0.38f;
            col.height = 1.7f;

            PlayerController controller = root.AddComponent<PlayerController>();

            GameObject visual = new GameObject("VisualRoot");
            visual.transform.SetParent(root.transform, false);
            controller.visualRoot = visual.transform;

            SpriteBillboard bb = AttachHandPaintedBillboard(
                visual.transform,
                "Art/Characters/Lira",
                2.15f,
                2.15f,
                isFloating: false,
                shadowTint: new Color(0.03f, 0.05f, 0.08f, 0.75f)
            );
            controller.spriteBillboard = bb;

            // Lira'nın gerçek zamanlı sıcak kehribar fener ışığı
            GameObject lightObj = new GameObject("LanternPointLight");
            lightObj.transform.SetParent(root.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 1.35f, 0.25f);
            Light pointLight = lightObj.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(1f, 0.78f, 0.38f);
            pointLight.range = 12.0f;
            pointLight.intensity = 3.8f;
            controller.lanternLight = pointLight;

            return controller;
        }

        /// <summary>
        /// 3 Gölge Bekçisi (AshWisp, ThornStalker, VoidArbiter) — El çizimi HD-2D karakter + özel renkli ışık.
        /// </summary>
        public static EnemyAI BuildEnemy(EnemyArchetype archetype, Vector3 spawnPosition, Transform parent, LevelDataSO levelData)
        {
            GameObject root = new GameObject($"Enemy_{archetype}");
            root.transform.SetParent(parent, false);
            root.transform.position = spawnPosition;

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.radius = archetype == EnemyArchetype.ThornStalker ? 0.50f : 0.40f;
            col.height = 1.8f;

            EnemyAI ai = root.AddComponent<EnemyAI>();
            ai.Configure(archetype, levelData.enemyPatrolSpeed, levelData.enemyChaseSpeed, levelData.enemyDetectionRange);

            GameObject visual = new GameObject("VisualRoot");
            visual.transform.SetParent(root.transform, false);
            ai.visualRoot = visual.transform;

            string artPath;
            float size;
            bool floating;
            Color glowColor;
            float glowRange;

            if (archetype == EnemyArchetype.AshWisp)
            {
                artPath = "Art/Characters/AshWisp";
                size = 2.15f;
                floating = true;
                glowColor = new Color(0.72f, 0.28f, 1f);
                glowRange = 5.0f;
            }
            else if (archetype == EnemyArchetype.ThornStalker)
            {
                artPath = "Art/Characters/ThornStalker";
                size = 2.45f;
                floating = false;
                glowColor = new Color(0.16f, 0.92f, 1f);
                glowRange = 5.5f;
            }
            else
            {
                artPath = "Art/Characters/VoidArbiter";
                size = 2.65f;
                floating = true;
                glowColor = new Color(0.96f, 0.22f, 0.42f);
                glowRange = 6.5f;
            }

            SpriteBillboard bb = AttachHandPaintedBillboard(
                visual.transform,
                artPath,
                size,
                size,
                isFloating: floating,
                shadowTint: new Color(0.04f, 0.03f, 0.07f, 0.78f)
            );
            ai.spriteBillboard = bb;

            GameObject lightObj = new GameObject("EnemyGlowLight");
            lightObj.transform.SetParent(root.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 1.35f, 0.2f);
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = glowColor;
            l.range = glowRange;
            l.intensity = 2.2f;

            return ai;
        }
    }
}
