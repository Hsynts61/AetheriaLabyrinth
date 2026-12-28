using UnityEngine;

namespace Aetheria.Maze
{
    /// <summary>
    /// HD-2D (Octopath / Cult of the Lamb tarzı) karakter billboard kontrolcüsü.
    /// El çizimi şeffaf PNG karakteri her zaman kameraya dönük tutar, hareket yönüne göre
    /// sağa/sola çevirir ve yürürken/süzülürken canlı nefes & zıplama (squash-stretch) animasyonu uygular.
    /// </summary>
    public class SpriteBillboard : MonoBehaviour
    {
        public float baseWidth = 2.1f;
        public float baseHeight = 2.1f;
        public bool isFloating = false;
        public float bobSpeed = 9f;
        public float bobAmplitude = 0.08f;

        private float facingSign = 1f;
        private float currentSpeedNormalized = 0f;
        private float animOffset;

        private void Awake()
        {
            animOffset = Random.Range(0f, 10f);
        }

        public void SetMotion(Vector3 velocity, float maxSpeed)
        {
            if (Mathf.Abs(velocity.x) > 0.15f)
            {
                facingSign = velocity.x < 0f ? -1f : 1f;
            }
            float planarSpeed = new Vector2(velocity.x, velocity.z).magnitude;
            currentSpeedNormalized = Mathf.Clamp01(planarSpeed / Mathf.Max(0.1f, maxSpeed));
        }

        private void LateUpdate()
        {
            UnityEngine.Camera cam = UnityEngine.Camera.main;
            if (cam != null)
            {
                // Kameraya yumuşak HD-2D hizalama
                transform.rotation = cam.transform.rotation;
            }

            float t = Time.time + animOffset;
            float yOffset;
            float tiltZ = 0f;
            float stretchY = 1f;

            if (isFloating)
            {
                yOffset = Mathf.Sin(t * 2.8f) * 0.14f;
                tiltZ = Mathf.Sin(t * 2.1f) * 3.5f;
            }
            else if (currentSpeedNormalized > 0.08f)
            {
                float step = Mathf.Sin(t * bobSpeed);
                yOffset = Mathf.Abs(step) * bobAmplitude * currentSpeedNormalized;
                tiltZ = step * 5.5f * currentSpeedNormalized;
                stretchY = 1f + Mathf.Abs(step) * 0.045f;
            }
            else
            {
                yOffset = 0f;
                stretchY = 1f + Mathf.Sin(t * 2.4f) * 0.02f;
            }

            Vector3 lp = transform.localPosition;
            lp.y = baseHeight * 0.48f + yOffset;
            transform.localPosition = lp;

            transform.localScale = new Vector3(
                baseWidth * facingSign * (2f - stretchY),
                baseHeight * stretchY,
                1f
            );

            if (Mathf.Abs(tiltZ) > 0.01f)
            {
                transform.Rotate(0f, 0f, tiltZ, Space.Self);
            }
        }
    }
}
