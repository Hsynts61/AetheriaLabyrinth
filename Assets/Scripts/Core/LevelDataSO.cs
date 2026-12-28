using UnityEngine;

namespace Aetheria.Core
{
    public enum EnemyArchetype
    {
        AshWisp,       // Bölüm 1: Kül Gezgini (Hızlı devriye, mor gözlü maskeli ruh)
        ThornStalker,  // Bölüm 2: Dikenli Golem (Taş gövdeli, ışığı görünce takip eden)
        VoidArbiter    // Bölüm 3: Hiçlik Mühürcüsü (Altın-siyah zırhlı, ışınlanan/hızlı bekçi)
    }

    /// <summary>
    /// Her bir labirent bölümünün görsel temasını, harita düzenini ve zorluk parametrelerini tutan ScriptableObject.
    /// Unity Inspector üzerinden kod yazmadan yeni bölümler oluşturmanıza olanak tanır.
    /// </summary>
    [CreateAssetMenu(fileName = "Level_01", menuName = "Aetheria/Level Data", order = 1)]
    public class LevelDataSO : ScriptableObject
    {
        [Header("Bölüm Kimliği")]
        public int levelIndex = 1;
        public string levelName = "Yosunlu Tapınak";
        public string levelSubtitle = "Bölüm 1 • Kadim Taşların Fısıltısı";
        public float parTimeSeconds = 75f;

        [Header("Biyom Renk Paleti")]
        public Color wallBaseColor = new Color(0.32f, 0.36f, 0.31f);
        public Color wallAccentColor = new Color(0.18f, 0.48f, 0.28f); // Yosun / Kristal / Altın şerit
        public Color floorBaseColor = new Color(0.22f, 0.24f, 0.21f);
        public Color floorAltColor = new Color(0.19f, 0.21f, 0.19f);
        public Color accentGlowColor = new Color(1.0f, 0.72f, 0.28f);  // Meşale / Kristal / Altın parıltı
        public Color ambientLightColor = new Color(0.16f, 0.20f, 0.18f);
        public Color fogColor = new Color(0.08f, 0.12f, 0.10f);
        public float fogDensity = 0.022f;

        [Header("Düşman Ayarları")]
        public EnemyArchetype primaryEnemy = EnemyArchetype.AshWisp;
        public float enemyPatrolSpeed = 2.6f;
        public float enemyChaseSpeed = 4.1f;
        public float enemyDetectionRange = 6.5f;

        [Header("Labirent Haritası (ASCII Grid)")]
        [Tooltip(
            "# = Duvar | . = Zemin | P = Oyuncu Başlangıcı | X = Çıkış Portalı\n" +
            "K = Rün Anahtarı | D = Kilitli Rün Kapısı | S = Aether Parçası (Puan)\n" +
            "E = Birincil Düşman | B = Elit Bekçi (Void Arbiter / Stalker) | T = Meşale / Kristal Sütun | ^ = Ritmik Zemin Tuzağı"
        )]
        [TextArea(12, 24)]
        public string[] mapRows;

        public float tileSize = 2.5f;
        public float wallHeight = 2.4f;
    }
}
