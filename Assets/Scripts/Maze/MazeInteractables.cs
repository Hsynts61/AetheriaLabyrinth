using System.Collections;
using UnityEngine;
using Aetheria.Core;
using Aetheria.Juice;
using Aetheria.Player;

namespace Aetheria.Maze
{
    public enum CollectibleKind
    {
        AetherShard,
        RuneKey
    }

    /// <summary>
    /// Labirentte toplanabilir Aether Parçaları ve Rün Anahtarları.
    /// </summary>
    public class CollectibleItem : MonoBehaviour
    {
        public CollectibleKind kind = CollectibleKind.AetherShard;
        public float spinSpeed = 90f;
        public float bobAmplitude = 0.14f;
        public float bobSpeed = 2.8f;

        private Vector3 startPos;
        private bool collected;

        private void Start()
        {
            startPos = transform.position;
        }

        private void Update()
        {
            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
            Vector3 p = startPos;
            p.y += Mathf.Sin(Time.time * bobSpeed + startPos.x) * bobAmplitude;
            transform.position = p;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (collected) return;
            if (other.GetComponentInParent<PlayerController>() == null) return;

            collected = true;
            if (kind == CollectibleKind.RuneKey)
            {
                GameManager.Instance?.CollectKey(transform.position);
            }
            else
            {
                GameManager.Instance?.CollectShard(transform.position);
            }

            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Tüm Rün Anahtarları toplandığında yere gömülerek açılan sihirli kapı.
    /// </summary>
    public class LockedRuneGate : MonoBehaviour
    {
        private bool unlocked;

        public void Unlock()
        {
            if (unlocked) return;
            unlocked = true;
            StartCoroutine(OpenRoutine());
        }

        private IEnumerator OpenRoutine()
        {
            GameJuiceManager.Instance?.SpawnBurst(transform.position + Vector3.up * 1.1f, new Color(1f, 0.82f, 0.25f), 20);
            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = false;

            Vector3 start = transform.position;
            Vector3 end = start + Vector3.down * 2.6f;
            float t = 0f;
            while (t < 0.7f)
            {
                t += Time.deltaTime;
                transform.position = Vector3.Lerp(start, end, t / 0.7f);
                yield return null;
            }
            gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// Bölüm sonu çıkış portalı. Oyuncu ulaştığında GameManager'ı tetikler.
    /// </summary>
    public class ExitPortal : MonoBehaviour
    {
        public Transform innerRing;
        public Transform outerRing;

        private void Update()
        {
            if (innerRing != null) innerRing.Rotate(Vector3.up, 110f * Time.deltaTime, Space.Self);
            if (outerRing != null) outerRing.Rotate(Vector3.up, -65f * Time.deltaTime, Space.Self);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerController>() == null) return;
            GameManager.Instance?.ReachExitPortal(transform.position + Vector3.up * 1.0f);
        }
    }
}
