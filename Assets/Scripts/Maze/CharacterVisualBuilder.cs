using System.Collections.Generic;
using UnityEngine;
using Aetheria.Core;
using Aetheria.Enemies;
using Aetheria.Player;

namespace Aetheria.Maze
{
    /// <summary>
    /// 3D karakter ve mimari görsel fabrikası.
    /// ÖNCELİK 1: Assets/Resources/Models/Custom3D/ klasörüne bırakılan Tripo3D / Meshy.ai / Mixamo (.fbx / .glb)
    ///            modellerini otomatik algılar, boyunu (targetHeight) ve zemin hizasını (y=0) normalize eder.
    /// ÖNCELİK 2: Özel model yoksa Assets/Resources/Models/Characters/ altındaki dahili 3D .obj modelini yükler.
    /// </summary>
    public static class CharacterVisualBuilder
    {
        private static Dictionary<string, Material> cachedPartMaterials;

        public static Material CreateStylizedMaterial(Color baseColor, float metallic = 0.05f, float smoothness = 0.35f, Color? emission = null, float emissionIntensity = 1.6f)
        {
            return CreateTexturedMaterial(null, baseColor, metallic, smoothness, emission, emissionIntensity, null, 1f);
        }

        public static Material CreateTexturedMaterial(
            Texture2D texture,
            Color tint,
            float metallic = 0.05f,
            float smoothness = 0.25f,
            Color? emission = null,
            float emissionIntensity = 1.6f,
            Texture2D normalMap = null,
            float bumpScale = 1.15f)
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

            if (normalMap != null)
            {
                normalMap.wrapMode = TextureWrapMode.Repeat;
                mat.EnableKeyword("_NORMALMAP");
                if (mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", normalMap);
                if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", bumpScale);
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
                { "AmberFlame",    CreateStylizedMaterial(new Color(1.00f, 0.80f, 0.28f), 0.05f, 0.85f, new Color(1.00f, 0.70f, 0.18f), 2.2f) },
                { "CyanVial",      CreateStylizedMaterial(new Color(0.20f, 0.88f, 0.96f), 0.15f, 0.90f, new Color(0.15f, 0.82f, 0.96f), 2.0f) },

                // Ash Wisp
                { "CharcoalCloak", CreateStylizedMaterial(new Color(0.13f, 0.13f, 0.17f), 0.05f, 0.25f) },
                { "PorcelainMask", CreateStylizedMaterial(new Color(0.94f, 0.93f, 0.90f), 0.12f, 0.75f) },
                { "VioletGlow",    CreateStylizedMaterial(new Color(0.76f, 0.28f, 1.00f), 0.05f, 0.90f, new Color(0.78f, 0.24f, 1.00f), 2.6f) },

                // Thorn Stalker
                { "AncientStone",  CreateStylizedMaterial(new Color(0.36f, 0.38f, 0.37f), 0.08f, 0.22f) },
                { "EmeraldMoss",   CreateStylizedMaterial(new Color(0.24f, 0.56f, 0.22f), 0.02f, 0.18f) },
                { "ThornyVine",    CreateStylizedMaterial(new Color(0.28f, 0.20f, 0.12f), 0.05f, 0.25f) },
                { "CyanRune",      CreateStylizedMaterial(new Color(0.16f, 0.92f, 1.00f), 0.10f, 0.90f, new Color(0.14f, 0.88f, 1.00f), 2.4f) },

                // Void Arbiter
                { "ObsidianArmor", CreateStylizedMaterial(new Color(0.08f, 0.07f, 0.12f), 0.45f, 0.62f) },
                { "MoltenGold",    CreateStylizedMaterial(new Color(0.94f, 0.74f, 0.22f), 0.88f, 0.86f, new Color(0.85f, 0.56f, 0.10f), 1.1f) },
                { "CrimsonCore",   CreateStylizedMaterial(new Color(0.98f, 0.14f, 0.32f), 0.10f, 0.90f, new Color(1.00f, 0.12f, 0.35f), 2.8f) },

                // 3D Props
                { "StoneBase",     CreateStylizedMaterial(new Color(0.34f, 0.35f, 0.38f), 0.08f, 0.25f) },
                { "FlameGlow",     CreateStylizedMaterial(new Color(1.00f, 0.75f, 0.25f), 0.05f, 0.85f, new Color(1.00f, 0.65f, 0.15f), 2.2f) },
                { "CrystalGlow",   CreateStylizedMaterial(new Color(0.24f, 0.88f, 1.00f), 0.15f, 0.92f, new Color(0.18f, 0.82f, 1.00f), 2.1f) },
                { "RuneGold",      CreateStylizedMaterial(new Color(1.00f, 0.82f, 0.24f), 0.85f, 0.88f, new Color(0.95f, 0.72f, 0.15f), 1.7f) },
                { "AetherCyan",    CreateStylizedMaterial(new Color(0.20f, 0.92f, 1.00f), 0.20f, 0.92f, new Color(0.15f, 0.86f, 1.00f), 2.1f) },
                { "PortalStone",   CreateStylizedMaterial(new Color(0.24f, 0.22f, 0.30f), 0.12f, 0.32f) },
                { "PortalGold",    CreateStylizedMaterial(new Color(0.94f, 0.76f, 0.26f), 0.86f, 0.85f, new Color(0.75f, 0.54f, 0.12f), 1.0f) },
                { "PortalEnergy",  CreateStylizedMaterial(new Color(0.98f, 0.78f, 0.30f), 0.10f, 0.90f, new Color(0.98f, 0.72f, 0.24f), 2.4f) }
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

            foreach (Collider c in instance.GetComponentsInChildren<Collider>(true))
            {
                Object.Destroy(c);
            }

            ApplyPaletteMaterials(instance, overridePrimary, overrideSecondary);
            return instance;
        }

        /// <summary>
        /// Custom3D klasöründeki Tripo3D / Meshy.ai / Mixamo (.fbx veya .glb) modelini öncelikli yükler,
        /// boyunu otomatik targetHeight değerine ölçekler ve ayaklarını tam zemine (y=0) oturtur.
        /// Özel model henüz eklenmediyse dahili .obj yedeğini yükler.
        /// </summary>
        private static GameObject InstantiateCharacterWithAutoFit(string modelName, Transform parent, float targetHeight, float fallbackScale)
        {
            GameObject customPrefab = Resources.Load<GameObject>($"Models/Custom3D/{modelName}");
            if (customPrefab != null)
            {
                GameObject instance = Object.Instantiate(customPrefab, parent);
                instance.name = $"{modelName}_Custom3D";
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;

                foreach (Collider c in instance.GetComponentsInChildren<Collider>(true))
                {
                    Object.Destroy(c);
                }

                NormalizeModelBounds(instance, parent, targetHeight);
                Debug.Log($"[Aetheria] Yüksek detaylı özel 3D model yüklendi: Models/Custom3D/{modelName}");
                return instance;
            }

            return Instantiate3DModel($"Models/Characters/{modelName}", parent, Vector3.zero, Vector3.one * fallbackScale);
        }

        private static void NormalizeModelBounds(GameObject instance, Transform parent, float targetHeight)
        {
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers == null || renderers.Length == 0) return;

            Bounds combined = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                combined.Encapsulate(renderers[i].bounds);
            }

            float currentHeight = combined.size.y;
            if (currentHeight > 0.001f)
            {
                float scaleFactor = targetHeight / currentHeight;
                instance.transform.localScale = Vector3.one * scaleFactor;
            }

            // Ölçekleme sonrası tabanı tam parent y=0 seviyesine oturt
            renderers = instance.GetComponentsInChildren<Renderer>(true);
            combined = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                combined.Encapsulate(renderers[i].bounds);
            }

            float bottomOffsetWorld = combined.min.y - parent.position.y;
            Vector3 lp = instance.transform.localPosition;
            lp.y -= bottomOffsetWorld;
            instance.transform.localPosition = lp;
        }

        /// <summary>
        /// Lira, Fener Muhafızı — Custom3D (Tripo3D/Meshy) varsa otomatik ölçekler + canlı yürüme animasyonu bağlar;
        /// yoksa eklemli 3D Lira (kollar, bacaklar, pelerin, fener ayrı oynar) modelini kurar.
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
            controller.spriteBillboard = null;

            ProceduralCharacterAnimator procAnim = root.AddComponent<ProceduralCharacterAnimator>();
            controller.proceduralAnimator = procAnim;

            // 1. Öncelik: Kullanıcının Custom3D klasörüne attığı Tripo3D / Meshy / Mixamo modeli
            GameObject customPrefab = Resources.Load<GameObject>("Models/Custom3D/Hero_Lira");
            if (customPrefab != null)
            {
                GameObject instance = Object.Instantiate(customPrefab, visual.transform);
                instance.name = "Hero_Lira_Custom3D";
                instance.transform.localPosition = Vector3.zero;
                instance.transform.localRotation = Quaternion.identity;
                instance.transform.localScale = Vector3.one;

                foreach (Collider c in instance.GetComponentsInChildren<Collider>(true))
                {
                    Object.Destroy(c);
                }

                NormalizeModelBounds(instance, visual.transform, 1.90f);

                Animator anim = instance.GetComponentInChildren<Animator>();
                controller.characterAnimator = anim;
                procAnim.unityAnimator = anim;
                procAnim.InitializeWholeBody(instance.transform);
                Debug.Log("[Aetheria] Custom3D Hero_Lira yüklendi ve otomatik yürüme animasyonu bağlandı!");
            }
            else
            {
                // 2. Öncelik: Eklemli 3D Lira (bacaklar, kollar, pelerin ve fener ayrı hareket eder)
                GameObject torsoPivot = new GameObject("TorsoPivot");
                torsoPivot.transform.SetParent(visual.transform, false);
                torsoPivot.transform.localScale = Vector3.one * 1.18f;
                procAnim.torsoPivot = torsoPivot.transform;

                GameObject torso = Instantiate3DModel("Models/Characters/LiraParts/Lira_Torso", torsoPivot.transform, Vector3.zero, Vector3.one);
                if (torso != null)
                {
                    GameObject leftLeg = new GameObject("LeftLegPivot");
                    leftLeg.transform.SetParent(torsoPivot.transform, false);
                    leftLeg.transform.localPosition = new Vector3(-0.14f, 0.68f, 0f);
                    Instantiate3DModel("Models/Characters/LiraParts/Lira_Leg", leftLeg.transform, Vector3.zero, Vector3.one);
                    procAnim.leftLegPivot = leftLeg.transform;

                    GameObject rightLeg = new GameObject("RightLegPivot");
                    rightLeg.transform.SetParent(torsoPivot.transform, false);
                    rightLeg.transform.localPosition = new Vector3(0.14f, 0.68f, 0f);
                    Instantiate3DModel("Models/Characters/LiraParts/Lira_Leg", rightLeg.transform, Vector3.zero, Vector3.one);
                    procAnim.rightLegPivot = rightLeg.transform;

                    GameObject leftArm = new GameObject("LeftArmPivot");
                    leftArm.transform.SetParent(torsoPivot.transform, false);
                    leftArm.transform.localPosition = new Vector3(-0.32f, 1.12f, 0f);
                    Instantiate3DModel("Models/Characters/LiraParts/Lira_LeftArm", leftArm.transform, Vector3.zero, Vector3.one);
                    procAnim.leftArmPivot = leftArm.transform;

                    GameObject rightArm = new GameObject("RightArmPivot");
                    rightArm.transform.SetParent(torsoPivot.transform, false);
                    rightArm.transform.localPosition = new Vector3(0.32f, 1.12f, 0f);
                    Instantiate3DModel("Models/Characters/LiraParts/Lira_RightArmLantern", rightArm.transform, Vector3.zero, Vector3.one);
                    procAnim.rightArmPivot = rightArm.transform;

                    GameObject cape = new GameObject("CapePivot");
                    cape.transform.SetParent(torsoPivot.transform, false);
                    cape.transform.localPosition = new Vector3(0f, 1.14f, -0.16f);
                    Instantiate3DModel("Models/Characters/LiraParts/Lira_Cape", cape.transform, Vector3.zero, Vector3.one);
                    procAnim.capePivot = cape.transform;
                }
                else
                {
                    GameObject fallback = Instantiate3DModel("Models/Characters/Hero_Lira", visual.transform, Vector3.zero, Vector3.one * 1.18f);
                    if (fallback != null) procAnim.InitializeWholeBody(fallback.transform);
                }
            }

            // Yumuşak, duvarları patlatmayan sinematik kehribar fener ışığı
            GameObject lightObj = new GameObject("LanternPointLight");
            lightObj.transform.SetParent(visual.transform, false);
            lightObj.transform.localPosition = new Vector3(0.42f, 1.25f, 0.48f);
            Light pointLight = lightObj.AddComponent<Light>();
            pointLight.type = LightType.Point;
            pointLight.color = new Color(1f, 0.72f, 0.36f);
            pointLight.range = 9.5f;
            pointLight.intensity = 1.75f;
            controller.lanternLight = pointLight;

            return controller;
        }

        /// <summary>
        /// 3 Gölge Bekçisi — Custom3D öncelikli, yoksa dahili 3D .obj + Mixamo Animator bağlantısı.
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
            ai.spriteBillboard = null;

            string modelName;
            float targetHeight;
            float fallbackScale;
            Color glowColor;
            float glowRange;

            if (archetype == EnemyArchetype.AshWisp)
            {
                modelName = "Enemy_AshWisp";
                targetHeight = 1.95f;
                fallbackScale = 1.12f;
                glowColor = new Color(0.74f, 0.28f, 1f);
                glowRange = 4.8f;
            }
            else if (archetype == EnemyArchetype.ThornStalker)
            {
                modelName = "Enemy_ThornStalker";
                targetHeight = 2.25f;
                fallbackScale = 1.15f;
                glowColor = new Color(0.16f, 0.92f, 1f);
                glowRange = 5.2f;
            }
            else
            {
                modelName = "Enemy_VoidArbiter";
                targetHeight = 2.35f;
                fallbackScale = 1.12f;
                glowColor = new Color(0.98f, 0.20f, 0.42f);
                glowRange = 6.0f;
            }

            GameObject model = InstantiateCharacterWithAutoFit(modelName, visual.transform, targetHeight, fallbackScale);
            if (model != null)
            {
                ai.characterAnimator = model.GetComponentInChildren<Animator>();
            }

            GameObject lightObj = new GameObject("EnemyGlowLight");
            lightObj.transform.SetParent(visual.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 1.35f, 0.35f);
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = glowColor;
            l.range = glowRange;
            l.intensity = 1.65f;

            return ai;
        }
    }
}
