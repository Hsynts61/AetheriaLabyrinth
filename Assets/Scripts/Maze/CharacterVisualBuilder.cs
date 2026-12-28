using UnityEngine;
using Aetheria.Core;
using Aetheria.Enemies;
using Aetheria.Player;

namespace Aetheria.Maze
{
    /// <summary>
    /// Konsept sanat paletlerine ve silüetlerine sadık kalarak Lira ve 3 Gölge Bekçisi'nin
    /// çok parçalı stilize 3D karakter modellerini oluşturan görsel fabrika.
    /// İleride Blender'dan kendi FBX modellerinizi getirdiğinizde yalnızca VisualRoot altını değiştirmeniz yeterlidir.
    /// </summary>
    public static class CharacterVisualBuilder
    {
        public static Material CreateStylizedMaterial(Color baseColor, float metallic = 0.05f, float smoothness = 0.35f, Color? emission = null, float emissionIntensity = 1.6f)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");

            Material mat = new Material(shader);
            mat.color = baseColor;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                Color hdrEmission = emission.Value * emissionIntensity;
                mat.SetColor("_EmissionColor", hdrEmission);
            }

            return mat;
        }

        private static GameObject AddPart(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat, Vector3? localEuler = null)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPos;
            part.transform.localScale = localScale;
            if (localEuler.HasValue) part.transform.localEulerAngles = localEuler.Value;

            Collider col = part.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);

            Renderer r = part.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
            return part;
        }

        /// <summary>
        /// Lira, Fener Muhafızı: Kobalt mavisi kapüşonlu pelerin, antik altın nakış şeritleri,
        /// turkuaz iksir kesesi ve sağ elinde sıcak kehribar ışıklı ruh feneri.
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

            // Konsept Sanat Renk Paleti
            Material cobaltCloak = CreateStylizedMaterial(new Color(0.16f, 0.29f, 0.52f), 0.05f, 0.3f);
            Material antiqueGold = CreateStylizedMaterial(new Color(0.76f, 0.62f, 0.28f), 0.65f, 0.72f);
            Material darkSlate = CreateStylizedMaterial(new Color(0.17f, 0.19f, 0.23f), 0.1f, 0.3f);
            Material leather = CreateStylizedMaterial(new Color(0.32f, 0.20f, 0.13f), 0.1f, 0.35f);
            Material skin = CreateStylizedMaterial(new Color(0.92f, 0.78f, 0.66f), 0f, 0.25f);
            Material amberGlow = CreateStylizedMaterial(new Color(1f, 0.78f, 0.28f), 0f, 0.8f, new Color(1f, 0.68f, 0.18f), 2.4f);
            Material cyanVial = CreateStylizedMaterial(new Color(0.20f, 0.88f, 0.95f), 0.2f, 0.9f, new Color(0.15f, 0.82f, 0.95f), 1.7f);

            // Gövde & Kobalt Pelerin
            AddPart(PrimitiveType.Cylinder, "CloakBody", visual.transform, new Vector3(0f, 0.62f, 0f), new Vector3(0.62f, 0.55f, 0.56f), cobaltCloak);
            AddPart(PrimitiveType.Cube, "CloakCapeBack", visual.transform, new Vector3(0f, 0.56f, -0.22f), new Vector3(0.60f, 0.85f, 0.14f), cobaltCloak, new Vector3(14f, 0f, 0f));
            // Altın omuz şeridi ve kemer
            AddPart(PrimitiveType.Cylinder, "GoldTrimShoulder", visual.transform, new Vector3(0f, 1.04f, 0f), new Vector3(0.66f, 0.06f, 0.58f), antiqueGold);
            AddPart(PrimitiveType.Cylinder, "LeatherBelt", visual.transform, new Vector3(0f, 0.68f, 0f), new Vector3(0.64f, 0.07f, 0.58f), leather);
            AddPart(PrimitiveType.Cube, "BeltBuckle", visual.transform, new Vector3(0f, 0.68f, 0.30f), new Vector3(0.14f, 0.12f, 0.05f), antiqueGold);

            // Kafa & Kapüşon
            AddPart(PrimitiveType.Sphere, "Head", visual.transform, new Vector3(0f, 1.32f, 0.04f), new Vector3(0.36f, 0.38f, 0.36f), skin);
            AddPart(PrimitiveType.Sphere, "Hood", visual.transform, new Vector3(0f, 1.38f, -0.04f), new Vector3(0.48f, 0.46f, 0.48f), cobaltCloak);
            AddPart(PrimitiveType.Sphere, "EyeLeft", visual.transform, new Vector3(-0.08f, 1.33f, 0.20f), new Vector3(0.05f, 0.05f, 0.05f), amberGlow);
            AddPart(PrimitiveType.Sphere, "EyeRight", visual.transform, new Vector3(0.08f, 1.33f, 0.20f), new Vector3(0.05f, 0.05f, 0.05f), amberGlow);

            // Çizmeler
            AddPart(PrimitiveType.Capsule, "BootLeft", visual.transform, new Vector3(-0.14f, 0.18f, 0f), new Vector3(0.18f, 0.22f, 0.22f), leather);
            AddPart(PrimitiveType.Capsule, "BootRight", visual.transform, new Vector3(0.14f, 0.18f, 0f), new Vector3(0.18f, 0.22f, 0.22f), leather);

            // Turkuaz Kristal İksir Kesesi (Sol kalçada)
            AddPart(PrimitiveType.Cube, "Satchel", visual.transform, new Vector3(-0.34f, 0.60f, 0.06f), new Vector3(0.14f, 0.22f, 0.24f), leather);
            AddPart(PrimitiveType.Capsule, "CyanVial_1", visual.transform, new Vector3(-0.39f, 0.66f, 0.10f), new Vector3(0.06f, 0.10f, 0.06f), cyanVial);
            AddPart(PrimitiveType.Capsule, "CyanVial_2", visual.transform, new Vector3(-0.39f, 0.66f, 0.01f), new Vector3(0.06f, 0.10f, 0.06f), cyanVial);

            // Sağ Elde Ruh Feneri (Öne uzatılmış)
            GameObject lanternHolder = new GameObject("SpiritLantern");
            lanternHolder.transform.SetParent(visual.transform, false);
            lanternHolder.transform.localPosition = new Vector3(0.44f, 0.92f, 0.34f);

            AddPart(PrimitiveType.Cylinder, "LanternCapTop", lanternHolder.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.18f, 0.05f, 0.18f), darkSlate);
            AddPart(PrimitiveType.Cylinder, "LanternCapBottom", lanternHolder.transform, new Vector3(0f, -0.18f, 0f), new Vector3(0.18f, 0.04f, 0.18f), darkSlate);
            AddPart(PrimitiveType.Cube, "LanternCore", lanternHolder.transform, Vector3.zero, new Vector3(0.16f, 0.28f, 0.16f), amberGlow);

            GameObject lightObj = new GameObject("LanternPointLight");
            lightObj.transform.SetParent(lanternHolder.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.2f, 0.1f);
            Light pointLight = lightObj.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(1f, 0.76f, 0.36f);
            pointLight.range = 10.5f;
            pointLight.intensity = 3.2f;
            controller.lanternLight = pointLight;

            return controller;
        }

        /// <summary>
        /// Bölüm temasına göre 3 farklı Gölge Bekçisi modelini (AshWisp, ThornStalker, VoidArbiter) inşa eder.
        /// </summary>
        public static EnemyAI BuildEnemy(EnemyArchetype archetype, Vector3 spawnPosition, Transform parent, LevelDataSO levelData)
        {
            GameObject root = new GameObject($"Enemy_{archetype}");
            root.transform.SetParent(parent, false);
            root.transform.position = spawnPosition;

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.radius = archetype == EnemyArchetype.ThornStalker ? 0.52f : 0.40f;
            col.height = 1.8f;

            EnemyAI ai = root.AddComponent<EnemyAI>();
            ai.Configure(archetype, levelData.enemyPatrolSpeed, levelData.enemyChaseSpeed, levelData.enemyDetectionRange);

            GameObject visual = new GameObject("VisualRoot");
            visual.transform.SetParent(root.transform, false);
            ai.visualRoot = visual.transform;

            if (archetype == EnemyArchetype.AshWisp)
            {
                BuildAshWispVisual(visual.transform);
            }
            else if (archetype == EnemyArchetype.ThornStalker)
            {
                BuildThornStalkerVisual(visual.transform);
            }
            else
            {
                ai.rotatingHalo = BuildVoidArbiterVisual(visual.transform);
            }

            return ai;
        }

        private static void BuildAshWispVisual(Transform parent)
        {
            Material charcoal = CreateStylizedMaterial(new Color(0.14f, 0.14f, 0.17f), 0.05f, 0.2f);
            Material porcelain = CreateStylizedMaterial(new Color(0.92f, 0.91f, 0.88f), 0.1f, 0.65f);
            Material violetEye = CreateStylizedMaterial(new Color(0.72f, 0.25f, 1f), 0f, 0.9f, new Color(0.72f, 0.22f, 1f), 2.8f);

            // Süzülen yırtık pelerin gövdesi
            AddPart(PrimitiveType.Cylinder, "TatteredBody", parent, new Vector3(0f, 0.85f, 0f), new Vector3(0.55f, 0.58f, 0.50f), charcoal);
            AddPart(PrimitiveType.Sphere, "Hood", parent, new Vector3(0f, 1.48f, -0.02f), new Vector3(0.50f, 0.52f, 0.50f), charcoal);
            // Beyaz porselen maske + parlayan mor gözler
            AddPart(PrimitiveType.Sphere, "PorcelainMask", parent, new Vector3(0f, 1.46f, 0.18f), new Vector3(0.32f, 0.38f, 0.18f), porcelain);
            AddPart(PrimitiveType.Sphere, "EyeL", parent, new Vector3(-0.08f, 1.49f, 0.26f), new Vector3(0.08f, 0.06f, 0.06f), violetEye);
            AddPart(PrimitiveType.Sphere, "EyeR", parent, new Vector3(0.08f, 1.49f, 0.26f), new Vector3(0.08f, 0.06f, 0.06f), violetEye);

            GameObject glowObj = new GameObject("WispLight");
            glowObj.transform.SetParent(parent, false);
            glowObj.transform.localPosition = new Vector3(0f, 1.45f, 0.35f);
            Light l = glowObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.70f, 0.25f, 1f);
            l.range = 4.2f;
            l.intensity = 1.6f;
        }

        private static void BuildThornStalkerVisual(Transform parent)
        {
            Material ancientStone = CreateStylizedMaterial(new Color(0.36f, 0.38f, 0.37f), 0.1f, 0.25f);
            Material emeraldMoss = CreateStylizedMaterial(new Color(0.24f, 0.52f, 0.22f), 0f, 0.2f);
            Material cyanRune = CreateStylizedMaterial(new Color(0.15f, 0.92f, 1f), 0.1f, 0.9f, new Color(0.12f, 0.90f, 1f), 2.5f);

            // Ağır taş gövde + yosunlu omuzlar
            AddPart(PrimitiveType.Cube, "Torso", parent, new Vector3(0f, 0.95f, 0f), new Vector3(0.95f, 0.85f, 0.72f), ancientStone);
            AddPart(PrimitiveType.Cube, "RuneCore", parent, new Vector3(0f, 0.98f, 0.34f), new Vector3(0.28f, 0.42f, 0.10f), cyanRune);
            AddPart(PrimitiveType.Cube, "MossShoulderL", parent, new Vector3(-0.46f, 1.38f, 0f), new Vector3(0.36f, 0.22f, 0.52f), emeraldMoss);
            AddPart(PrimitiveType.Cube, "MossShoulderR", parent, new Vector3(0.46f, 1.38f, 0f), new Vector3(0.36f, 0.22f, 0.52f), emeraldMoss);
            // Taş kafa + parlayan cyan gözler
            AddPart(PrimitiveType.Cube, "StoneHead", parent, new Vector3(0f, 1.52f, 0.08f), new Vector3(0.42f, 0.38f, 0.40f), ancientStone);
            AddPart(PrimitiveType.Cube, "GolemEyes", parent, new Vector3(0f, 1.55f, 0.28f), new Vector3(0.26f, 0.07f, 0.05f), cyanRune);
            // İri taş kollar & bacaklar
            AddPart(PrimitiveType.Cube, "ArmL", parent, new Vector3(-0.62f, 0.82f, 0.08f), new Vector3(0.28f, 0.75f, 0.32f), ancientStone);
            AddPart(PrimitiveType.Cube, "ArmR", parent, new Vector3(0.62f, 0.82f, 0.08f), new Vector3(0.28f, 0.75f, 0.32f), ancientStone);
            AddPart(PrimitiveType.Cube, "LegL", parent, new Vector3(-0.24f, 0.30f, 0f), new Vector3(0.30f, 0.56f, 0.34f), ancientStone);
            AddPart(PrimitiveType.Cube, "LegR", parent, new Vector3(0.24f, 0.30f, 0f), new Vector3(0.30f, 0.56f, 0.34f), ancientStone);

            GameObject glowObj = new GameObject("RuneLight");
            glowObj.transform.SetParent(parent, false);
            glowObj.transform.localPosition = new Vector3(0f, 1.0f, 0.5f);
            Light l = glowObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.15f, 0.92f, 1f);
            l.range = 4.6f;
            l.intensity = 1.8f;
        }

        private static Transform BuildVoidArbiterVisual(Transform parent)
        {
            Material obsidian = CreateStylizedMaterial(new Color(0.08f, 0.07f, 0.11f), 0.35f, 0.55f);
            Material moltenGold = CreateStylizedMaterial(new Color(0.95f, 0.74f, 0.22f), 0.85f, 0.85f, new Color(0.85f, 0.58f, 0.10f), 1.1f);
            Material crimsonCore = CreateStylizedMaterial(new Color(0.95f, 0.14f, 0.32f), 0.1f, 0.9f, new Color(0.95f, 0.12f, 0.35f), 3.0f);

            // Uzun süzülen asil zırhlı cübbe
            AddPart(PrimitiveType.Cylinder, "RobeBody", parent, new Vector3(0f, 1.05f, 0f), new Vector3(0.62f, 0.82f, 0.52f), obsidian);
            AddPart(PrimitiveType.Cube, "GoldPauldronL", parent, new Vector3(-0.46f, 1.56f, 0f), new Vector3(0.38f, 0.16f, 0.44f), moltenGold, new Vector3(0f, 0f, 18f));
            AddPart(PrimitiveType.Cube, "GoldPauldronR", parent, new Vector3(0.46f, 1.56f, 0f), new Vector3(0.38f, 0.16f, 0.44f), moltenGold, new Vector3(0f, 0f, -18f));
            AddPart(PrimitiveType.Sphere, "AstralCore", parent, new Vector3(0f, 1.38f, 0.26f), new Vector3(0.24f, 0.28f, 0.16f), crimsonCore);
            AddPart(PrimitiveType.Sphere, "DarkHood", parent, new Vector3(0f, 1.82f, 0f), new Vector3(0.42f, 0.48f, 0.44f), obsidian);

            // Başının üstünde dönen kırık altın hale
            GameObject haloRoot = new GameObject("FracturedGoldHalo");
            haloRoot.transform.SetParent(parent, false);
            haloRoot.transform.localPosition = new Vector3(0f, 2.24f, 0f);

            int segments = 6;
            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                Vector3 segPos = new Vector3(Mathf.Cos(angle) * 0.42f, 0f, Mathf.Sin(angle) * 0.42f);
                AddPart(PrimitiveType.Cube, $"HaloSeg_{i}", haloRoot.transform, segPos, new Vector3(0.22f, 0.06f, 0.08f), moltenGold, new Vector3(0f, -angle * Mathf.Rad2Deg, 0f));
            }

            GameObject glowObj = new GameObject("ArbiterLight");
            glowObj.transform.SetParent(parent, false);
            glowObj.transform.localPosition = new Vector3(0f, 1.5f, 0.4f);
            Light l = glowObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(0.95f, 0.18f, 0.42f);
            l.range = 5.8f;
            l.intensity = 2.3f;

            return haloRoot.transform;
        }
    }
}
