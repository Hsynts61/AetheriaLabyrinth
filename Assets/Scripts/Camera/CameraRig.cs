using UnityEngine;

namespace Aetheria.CameraSystem
{
    /// <summary>
    /// Assassin's Creed II tarzı alçak 3/4 aksiyon kamerası:
    /// - High-Profile Sprint'te dinamik FOV genişlemesi (46° → 54°)
    /// - Low-Profile gizlilik modunda hafif yakınlaşma
    /// - Kartal Görüşü (Eagle Vision) aktifken odaklanmış taktik FOV (42°)
    /// - Trauma tabanlı Perlin Screen Shake
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        [Header("Takip Ayarları (Alçak 3/4 İzometrik Aksiyon)")]
        public Vector3 offset = new Vector3(0f, 8.2f, -8.8f);
        public float smoothTime = 0.14f;
        public float lookAheadDistance = 1.8f;

        [Header("AC II Dinamik FOV")]
        public float normalFOV = 46f;
        public float sprintFOV = 54f;
        public float eagleVisionFOV = 42f;
        public float fovLerpSpeed = 6.5f;

        [Header("Screen Shake")]
        public float maxShakeOffset = 0.55f;
        public float traumaDecay = 1.8f;

        private Transform target;
        private UnityEngine.Camera cachedCam;
        private Vector3 currentVelocity;
        private float trauma;
        private Vector3 lastTargetPos;

        private bool stanceSprinting;
        private bool stanceLowProfile;
        private bool stanceEagleVision;

        private void Awake()
        {
            cachedCam = GetComponent<UnityEngine.Camera>();
        }

        public void SetTarget(Transform newTarget, bool snapImmediately = false)
        {
            target = newTarget;
            if (target != null)
            {
                lastTargetPos = target.position;
                if (snapImmediately)
                {
                    transform.position = target.position + offset;
                    transform.LookAt(target.position + Vector3.up * 0.9f);
                }
            }
        }

        public void SetStanceState(bool sprinting, bool lowProfile, bool eagleVision)
        {
            stanceSprinting = sprinting;
            stanceLowProfile = lowProfile;
            stanceEagleVision = eagleVision;
        }

        public void AddShake(float amount)
        {
            trauma = Mathf.Clamp01(trauma + amount);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            // AC II dinamik FOV geçişi
            if (cachedCam != null)
            {
                float targetFov = stanceEagleVision ? eagleVisionFOV : (stanceSprinting ? sprintFOV : normalFOV);
                cachedCam.fieldOfView = Mathf.Lerp(cachedCam.fieldOfView, targetFov, Time.unscaledDeltaTime * fovLerpSpeed);
            }

            Vector3 delta = (target.position - lastTargetPos) / Mathf.Max(Time.deltaTime, 0.0001f);
            lastTargetPos = target.position;

            Vector3 stanceOffset = stanceLowProfile ? offset * 0.88f : offset;
            Vector3 lookAhead = Vector3.ClampMagnitude(new Vector3(delta.x, 0f, delta.z) * 0.24f, lookAheadDistance);
            Vector3 desiredPosition = target.position + stanceOffset + lookAhead;

            Vector3 smoothedPos = Vector3.SmoothDamp(transform.position, desiredPosition, ref currentVelocity, smoothTime);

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
            transform.LookAt(target.position + Vector3.up * 0.9f);
        }
    }
}
