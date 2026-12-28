using System.Collections.Generic;
using UnityEngine;
using Aetheria.Core;
using Aetheria.Player;
using Aetheria.UI;

namespace Aetheria.Maze
{
    public struct MazeBuildResult
    {
        public PlayerController Player;
        public int TotalKeys;
        public int TotalShards;
    }

    /// <summary>
    /// LevelDataSO içindeki ASCII haritayı okuyarak biyom renklerine, ışığına,
    /// sis atmosferine ve ortam parçacıklarına sahip 3D labirenti sıfırdan inşa eder.
    /// </summary>
    public class MazeGenerator : MonoBehaviour
    {
        [Header("UI Bağlantısı")]
        public MinimapController minimapController;

        private GameObject currentMazeRoot;
        private readonly List<LockedRuneGate> activeGates = new List<LockedRuneGate>();
        private readonly List<CollectibleItem> activeCollectibles = new List<CollectibleItem>();
        private Transform activeExitPortal;

        public MazeBuildResult BuildLevel(LevelDataSO data)
        {
            ClearCurrentMaze();

            currentMazeRoot = new GameObject($"Maze_Level_{data.levelIndex}_{data.levelName}");
            currentMazeRoot.transform.SetParent(transform, false);

            // Ortam ışığı ve sis atmosferi (el çizimi dokuların canlı görünmesi için dengeli ışık)
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(data.ambientLightColor, Color.white, 0.32f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = data.fogColor;
            RenderSettings.fogDensity = data.fogDensity * 0.72f;

            if (UnityEngine.Camera.main != null)
            {
                UnityEngine.Camera.main.backgroundColor = data.fogColor;
                UnityEngine.Camera.main.clearFlags = CameraClearFlags.SolidColor;
            }

            // El çizimi biyom dokularını Resources/Art/Biomes klasöründen yükle
            Texture2D wallTex = Resources.Load<Texture2D>($"Art/Biomes/Biome{data.levelIndex}_Wall");
            Texture2D floorTex = Resources.Load<Texture2D>($"Art/Biomes/Biome{data.levelIndex}_Floor");

            Material wallMat = wallTex != null
                ? CharacterVisualBuilder.CreateTexturedMaterial(wallTex, Color.white, 0.05f, 0.22f)
                : CharacterVisualBuilder.CreateStylizedMaterial(data.wallBaseColor, 0.08f, 0.28f);
            Material wallCapMat = wallTex != null
                ? CharacterVisualBuilder.CreateTexturedMaterial(wallTex, Color.Lerp(Color.white, data.wallAccentColor, 0.38f), 0.12f, 0.35f)
                : CharacterVisualBuilder.CreateStylizedMaterial(data.wallAccentColor, 0.15f, 0.42f);
            Material floorMatA = floorTex != null
                ? CharacterVisualBuilder.CreateTexturedMaterial(floorTex, Color.white, 0.04f, 0.24f)
                : CharacterVisualBuilder.CreateStylizedMaterial(data.floorBaseColor, 0.05f, 0.30f);
            Material floorMatB = floorTex != null
                ? CharacterVisualBuilder.CreateTexturedMaterial(floorTex, new Color(0.92f, 0.92f, 0.94f), 0.04f, 0.24f)
                : CharacterVisualBuilder.CreateStylizedMaterial(data.floorAltColor, 0.05f, 0.30f);
            Material glowMat = CharacterVisualBuilder.CreateStylizedMaterial(data.accentGlowColor, 0.1f, 0.8f, data.accentGlowColor, 2.2f);
            Material shardMat = CharacterVisualBuilder.CreateStylizedMaterial(new Color(0.22f, 0.90f, 1f), 0.2f, 0.9f, new Color(0.18f, 0.85f, 1f), 2.1f);
            Material keyMat = CharacterVisualBuilder.CreateStylizedMaterial(new Color(1f, 0.80f, 0.20f), 0.7f, 0.85f, new Color(1f, 0.72f, 0.14f), 2.4f);
            Material gateMat = CharacterVisualBuilder.CreateStylizedMaterial(new Color(0.22f, 0.16f, 0.30f), 0.4f, 0.6f, new Color(0.85f, 0.65f, 0.20f), 1.4f);
            Material trapPlateMat = CharacterVisualBuilder.CreateStylizedMaterial(new Color(0.18f, 0.19f, 0.23f), 0.45f, 0.55f, new Color(0.05f, 0.05f, 0.08f), 1.0f);
            Material trapSpikeMat = CharacterVisualBuilder.CreateStylizedMaterial(new Color(0.82f, 0.20f, 0.24f), 0.65f, 0.75f, new Color(1f, 0.22f, 0.24f), 1.7f);

            MazeBuildResult result = new MazeBuildResult();
            float tile = data.tileSize;
            int rows = data.mapRows.Length;
            int cols = rows > 0 ? data.mapRows[0].Length : 0;

            Vector3 mapCenter = new Vector3((cols - 1) * tile * 0.5f, 0f, -(rows - 1) * tile * 0.5f);

            for (int r = 0; r < rows; r++)
            {
                string row = data.mapRows[r];
                for (int c = 0; c < row.Length; c++)
                {
                    char cell = row[c];
                    Vector3 pos = new Vector3(c * tile, 0f, -r * tile) - mapCenter;

                    // Her hücrenin altına dama desenli taş zemin yerleştir
                    CreateFloorTile(pos, tile, ((r + c) % 2 == 0) ? floorMatA : floorMatB);

                    switch (cell)
                    {
                        case '#':
                            CreateWallBlock(pos, tile, data.wallHeight, wallMat, wallCapMat);
                            break;
                        case 'P':
                            result.Player = CharacterVisualBuilder.BuildHeroLira(pos + Vector3.up * 0.05f, currentMazeRoot.transform);
                            break;
                        case 'S':
                            CreateCollectible(pos + Vector3.up * 0.85f, CollectibleKind.AetherShard, shardMat);
                            result.TotalShards++;
                            break;
                        case 'K':
                            CreateCollectible(pos + Vector3.up * 1.0f, CollectibleKind.RuneKey, keyMat);
                            result.TotalKeys++;
                            break;
                        case 'D':
                            CreateLockedGate(pos, tile, data.wallHeight, gateMat);
                            break;
                        case 'X':
                            activeExitPortal = CreateExitPortal(pos, glowMat, keyMat);
                            break;
                        case 'T':
                            CreateBiomePillar(pos, wallMat, glowMat, data.accentGlowColor);
                            break;
                        case '^':
                            float phaseOffset = ((r + c) % 3) * 0.95f;
                            CreateFloorTrap(pos, tile, trapPlateMat, trapSpikeMat, phaseOffset);
                            break;
                        case 'E':
                            CharacterVisualBuilder.BuildEnemy(data.primaryEnemy, pos + Vector3.up * 0.05f, currentMazeRoot.transform, data);
                            break;
                        case 'B':
                            EnemyArchetype eliteType = data.levelIndex >= 3 ? EnemyArchetype.VoidArbiter : EnemyArchetype.ThornStalker;
                            CharacterVisualBuilder.BuildEnemy(eliteType, pos + Vector3.up * 0.05f, currentMazeRoot.transform, data);
                            break;
                    }
                }
            }

            // Atmosferik yüzen toz / ateşböceği parçacıkları
            CreateAmbientParticles(cols * tile, rows * tile, data.accentGlowColor);

            // Canlı HUD Minimap'i yeni bölüm verisiyle güncelle
            MinimapController mapCtrl = minimapController != null ? minimapController : MinimapController.Instance;
            if (mapCtrl != null)
            {
                mapCtrl.ConfigureLevel(
                    data,
                    result.Player != null ? result.Player.transform : null,
                    activeCollectibles,
                    activeGates,
                    activeExitPortal
                );
            }

            return result;
        }

        public void UnlockAllGates()
        {
            foreach (LockedRuneGate gate in activeGates)
            {
                if (gate != null) gate.Unlock();
            }
        }

        private void ClearCurrentMaze()
        {
            activeGates.Clear();
            activeCollectibles.Clear();
            activeExitPortal = null;
            if (currentMazeRoot != null)
            {
                Destroy(currentMazeRoot);
                currentMazeRoot = null;
            }
        }

        private void CreateFloorTile(Vector3 pos, float tileSize, Material mat)
        {
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "FloorTile";
            floor.transform.SetParent(currentMazeRoot.transform, false);
            floor.transform.position = new Vector3(pos.x, -0.25f, pos.z);
            floor.transform.localScale = new Vector3(tileSize, 0.5f, tileSize);
            floor.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private void CreateWallBlock(Vector3 pos, float tileSize, float height, Material wallMat, Material capMat)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "MazeWall";
            wall.transform.SetParent(currentMazeRoot.transform, false);
            wall.transform.position = new Vector3(pos.x, height * 0.5f, pos.z);
            wall.transform.localScale = new Vector3(tileSize, height, tileSize);
            wall.GetComponent<Renderer>().sharedMaterial = wallMat;

            // Üst taş kenar / yosun veya altın şerit detayı (okunabilirlik ve derinlik için)
            GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cap.name = "WallCap";
            cap.transform.SetParent(wall.transform, false);
            cap.transform.localPosition = new Vector3(0f, 0.52f, 0f);
            cap.transform.localScale = new Vector3(1.03f, 0.08f, 1.03f);
            Object.Destroy(cap.GetComponent<Collider>());
            cap.GetComponent<Renderer>().sharedMaterial = capMat;
        }

        private void CreateBiomePillar(Vector3 pos, Material baseMat, Material glowMat, Color lightColor)
        {
            GameObject pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "BiomeBrazier";
            pillar.transform.SetParent(currentMazeRoot.transform, false);
            pillar.transform.position = new Vector3(pos.x, 0.65f, pos.z);
            pillar.transform.localScale = new Vector3(0.55f, 0.65f, 0.55f);
            pillar.GetComponent<Renderer>().sharedMaterial = baseMat;

            GameObject crystal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crystal.name = "FlameCrystal";
            crystal.transform.SetParent(pillar.transform, false);
            crystal.transform.localPosition = new Vector3(0f, 1.25f, 0f);
            crystal.transform.localEulerAngles = new Vector3(45f, 45f, 0f);
            crystal.transform.localScale = new Vector3(0.55f, 0.55f, 0.55f);
            Object.Destroy(crystal.GetComponent<Collider>());
            crystal.GetComponent<Renderer>().sharedMaterial = glowMat;

            GameObject lightObj = new GameObject("BrazierLight");
            lightObj.transform.SetParent(pillar.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 1.8f, 0f);
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = lightColor;
            l.range = 7.5f;
            l.intensity = 2.0f;
        }

        private void CreateCollectible(Vector3 pos, CollectibleKind kind, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = kind == CollectibleKind.RuneKey ? "RuneKey" : "AetherShard";
            go.transform.SetParent(currentMazeRoot.transform, false);
            go.transform.position = pos;
            go.transform.localEulerAngles = new Vector3(45f, 45f, 45f);
            go.transform.localScale = kind == CollectibleKind.RuneKey
                ? new Vector3(0.46f, 0.72f, 0.46f)
                : new Vector3(0.32f, 0.42f, 0.32f);

            go.GetComponent<Renderer>().sharedMaterial = mat;
            Collider col = go.GetComponent<Collider>();
            col.isTrigger = true;

            CollectibleItem item = go.AddComponent<CollectibleItem>();
            item.kind = kind;
            activeCollectibles.Add(item);

            if (kind == CollectibleKind.RuneKey)
            {
                GameObject lObj = new GameObject("KeyLight");
                lObj.transform.SetParent(go.transform, false);
                Light l = lObj.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1f, 0.80f, 0.22f);
                l.range = 5.5f;
                l.intensity = 2.2f;
            }
        }

        private void CreateLockedGate(Vector3 pos, float tileSize, float height, Material gateMat)
        {
            GameObject gate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gate.name = "LockedRuneGate";
            gate.transform.SetParent(currentMazeRoot.transform, false);
            gate.transform.position = new Vector3(pos.x, height * 0.5f, pos.z);
            gate.transform.localScale = new Vector3(tileSize * 0.96f, height * 0.95f, tileSize * 0.35f);
            gate.GetComponent<Renderer>().sharedMaterial = gateMat;

            LockedRuneGate comp = gate.AddComponent<LockedRuneGate>();
            activeGates.Add(comp);
        }

        private void CreateFloorTrap(Vector3 pos, float tileSize, Material plateMat, Material spikeMat, float phaseOffset)
        {
            GameObject trapRoot = new GameObject("FloorTrap");
            trapRoot.transform.SetParent(currentMazeRoot.transform, false);
            trapRoot.transform.position = pos;

            BoxCollider trigger = trapRoot.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.45f, 0f);
            trigger.size = new Vector3(tileSize * 0.72f, 0.9f, tileSize * 0.72f);

            MazeTrap trap = trapRoot.AddComponent<MazeTrap>();
            trap.phaseOffset = phaseOffset;

            // Zemin rün / ızgara plakası
            GameObject plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            plate.name = "TrapPlate";
            plate.transform.SetParent(trapRoot.transform, false);
            plate.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            plate.transform.localScale = new Vector3(tileSize * 0.82f, 0.06f, tileSize * 0.82f);
            Object.Destroy(plate.GetComponent<Collider>());
            Renderer plateRenderer = plate.GetComponent<Renderer>();
            plateRenderer.sharedMaterial = plateMat;
            trap.plateRenderer = plateRenderer;

            // Yükselen 4 köşe + 1 merkez diken/alev prizması
            GameObject spikesRoot = new GameObject("SpikesRoot");
            spikesRoot.transform.SetParent(trapRoot.transform, false);
            spikesRoot.transform.localPosition = new Vector3(0f, trap.retractedY, 0f);
            trap.spikesRoot = spikesRoot.transform;

            float offset = tileSize * 0.22f;
            Vector3[] spikeOffsets =
            {
                new Vector3(-offset, 0f, -offset),
                new Vector3(offset, 0f, -offset),
                new Vector3(-offset, 0f, offset),
                new Vector3(offset, 0f, offset),
                Vector3.zero
            };

            for (int i = 0; i < spikeOffsets.Length; i++)
            {
                GameObject spike = GameObject.CreatePrimitive(PrimitiveType.Cube);
                spike.name = $"TrapSpike_{i}";
                spike.transform.SetParent(spikesRoot.transform, false);
                spike.transform.localPosition = spikeOffsets[i];
                spike.transform.localEulerAngles = new Vector3(0f, 45f, 0f);
                spike.transform.localScale = i == 4
                    ? new Vector3(0.24f, 0.78f, 0.24f)
                    : new Vector3(0.18f, 0.62f, 0.18f);
                Object.Destroy(spike.GetComponent<Collider>());
                spike.GetComponent<Renderer>().sharedMaterial = spikeMat;
            }

            // Uyarı ve aktif faz ışığı
            GameObject lightObj = new GameObject("TrapWarningLight");
            lightObj.transform.SetParent(trapRoot.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            Light warningLight = lightObj.AddComponent<Light>();
            warningLight.type = LightType.Point;
            warningLight.range = 4.2f;
            warningLight.intensity = 0f;
            warningLight.enabled = false;
            trap.warningLight = warningLight;
        }

        private Transform CreateExitPortal(Vector3 pos, Material glowMat, Material ringMat)
        {
            GameObject portalRoot = new GameObject("ExitPortal");
            portalRoot.transform.SetParent(currentMazeRoot.transform, false);
            portalRoot.transform.position = pos;

            SphereCollider trigger = portalRoot.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 1.05f;
            trigger.center = Vector3.up * 0.8f;

            ExitPortal portal = portalRoot.AddComponent<ExitPortal>();

            GameObject basePad = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            basePad.transform.SetParent(portalRoot.transform, false);
            basePad.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            basePad.transform.localScale = new Vector3(1.8f, 0.08f, 1.8f);
            Object.Destroy(basePad.GetComponent<Collider>());
            basePad.GetComponent<Renderer>().sharedMaterial = ringMat;

            GameObject inner = GameObject.CreatePrimitive(PrimitiveType.Cube);
            inner.transform.SetParent(portalRoot.transform, false);
            inner.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            inner.transform.localScale = new Vector3(0.75f, 0.75f, 0.75f);
            inner.transform.localEulerAngles = new Vector3(45f, 0f, 45f);
            Object.Destroy(inner.GetComponent<Collider>());
            inner.GetComponent<Renderer>().sharedMaterial = glowMat;
            portal.innerRing = inner.transform;

            GameObject outer = GameObject.CreatePrimitive(PrimitiveType.Cube);
            outer.transform.SetParent(portalRoot.transform, false);
            outer.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            outer.transform.localScale = new Vector3(1.15f, 0.14f, 1.15f);
            Object.Destroy(outer.GetComponent<Collider>());
            outer.GetComponent<Renderer>().sharedMaterial = ringMat;
            portal.outerRing = outer.transform;

            GameObject lightObj = new GameObject("PortalLight");
            lightObj.transform.SetParent(portalRoot.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            Light l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = glowMat.color;
            l.range = 8.5f;
            l.intensity = 3.0f;

            return portalRoot.transform;
        }

        private void CreateAmbientParticles(float width, float depth, Color moteColor)
        {
            GameObject go = new GameObject("AmbientDustMotes");
            go.transform.SetParent(currentMazeRoot.transform, false);
            go.transform.position = new Vector3(0f, 1.8f, 0f);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(moteColor.r, moteColor.g, moteColor.b, 0.55f),
                new Color(1f, 1f, 1f, 0.35f)
            );
            main.maxParticles = 140;

            var emission = ps.emission;
            emission.rateOverTime = 22f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(width, 2.5f, depth);

            Shader particleShader = Shader.Find("Particles/Standard Unlit");
            if (particleShader == null) particleShader = Shader.Find("Standard");
            Material mat = new Material(particleShader);
            mat.color = Color.white;
            ps.GetComponent<ParticleSystemRenderer>().material = mat;
        }
    }
}
