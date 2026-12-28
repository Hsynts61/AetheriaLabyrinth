using UnityEngine;

namespace Aetheria.CameraSystem
{
    /// <summary>
    /// İzometrik / 2.5D üstten bakış kamerası.
    /// Oyuncuyu yumuşak (SmoothDamp) takip eder ve darbe/anahtar anlarında trauma tabanlı ekran sarsıntısı (Screen Shake) uygular.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        [Header("Takip Ayarları (Alçak 3/4 İzometrik Aksiyon)")]
        public Vector3 offset = new Vector3(0f, 8.2f, -8.8f);
        public float smoothTime = 0.14f;
        public float lookAheadDistance = 1.6f;

        [Header("Screen Shake")]
        public float maxShakeOffset = 0.55f;
        public float traumaDecay = 1.8f;

        private Transform target;
        private Vector3 currentVelocity;
        private float trauma;
        private Vector3 lastTargetPos;

        public void SetTarget(Transform newTarget, bool snapImmediately = false)
        {
            target = newTarget;
            if (target != null)
            {
                lastTargetPos = target.position;
                if (snapImmediately)
                {
                    transform.position = target.position + offset;
                    transform.LookAt(target.position + Vector3.up * 0.5f);
                }
            }
        }

        public void AddShake(float amount)
        {
            trauma = Mathf.Clamp01(trauma + amount);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 delta = (target.position - lastTargetPos) / Mathf.Max(Time.deltaTime, 0.0001f);
            lastTargetPos = target.position;

            Vector3 lookAhead = Vector3.ClampMagnitude(new Vector3(delta.x, 0f, delta.z) * 0.22f, lookAheadDistance);
            Vector3 desiredPosition = target.position + offset + lookAhead;

            Vector3 smoothedPos = Vector3.SmoothDamp(transform.position, desiredPosition, ref currentVelocity, smoothTime);

            // Trauma-based screen shake (Perlin gürültüsü ile pürüzsüz sarsıntı)
            Vector3 shakeOffset = Vector3.zero;
            if (trauma > 0.001f)
            {
                float shake = trauma * trauma;
                float t = Time.unscaledTime * 38f;
                shakeOffset = new Vector3(
                    (Mathf.PerlinNoise(t, 0.1f) * 2f - 1f) * maxShakeOffset * shake,
                    (Mathf.PerlinNoise(0.3f, t) * 2f - 1f) * maxShakeOffset * 0.5f * shake,
                    (Mathf.PerlinNoise(t, t) * 2f - 1f) * maxShakeOffset * shake
                );
                trauma = Mathf.Max(0f, trauma - traumaDecay * Time.unscaledDeltaTime);
            }

            transform.position = smoothedPos + shakeOffset;
            transform.LookAt(target.position + Vector3.up * 0.4f);
        }
    }
}
