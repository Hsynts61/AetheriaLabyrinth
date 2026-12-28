using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Aetheria.Core;
using Aetheria.Maze;

namespace Aetheria.UI
{
    /// <summary>
    /// Aktif LevelDataSO.mapRows haritasından prosedürel bir Texture2D üretir ve
    /// oyuncu, rün anahtarları, kilitli kapılar ile çıkış portalını HUD üzerindeki RawImage'da canlı gösterir.
    /// </summary>
    public class MinimapController : MonoBehaviour
    {
        public static MinimapController Instance { get; private set; }

        [Header("UI Referansı")]
        public RawImage minimapImage;

        [Header("Çözünürlük ve Yenileme")]
        public int pixelsPerCell = 8;
        public float refreshInterval = 0.06f;

        [Header("Renk Paleti")]
        public Color backgroundColor = new Color(0.05f, 0.07f, 0.11f, 1f);
        public Color wallColor = new Color(0.24f, 0.28f, 0.36f, 1f);
        public Color floorColor = new Color(0.11f, 0.14f, 0.20f, 1f);
        public Color trapColor = new Color(0.55f, 0.18f, 0.22f, 1f);
        public Color gateColor = new Color(0.78f, 0.45f, 0.16f, 1f);
        public Color shardColor = new Color(0.24f, 0.85f, 0.96f, 1f);
        public Color keyColor = new Color(1.0f, 0.84f, 0.22f, 1f);
        public Color portalColor = new Color(0.32f, 1.0f, 0.72f, 1f);
        public Color playerColor = new Color(1.0f, 1.0f, 1.0f, 1f);
        public Color playerOutlineColor = new Color(0.22f, 0.62f, 1.0f, 1f);

        private Texture2D minimapTexture;
        private Color[] basePixels;
        private Color[] workingPixels;

        private LevelDataSO currentLevel;
        private int mapRowsCount;
        private int mapColsCount;
        private int texWidth;
        private int texHeight;
        private Vector3 mapCenter;
        private float tileSize = 2.5f;

        private Transform playerTransform;
        private Transform exitPortalTransform;
        private readonly List<CollectibleItem> trackedCollectibles = new List<CollectibleItem>();
        private readonly List<LockedRuneGate> trackedGates = new List<LockedRuneGate>();

        private float refreshTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
            ReleaseTexture();
        }

        public void ConfigureLevel(
            LevelDataSO data,
            Transform player,
            IList<CollectibleItem> collectibles,
            IList<LockedRuneGate> gates,
            Transform exitPortal)
        {
            currentLevel = data;
            playerTransform = player;
            exitPortalTransform = exitPortal;

            trackedCollectibles.Clear();
            if (collectibles != null)
            {
                for (int i = 0; i < collectibles.Count; i++)
                {
                    if (collectibles[i] != null) trackedCollectibles.Add(collectibles[i]);
                }
            }

            trackedGates.Clear();
            if (gates != null)
            {
                for (int i = 0; i < gates.Count; i++)
                {
                    if (gates[i] != null) trackedGates.Add(gates[i]);
                }
            }

            RebuildBaseTexture();
            RefreshDynamicOverlay();
        }

        private void Update()
        {
            if (minimapTexture == null || currentLevel == null) return;

            refreshTimer += Time.unscaledDeltaTime;
            if (refreshTimer >= refreshInterval)
            {
                refreshTimer = 0f;
                RefreshDynamicOverlay();
            }
        }

        private void RebuildBaseTexture()
        {
            ReleaseTexture();

            if (currentLevel == null || currentLevel.mapRows == null || currentLevel.mapRows.Length == 0)
            {
                return;
            }

            mapRowsCount = currentLevel.mapRows.Length;
            mapColsCount = 0;
            for (int r = 0; r < mapRowsCount; r++)
            {
                if (currentLevel.mapRows[r] != null && currentLevel.mapRows[r].Length > mapColsCount)
                {
                    mapColsCount = currentLevel.mapRows[r].Length;
                }
            }

            if (mapColsCount == 0) return;

            tileSize = Mathf.Max(0.1f, currentLevel.tileSize);
            mapCenter = new Vector3((mapColsCount - 1) * tileSize * 0.5f, 0f, -(mapRowsCount - 1) * tileSize * 0.5f);

            int cellPx = Mathf.Clamp(pixelsPerCell, 4, 16);
            texWidth = mapColsCount * cellPx;
            texHeight = mapRowsCount * cellPx;

            minimapTexture = new Texture2D(texWidth, texHeight, TextureFormat.RGBA32, false);
            minimapTexture.filterMode = FilterMode.Point;
            minimapTexture.wrapMode = TextureWrapMode.Clamp;

            basePixels = new Color[texWidth * texHeight];
            workingPixels = new Color[texWidth * texHeight];

            for (int i = 0; i < basePixels.Length; i++)
            {
                basePixels[i] = backgroundColor;
            }

            for (int r = 0; r < mapRowsCount; r++)
            {
                string row = currentLevel.mapRows[r];
                if (string.IsNullOrEmpty(row)) continue;

                for (int c = 0; c < row.Length; c++)
                {
                    char cell = row[c];
                    Color cColor = cell == '#' ? wallColor : (cell == '^' ? trapColor : floorColor);
                    FillCell(basePixels, c, r, cellPx, cColor);
                }
            }

            if (minimapImage != null)
            {
                minimapImage.texture = minimapTexture;
                minimapImage.color = Color.white;
            }
        }

        private void RefreshDynamicOverlay()
        {
            if (minimapTexture == null || basePixels == null || workingPixels == null) return;

            Array.Copy(basePixels, workingPixels, basePixels.Length);
            int cellPx = Mathf.Clamp(pixelsPerCell, 4, 16);

            // 1. Hâlâ kapalı olan rün kapıları
            for (int i = trackedGates.Count - 1; i >= 0; i--)
            {
                LockedRuneGate gate = trackedGates[i];
                if (gate == null || !gate.gameObject.activeInHierarchy) continue;

                if (WorldToTexturePixel(gate.transform.position, cellPx, out int px, out int py))
                {
                    DrawSquare(workingPixels, px, py, Mathf.Max(2, cellPx / 2), gateColor);
                }
            }

            // 2. Toplanmamış Aether parçaları ve Rün Anahtarları
            for (int i = trackedCollectibles.Count - 1; i >= 0; i--)
            {
                CollectibleItem item = trackedCollectibles[i];
                if (item == null || !item.gameObject.activeInHierarchy)
                {
                    trackedCollectibles.RemoveAt(i);
                    continue;
                }

                if (WorldToTexturePixel(item.transform.position, cellPx, out int px, out int py))
                {
                    if (item.kind == CollectibleKind.RuneKey)
                    {
                        DrawSquare(workingPixels, px, py, Mathf.Max(2, cellPx / 2), keyColor);
                    }
                    else
                    {
                        DrawSquare(workingPixels, px, py, Mathf.Max(1, cellPx / 4), shardColor);
                    }
                }
            }

            // 3. Çıkış portalı (hafif nabız efektli)
            if (exitPortalTransform != null && exitPortalTransform.gameObject.activeInHierarchy)
            {
                if (WorldToTexturePixel(exitPortalTransform.position, cellPx, out int px, out int py))
                {
                    float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 5f);
                    Color pCol = portalColor * pulse;
                    pCol.a = 1f;
                    DrawSquare(workingPixels, px, py, Mathf.Max(2, cellPx / 2), pCol);
                }
            }

            // 4. Oyuncu konumu (en üstte, çerçeveli)
            if (playerTransform != null)
            {
                if (WorldToTexturePixel(playerTransform.position, cellPx, out int px, out int py))
                {
                    int outerRadius = Mathf.Max(2, cellPx / 2);
                    int innerRadius = Mathf.Max(1, outerRadius - 1);
                    DrawSquare(workingPixels, px, py, outerRadius, playerOutlineColor);
                    DrawSquare(workingPixels, px, py, innerRadius, playerColor);
                }
            }

            minimapTexture.SetPixels(workingPixels);
            minimapTexture.Apply(false);
        }

        private bool WorldToTexturePixel(Vector3 worldPos, int cellPx, out int px, out int py)
        {
            Vector3 fromOrigin = worldPos + mapCenter;
            float colF = fromOrigin.x / tileSize;
            float rowF = -fromOrigin.z / tileSize;

            px = Mathf.RoundToInt((colF + 0.5f) * cellPx);
            py = Mathf.RoundToInt(((mapRowsCount - 1) - rowF + 0.5f) * cellPx);

            return px >= 0 && px < texWidth && py >= 0 && py < texHeight;
        }

        private void FillCell(Color[] buffer, int col, int row, int cellPx, Color color)
        {
            int startX = col * cellPx;
            int startY = (mapRowsCount - 1 - row) * cellPx;

            for (int y = 0; y < cellPx; y++)
            {
                int py = startY + y;
                if (py < 0 || py >= texHeight) continue;
                int rowOffset = py * texWidth;

                for (int x = 0; x < cellPx; x++)
                {
                    int px = startX + x;
                    if (px < 0 || px >= texWidth) continue;
                    buffer[rowOffset + px] = color;
                }
            }
        }

        private void DrawSquare(Color[] buffer, int cx, int cy, int halfSize, Color color)
        {
            int minX = Mathf.Max(0, cx - halfSize);
            int maxX = Mathf.Min(texWidth - 1, cx + halfSize);
            int minY = Mathf.Max(0, cy - halfSize);
            int maxY = Mathf.Min(texHeight - 1, cy + halfSize);

            for (int y = minY; y <= maxY; y++)
            {
                int rowOffset = y * texWidth;
                for (int x = minX; x <= maxX; x++)
                {
                    buffer[rowOffset + x] = color;
                }
            }
        }

        private void ReleaseTexture()
        {
            if (minimapTexture != null)
            {
                Destroy(minimapTexture);
                minimapTexture = null;
            }
        }
    }
}
