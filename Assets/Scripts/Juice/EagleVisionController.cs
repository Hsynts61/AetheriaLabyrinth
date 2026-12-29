using System.Collections.Generic;
using UnityEngine;
using Aetheria.Audio;
using Aetheria.Enemies;
using Aetheria.Maze;
using Aetheria.Player;
using Aetheria.UI;

namespace Aetheria.Juice
{
    /// <summary>
    /// Assassin's Creed II Kartal Görüşü (Eagle Vision) sistemi — [E] veya [V] ile açılıp kapanır.
    /// Dünyayı derin çivit-mavi taktik atmosfere çevirir:
    /// - Altın (#FFD447): Hedefler (Rün Anahtarları, Çıkış Portalı, Aether Parçaları)
    /// - Kızıl (#FF2442): Tehlikeler (Gölge Bekçileri ve Zemin Tuzakları)
    /// - Turkuaz (#33EAFF): Lira
    /// </summary>
    public class EagleVisionController : MonoBehaviour
    {
        public static EagleVisionController Instance { get; private set; }

        public bool IsActive { get; private set; }

        private Color savedAmbient;
        private Color savedFogColor;
        private float savedFogDensity;
        private Color savedCamBg;

        private readonly List<GameObject> activeBeacons = new List<GameObject>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void ToggleEagleVision()
        {
            if (IsActive) Deactivate();
            else Activate();
        }

        public void ForceOff()
        {
            if (IsActive) Deactivate();
        }

        private void Activate()
        {
            IsActive = true;
            ProceduralSFX.Instance?.PlayShardPickup();

            savedAmbient = RenderSettings.ambientLight;
            savedFogColor = RenderSettings.fogColor;
            savedFogDensity = RenderSettings.fogDensity;
            if (UnityEngine.Camera.main != null) savedCamBg = UnityEngine.Camera.main.backgroundColor;

            // AC II derin çivit-mavi taktik atmosfer
            RenderSettings.ambientLight = new Color(0.08f, 0.16f, 0.30f);
            RenderSettings.fogColor = new Color(0.03f, 0.07f, 0.16f);
            RenderSettings.fogDensity = Mathf.Max(savedFogDensity, 0.026f);
            if (UnityEngine.Camera.main != null)
                UnityEngine.Camera.main.backgroundColor = RenderSettings.fogColor;

            SpawnEagleBeacons();
            UIManager.Instance?.ShowToast("KARTAL GÖRÜŞÜ AKTİF [E]  •  ALTIN: HEDEF  |  KIZIL: TEHLİKE");
        }

        private void Deactivate()
        {
            IsActive = false;
            ProceduralSFX.Instance?.PlayUIClick();

            RenderSettings.ambientLight = savedAmbient;
            RenderSettings.fogColor = savedFogColor;
            RenderSettings.fogDensity = savedFogDensity;
            if (UnityEngine.Camera.main != null)
                UnityEngine.Camera.main.backgroundColor = savedCamBg;

            ClearBeacons();
        }

        private void SpawnEagleBeacons()
        {
            ClearBeacons();

            Color gold = new Color(1.0f, 0.83f, 0.28f);
            Color crimson = new Color(1.0f, 0.15f, 0.26f);
            Color cyan = new Color(0.20f, 0.92f, 1.0f);

            // Hedefler: Anahtarlar & Aether Parçaları
            foreach (CollectibleItem item in FindObjectsByType<CollectibleItem>(FindObjectsSortMode.None))
            {
                if (item != null) AttachBeacon(item.transform, gold, item.kind == CollectibleKind.RuneKey ? 9f : 5.5f, 3.2f, 1.8f);
            }

            // Çıkış Portalı
            foreach (ExitPortal portal in FindObjectsByType<ExitPortal>(FindObjectsSortMode.None))
            {
                if (portal != null) AttachBeacon(portal.transform, gold, 11f, 3.8f, 2.4f);
            }

            // Tehlikeler: Gölge Bekçileri
            foreach (EnemyAI enemy in FindObjectsByType<EnemyAI>(FindObjectsSortMode.None))
            {
                if (enemy != null) AttachBeacon(enemy.transform, crimson, 8.5f, 3.6f, 2.0f);
            }

            // Tehlikeler: Ritmik Zemin Tuzakları
            foreach (MazeTrap trap in FindObjectsByType<MazeTrap>(FindObjectsSortMode.None))
            {
                if (trap != null) AttachBeacon(trap.transform, crimson, 5.5f, 2.6f, 0.9f);
            }

            // Lira
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player != null) AttachBeacon(player.transform, cyan, 7.5f, 2.4f, 1.6f);
        }

        private void AttachBeacon(Transform target, Color color, float range, float intensity, float heightOffset)
        {
            GameObject beacon = new GameObject("EagleVisionBeacon");
            beacon.transform.SetParent(target, false);
            beacon.transform.localPosition = new Vector3(0f, heightOffset, 0f);

            Light l = beacon.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;

            // Parlayan taktik işaretçi prizması
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.transform.SetParent(beacon.transform, false);
            marker.transform.localPosition = Vector3.up * 0.65f;
            marker.transform.localRotation = Quaternion.Euler(45f, 45f, 45f);
            marker.transform.localScale = Vector3.one * 0.24f;
            Destroy(marker.GetComponent<Collider>());
            marker.GetComponent<Renderer>().sharedMaterial =
                CharacterVisualBuilder.CreateStylizedMaterial(color, 0f, 0.9f, color, 3.2f);

            activeBeacons.Add(beacon);
        }

        private void ClearBeacons()
        {
            foreach (GameObject b in activeBeacons)
            {
                if (b != null) Destroy(b);
            }
            activeBeacons.Clear();
        }
    }
}
