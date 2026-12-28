using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Aetheria.Player;

namespace Aetheria.UI
{
    /// <summary>
    /// Mobil ve dokunmatik ekranlar için isteğe bağlı açılıp kapatılabilir sanal analog (thumbstick)
    /// ve anlık tepkili Dash butonu yöneticisi. Klavye girişiyle çakışmadan çalışır.
    /// </summary>
    public class MobileTouchControls : MonoBehaviour
    {
        public static MobileTouchControls Instance { get; private set; }

        [Header("UI Referansları")]
        public GameObject controlsRoot;
        public VirtualThumbstick thumbstick;
        public TouchActionButton dashButton;
        public Text toggleButtonLabel;

        [Header("Görünürlük")]
        public bool showOnDesktopByDefault = false;

        public bool IsVisible { get; private set; }

        private PlayerController targetPlayer;
        private bool dashPending;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            if (dashButton != null)
            {
                dashButton.OnPressed += HandleDashPressed;
            }

            bool initialVisible = Application.isMobilePlatform || Input.touchSupported || showOnDesktopByDefault;
            SetControlsVisible(initialVisible);
        }

        private void OnDestroy()
        {
            if (dashButton != null)
            {
                dashButton.OnPressed -= HandleDashPressed;
            }
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnDisable()
        {
            ResetExternalInput();
        }

        public void SetTargetPlayer(PlayerController player)
        {
            if (targetPlayer != null && targetPlayer != player)
            {
                targetPlayer.SetExternalInput(Vector2.zero, false);
            }
            targetPlayer = player;
            dashPending = false;
        }

        public void ToggleControls()
        {
            SetControlsVisible(!IsVisible);
        }

        public void SetControlsVisible(bool visible)
        {
            IsVisible = visible;
            if (controlsRoot != null)
            {
                controlsRoot.SetActive(visible);
            }

            if (toggleButtonLabel != null)
            {
                toggleButtonLabel.text = visible ? "DOKUNMATİK: AÇIK" : "DOKUNMATİK: KAPALI";
            }

            if (!visible)
            {
                ResetExternalInput();
            }
        }

        private void HandleDashPressed()
        {
            if (!IsVisible) return;
            dashPending = true;
        }

        private void Update()
        {
            if (!IsVisible) return;

            if (targetPlayer == null)
            {
                targetPlayer = FindFirstObjectByType<PlayerController>();
                if (targetPlayer == null) return;
            }

            Vector2 move = thumbstick != null ? thumbstick.Direction : Vector2.zero;
            targetPlayer.SetExternalInput(move, dashPending);
            dashPending = false;
        }

        private void ResetExternalInput()
        {
            dashPending = false;
            if (thumbstick != null)
            {
                thumbstick.ResetStick();
            }
            if (targetPlayer != null)
            {
                targetPlayer.SetExternalInput(Vector2.zero, false);
            }
        }
    }

    /// <summary>
    /// Sürüklenebilir sanal başparmak çubuğu (virtual thumbstick).
    /// </summary>
    public class VirtualThumbstick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform background;
        public RectTransform handle;
        public float maxRadius = 64f;

        public Vector2 Direction { get; private set; }

        private void OnDisable()
        {
            ResetStick();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            OnDrag(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            RectTransform targetRect = background != null ? background : transform as RectTransform;
            if (targetRect == null) return;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                targetRect,
                eventData.position,
                eventData.pressEventCamera,
                out Vector2 localPoint))
            {
                float radius = Mathf.Max(10f, maxRadius);
                Vector2 clamped = Vector2.ClampMagnitude(localPoint, radius);
                Direction = clamped / radius;

                if (handle != null)
                {
                    handle.anchoredPosition = clamped;
                }
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ResetStick();
        }

        public void ResetStick()
        {
            Direction = Vector2.zero;
            if (handle != null)
            {
                handle.anchoredPosition = Vector2.zero;
            }
        }
    }

    /// <summary>
    /// Dokunulduğu anda (PointerDown) tetiklenen sıfır gecikmeli aksiyon butonu.
    /// </summary>
    public class TouchActionButton : MonoBehaviour, IPointerDownHandler
    {
        public event Action OnPressed;

        public void OnPointerDown(PointerEventData eventData)
        {
            OnPressed?.Invoke();
        }
    }
}
