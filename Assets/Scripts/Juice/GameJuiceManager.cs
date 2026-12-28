using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Aetheria.Juice
{
    /// <summary>
    /// Oyun hissi (Game Feel / Juice) yöneticisi:
    /// - Object Pooling ile GC oluşturmayan parçacık patlamaları
    /// - Darbe anlarında kısa Hitstop (kare dondurma) efekti
    /// </summary>
    public class GameJuiceManager : MonoBehaviour
    {
        public static GameJuiceManager Instance { get; private set; }

        [SerializeField] private int particlePoolSize = 14;
        private readonly Queue<ParticleSystem> particlePool = new Queue<ParticleSystem>();
        private Coroutine hitstopRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            InitializeParticlePool();
        }

        private void InitializeParticlePool()
        {
            Shader particleShader = Shader.Find("Particles/Standard Unlit");
            if (particleShader == null) particleShader = Shader.Find("Standard");

            Material sharedMat = new Material(particleShader);
            sharedMat.color = Color.white;

            for (int i = 0; i < particlePoolSize; i++)
            {
                GameObject go = new GameObject($"PooledBurst_{i}");
                go.transform.SetParent(transform);
                ParticleSystem ps = go.AddComponent<ParticleSystem>();

                var main = ps.main;
                main.playOnAwake = false;
                main.loop = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(2.2f, 5.5f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.24f);
                main.gravityModifier = 0.45f;
                main.simulationSpace = ParticleSystemSimulationSpace.World;

                var emission = ps.emission;
                emission.enabled = false;

                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.25f;

                var sizeOverLifetime = ps.sizeOverLifetime;
                sizeOverLifetime.enabled = true;
                AnimationCurve curve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
                sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, curve);

                ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
                renderer.material = sharedMat;

                go.SetActive(false);
                particlePool.Enqueue(ps);
            }
        }

        public void SpawnBurst(Vector3 position, Color color, int count = 18)
        {
            if (particlePool.Count == 0) return;

            ParticleSystem ps = particlePool.Dequeue();
            ps.transform.position = position;
            ps.gameObject.SetActive(true);

            var main = ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.45f));

            ps.Clear();
            ps.Emit(count);
            StartCoroutine(ReturnAfterPlay(ps, 0.7f));
        }

        private IEnumerator ReturnAfterPlay(ParticleSystem ps, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            if (ps != null)
            {
                ps.gameObject.SetActive(false);
                particlePool.Enqueue(ps);
            }
        }

        public void TriggerHitstop(float durationSeconds)
        {
            if (hitstopRoutine != null)
            {
                StopCoroutine(hitstopRoutine);
                Time.timeScale = 1f;
            }
            hitstopRoutine = StartCoroutine(HitstopCoroutine(durationSeconds));
        }

        private IEnumerator HitstopCoroutine(float duration)
        {
            float prevScale = Time.timeScale;
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(duration);
            Time.timeScale = prevScale > 0.1f ? prevScale : 1f;
            hitstopRoutine = null;
        }
    }
}
