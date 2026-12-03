using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GtaCity
{
    /// <summary>
    /// On-screen Mobile Touch Controls (virtual thumbstick, camera drag area, and GTA action buttons).
    /// Toggleable anytime with [M] or HUD button.
    /// </summary>
    public class MobileTouchControls : MonoBehaviour
    {
        public static bool IsTouchUiVisible { get; private set; }

        private GameObject _controlsRoot;
        private Text _toggleLabel;

        public void BuildUI(Transform canvasTransform)
        {
            // Small toggle pill in top-left below mission box
            var toggleGo = CreateActionButton(canvasTransform, "ToggleTouchBtn", "TOUCH UI: OFF [M]",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(92f, -155f), new Vector2(150f, 30f),
                new Color(0.1f, 0.12f, 0.15f, 0.78f), 11, out _toggleLabel);
            toggleGo.GetComponent<Button>().onClick.AddListener(ToggleTouchUI);

            _controlsRoot = new GameObject("TouchControlsLayer", typeof(RectTransform));
            _controlsRoot.transform.SetParent(canvasTransform, false);
            var rootRt = _controlsRoot.GetComponent<RectTransform>();
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // Right-side invisible look-drag pad (behind buttons)
            var lookPad = GameUtils.CreateUIImage(_controlsRoot.transform, "LookDragPad", new Color(0f, 0f, 0f, 0f),
                new Vector2(0.45f, 0f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            lookPad.rectTransform.offsetMin = Vector2.zero;
            lookPad.rectTransform.offsetMax = Vector2.zero;
            lookPad.gameObject.AddComponent<TouchLookPad>();

            // Left Virtual Joystick (above minimap area)
            var joyBg = GameUtils.CreateUIImage(_controlsRoot.transform, "VirtualJoystick", new Color(1f, 1f, 1f, 0.16f),
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(115f, 255f), new Vector2(140f, 140f));
            var joyHandle = GameUtils.CreateUIImage(joyBg.transform, "Handle", new Color(1f, 1f, 1f, 0.55f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f));
            var joyComp = joyBg.gameObject.AddComponent<VirtualJoystick>();
            joyComp.Setup(joyHandle.rectTransform, 52f);

            // Right-side GTA Action Buttons
            AddHoldOrClickBtn("ATTACK / FIRE", new Vector2(-95f, 145f), new Vector2(98f, 64f), new Color(0.85f, 0.22f, 0.22f, 0.8f),
                () => GameInput.Instance?.QueueTouchAttack(),
                held => { if (GameInput.Instance != null) GameInput.Instance.SetTouchAttackHeld(held); });

            AddClickBtn("CAR / SNATCH", new Vector2(-95f, 225f), new Vector2(110f, 48f), new Color(0.95f, 0.65f, 0.12f, 0.85f),
                () => GameInput.Instance?.QueueTouchInteract());

            AddClickBtn("JUMP", new Vector2(-210f, 130f), new Vector2(82f, 48f), new Color(0.25f, 0.55f, 0.9f, 0.8f),
                () => GameInput.Instance?.QueueTouchJump());

            AddHoldBtn("SPRINT / BRAKE", new Vector2(-210f, 190f), new Vector2(96f, 44f), new Color(0.22f, 0.72f, 0.45f, 0.8f),
                held =>
                {
                    if (GameInput.Instance != null)
                    {
                        GameInput.Instance.TouchSprint = held;
                        GameInput.Instance.TouchBrake = held;
                    }
                });

            AddClickBtn("GUN / FIST", new Vector2(-210f, 248f), new Vector2(92f, 42f), new Color(0.35f, 0.35f, 0.42f, 0.85f),
                () => GameInput.Instance?.QueueTouchCycleWeapon());

            AddHoldBtn("AIM", new Vector2(-95f, 286f), new Vector2(80f, 40f), new Color(0.42f, 0.42f, 0.50f, 0.85f),
                held => { if (GameInput.Instance != null) GameInput.Instance.TouchAim = held; });

            bool startVisible = Touchscreen.current != null && Application.isMobilePlatform;
            SetTouchUIVisible(startVisible);
        }

        private void Update()
        {
            if (GameInput.Instance != null && GameInput.Instance.ToggleTouchPressed)
                ToggleTouchUI();
        }

        public void ToggleTouchUI()
        {
            SetTouchUIVisible(!IsTouchUiVisible);
        }

        public void SetTouchUIVisible(bool visible)
        {
            IsTouchUiVisible = visible;
            if (_controlsRoot != null)
                _controlsRoot.SetActive(visible);
            if (_toggleLabel != null)
                _toggleLabel.text = visible ? "TOUCH UI: ON [M]" : "TOUCH UI: OFF [M]";
            if (GameInput.Instance != null)
                GameInput.Instance.SetCursorLock(!visible);
        }

        private void AddClickBtn(string label, Vector2 anchoredPos, Vector2 size, Color bgColor, System.Action onClick)
        {
            var go = CreateActionButton(_controlsRoot.transform, label, label,
                new Vector2(1f, 0f), new Vector2(1f, 0f), anchoredPos, size, bgColor, 12, out _);
            go.GetComponent<Button>().onClick.AddListener(() => onClick?.Invoke());
        }

        private void AddHoldBtn(string label, Vector2 anchoredPos, Vector2 size, Color bgColor, System.Action<bool> onHoldChanged)
        {
            var go = CreateActionButton(_controlsRoot.transform, label, label,
                new Vector2(1f, 0f), new Vector2(1f, 0f), anchoredPos, size, bgColor, 11, out _);
            var hold = go.AddComponent<HoldButtonHandler>();
            hold.OnHoldChanged = onHoldChanged;
        }

        private void AddHoldOrClickBtn(string label, Vector2 anchoredPos, Vector2 size, Color bgColor, System.Action onDown, System.Action<bool> onHoldChanged)
        {
            var go = CreateActionButton(_controlsRoot.transform, label, label,
                new Vector2(1f, 0f), new Vector2(1f, 0f), anchoredPos, size, bgColor, 12, out _);
            var hold = go.AddComponent<HoldButtonHandler>();
            hold.OnDown = onDown;
            hold.OnHoldChanged = onHoldChanged;
        }

        private static GameObject CreateActionButton(
            Transform parent, string name, string label,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size,
            Color color, int fontSize, out Text txt)
        {
            var img = GameUtils.CreateUIImage(parent, name, color, anchorMin, anchorMax, pos, size);
            img.gameObject.AddComponent<Button>();
            txt = GameUtils.CreateUIText(img.transform, "Text", label, fontSize, TextAnchor.MiddleCenter,
                Color.white, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return img.gameObject;
        }

        private class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            private RectTransform _bg;
            private RectTransform _handle;
            private float _radius;

            public void Setup(RectTransform handle, float radius)
            {
                _bg = GetComponent<RectTransform>();
                _handle = handle;
                _radius = radius;
            }

            public void OnPointerDown(PointerEventData eventData) => OnDrag(eventData);

            public void OnDrag(PointerEventData eventData)
            {
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_bg, eventData.position, eventData.pressEventCamera, out Vector2 local))
                {
                    Vector2 clamped = Vector2.ClampMagnitude(local, _radius);
                    _handle.anchoredPosition = clamped;
                    if (GameInput.Instance != null)
                        GameInput.Instance.TouchMove = clamped / _radius;
                }
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                _handle.anchoredPosition = Vector2.zero;
                if (GameInput.Instance != null)
                    GameInput.Instance.TouchMove = Vector2.zero;
            }
        }

        private class TouchLookPad : MonoBehaviour, IDragHandler
        {
            public void OnDrag(PointerEventData eventData)
            {
                if (GameInput.Instance != null)
                    GameInput.Instance.TouchLookDelta += eventData.delta;
            }
        }

        private class HoldButtonHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
        {
            public System.Action OnDown;
            public System.Action<bool> OnHoldChanged;

            public void OnPointerDown(PointerEventData eventData)
            {
                OnDown?.Invoke();
                OnHoldChanged?.Invoke(true);
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                OnHoldChanged?.Invoke(false);
            }
        }
    }
}
