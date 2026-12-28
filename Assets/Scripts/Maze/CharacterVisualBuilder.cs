using System.Collections.Generic;
using UnityEngine;
using Aetheria.Core;
using Aetheria.Enemies;
using Aetheria.Player;

namespace Aetheria.Maze
{
    /// <summary>
    /// Gerçek 3D .obj karakter ve mimari modellerini (Assets/Resources/Models/) yükler,
    /// alt parçalara (sub-mesh) konsept sanat paletine birebir uyan parlayan PBR/URP materyalleri
    /// ve el çizimi biyom dokularını giydirir.
    /// </summary>
    public static class CharacterVisualBuilder
    {
        private static Dictionary<string, Material> cachedPartMaterials;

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

        private static Dictionary<string, Material> GetPartMaterialPalette()
        {
            if (cachedPartMaterials != null) return cachedPartMaterials;

            cachedPartMaterials = new Dictionary<string, Material>
            {
                // Lira
                { "CobaltCloak",   CreateStylizedMaterial(new Color(0.15f, 0.28f, 0.54f), 0.05f, 0.32f) },
                { "AntiqueGold",   CreateStylizedMaterial(new Color(0.84f, 0.67f, 0.26f), 0.78f, 0.78f) },
                { "DarkLeather",   CreateStylizedMaterial(new Color(0.25f, 0.16f, 0.11f), 0.08f, 0.35f) },
                { "DarkSlate",     CreateStylizedMaterial(new Color(0.15f, 0.17f, 0.22f), 0.35f, 0.45f) },
                { "Skin",          CreateStylizedMaterial(new Color(0.92f, 0.77f, 0.65f), 0.0f,  0.25f) },
                { "DarkHair",      CreateStylizedMaterial(new Color(0.11f, 0.10f, 0.14f), 0.10f, 0.45f) },
                { "AmberFlame",    CreateStylizedMaterial(new Color(1.00f, 0.80f, 0.28f), 0.05f, 0.85f, new Color(1.00f, 0.70f, 0.18f), 2.8f) },
                { "CyanVial",      CreateStylizedMaterial(new Color(0.20f, 0.88f, 0.96f), 0.15f, 0.90f, new Color(0.15f, 0.82f, 0.96f), 2.2f) },

                // Ash Wisp
                { "CharcoalCloak", CreateStylizedMaterial(new Color(0.13f, 0.13f, 0.17f), 0.05f, 0.25f) },
                { "PorcelainMask", CreateStylizedMaterial(new Color(0.94f, 0.93f, 0.90f), 0.12f, 0.75f) },
                { "VioletGlow",    CreateStylizedMaterial(new Color(0.76f, 0.28f, 1.00f), 0.05f, 0.90f, new Color(0.78f, 0.24f, 1.00f), 3.0f) },

                // Thorn Stalker
                { "AncientStone",  CreateStylizedMaterial(new Color(0.36f, 0.38f, 0.37f), 0.08f, 0.22f) },
                { "EmeraldMoss",   CreateStylizedMaterial(new Color(0.24f, 0.56f, 0.22f), 0.02f, 0.18f) },
                { "ThornyVine",    CreateStylizedMaterial(new Color(0.28f, 0.20f, 0.12f), 0.05f, 0.25f) },
                { "CyanRune",      CreateStylizedMaterial(new Color(0.16f, 0.92f, 1.00f), 0.10f, 0.90f, new Color(0.14f, 0.88f, 1.00f), 2.8f) },

                // Void Arbiter
                { "ObsidianArmor", CreateStylizedMaterial(new Color(0.08f, 0.07f, 0.12f), 0.45f, 0.62f) },
                { "MoltenGold",    CreateStylizedMaterial(new Color(0.94f, 0.74f, 0.22f), 0.88f, 0.86f, new Color(0.85f, 0.56f, 0.10f), 1.2f) },
                { "CrimsonCore",   CreateStylizedMaterial(new Color(0.98f, 0.14f, 0.32f), 0.10f, 0.90f, new Color(1.00f, 0.12f, 0.35f), 3.2f) },

                // 3D Props
                { "StoneBase",     CreateStylizedMaterial(new Color(0.34f, 0.35f, 0.38f), 0.08f, 0.25f) },
                { "FlameGlow",     CreateStylizedMaterial(new Color(1.00f, 0.75f, 0.25f), 0.05f, 0.85f, new Color(1.00f, 0.65f, 0.15f), 2.6f) },
                { "CrystalGlow",   CreateStylizedMaterial(new Color(0.24f, 0.88f, 1.00f), 0.15f, 0.92f, new Color(0.18f, 0.82f, 1.00f), 2.4f) },
                { "RuneGold",      CreateStylizedMaterial(new Color(1.00f, 0.82f, 0.24f), 0.85f, 0.88f, new Color(0.95f, 0.72f, 0.15f), 1.9f) },
                { "AetherCyan",    CreateStylizedMaterial(new Color(0.20f, 0.92f, 1.00f), 0.20f, 0.92f, new Color(0.15f, 0.86f, 1.00f), 2.3f) },
                { "PortalStone",   CreateStylizedMaterial(new Color(0.24f, 0.22f, 0.30f), 0.12f, 0.32f) },
                { "PortalGold",    CreateStylizedMaterial(new Color(0.94f, 0.76f, 0.26f), 0.86f, 0.85f, new Color(0.75f, 0.54f, 0.12f), 1.0f) },
                { "PortalEnergy",  CreateStylizedMaterial(new Color(0.98f, 0.78f, 0.30f), 0.10f, 0.90f, new Color(0.98f, 0.72f, 0.24f), 2.8f) }
            };

            return cachedPartMaterials;
        }

        public static void ApplyPaletteMaterials(GameObject modelRoot, Material overridePrimary = null, Material overrideSecondary = null)
        {
            if (modelRoot == null) return;
            Dictionary<string, Material> palette = GetPartMaterialPalette();

            Renderer[] renderers = modelRoot.GetComponentsInChildren<Renderer>(true);
            foreach (Renderer r in renderers)
            {
                string objName = r.gameObject.name;
                Material[] mats = r.sharedMaterials;
                bool changed = false;

                for (int i = 0; i < mats.Length; i++)
                {
                    string matName = mats[i] != null ? mats[i].name : "";
                    if (overridePrimary != null && (objName.Contains("WallBody") || matName.Contains("WallBody")))
                    {
                        mats[i] = overridePrimary;
                        changed = true;
                        continue;
                    }
                    if (overrideSecondary != null && (objName.Contains("WallCap") || matName.Contains("WallCap")))
                    {
                        mats[i] = overrideSecondary;
                        changed = true;
                        continue;
                    }

                    foreach (KeyValuePair<string, Material> kvp in palette)
                    {
                        if (objName.Contains(kvp.Key) || matName.Contains(kvp.Key))
                        {
                            mats[i] = kvp.Value;
                            changed = true;
                            break;
                        }
                    }
                }

                if (changed) r.sharedMaterials = mats;
            }
        }

        public static GameObject Instantiate3DModel(string resourcePath, Transform parent, Vector3 localPos, Vector3 localScale, Material overridePrimary = null, Material overrideSecondary = null)
        {
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null) return null;

            GameObject instance = Object.Instantiate(prefab, parent);
            instance.name = prefab.name;
            instance.transform.localPosition = localPos;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = localScale;

            // Alt parçalarda varsa gereksiz collider'ları temizle
            foreach (Collider c in instance.GetComponentsInChildren<Collider>(true))
            {
                Object.Destroy(c);
            }

            ApplyPaletteMaterials(instance, overridePrimary, overrideSecondary);
            return instance;
        }

        /// <summary>
        /// Lira, Fener Muhafızı — Gerçek 3D yontulmuş .obj modeli (1655 vertex) + gerçek zamanlı fener ışığı.
        /// </summary>
        public static PlayerController BuildHeroLira(Vector3 spawnPosition, Transform parent)
        {
            GameObject root = new GameObject("Hero_Lira");
            root.transform.SetParent(parent, false);
            root.transform.position = spawnPosition;

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.85f, 0f);
            col.radius = 0.40f;
            col.height = 1.7f;

            PlayerController controller = root.AddComponent<PlayerController>();

            GameObject visual = new GameObject("VisualRoot");
            visual.transform.SetParent(root.transform, false);
            controller.visualRoot = visual.transform;
            controller.spriteBillboard = null; // Tam 3D dönüş ve animasyon aktif

            GameObject model = Instantiate3DModel("Models/Characters/Hero_Lira", visual.transform, Vector3.zero, Vector3.one * 1.18f);
            if (model == null)
            {
                // Güvenli yedek
                GameObject fallback = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                fallback.transform.SetParent(visual.transform, false);
                fallback.transform.localPosition = Vector3.up * 0.85f;
                Object.Destroy(fallback.GetComponent<Collider>());
                fallback.GetComponent<Renderer>().sharedMaterial = GetPartMaterialPalette()["CobaltCloak"];
            }

            // Lira'nın sağ elindeki fenerin gerçek zamanlı sıcak kehribar ışığı
            GameObject lightObj = new GameObject("LanternPointLight");
            lightObj.transform.SetParent(visual.transform, false);
            lightObj.transform.localPosition = new Vector3(0.55f, 1.05f, 0.50f);
            Light pointLight = lightObj.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(1f, 0.78f, 0.38f);
            pointLight.range = 12.5f;
            pointLight.intensity = 3.8f;
            controller.lanternLight = pointLight;

            return controller;
        }

        /// <summary>
        /// 3 Gölge Bekçisi (AshWisp, ThornStalker, VoidArbiter) — Gerçek 3D yontulmuş .obj modelleri.
        /// </summary>
        public static EnemyAI BuildEnemy(EnemyArchetype archetype, Vector3 spawnPosition, Transform parent, LevelDataSO levelData)
        {
            GameObject root = new GameObject($"Enemy_{archetype}");
            root.transform.SetParent(parent, false);
            root.transform.position = spawnPosition;

            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.9f, 0f);
            col.radius = archetype == EnemyArchetype.ThornStalker ? 0.54f : 0.42f;
            col.height = 1.8f;

            EnemyAI ai = root.AddComponent<EnemyAI>();
            ai.Configure(archetype, levelData.enemyPatrolSpeed, levelData.enemyChaseSpeed, levelData.enemyDetectionRange);

            GameObject visual = new GameObject("VisualRoot");
            visual.transform.SetParent(root.transform, false);
            ai.visualRoot = visual.transform;
            ai.spriteBillboard = null; // Tam 3D dönüş ve süzülme animasyonu

            string modelPath;
            float scale;
            Color glowColor;
            float glowRange;

            if (archetype == EnemyArchetype.AshWisp)
            {
                modelPath = "Models/Characters/Enemy_AshWisp";
                scale = 1.12f;
                glowColor = new Color(0.74f, 0.28f, 1f);
                glowRange = 5.2f;
            }
            else if (archetype == EnemyArchetype.ThornStalker)
            {
                modelPath = "Models/Characters/Enemy_ThornStalker";
                scale = 1.15f;
                glowColor = new Color(0.16f, 0.92f, 1f);
                glowRange = 5.6f;
            }
            else
            {
                modelPath = "Models/Characters/Enemy_VoidArbiter";
                scale = 1.12f;
                glowColor = new Color(0.98f, 0.20f, 0.42f);
                glowRange = 6.5f;
            }

            Instantiate3DModel(modelPath, visual.transform, Vector3.zero, Vector3.one * scale);

            GameObject lightObj = new GameObject("EnemyGlowLight");
            lightObj.transform.SetParent(visual.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 1.35f, 0.35f);
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = glowColor;
            l.range = glowRange;
            l.intensity = 2.4f;

            return ai;
        }
    }
}
