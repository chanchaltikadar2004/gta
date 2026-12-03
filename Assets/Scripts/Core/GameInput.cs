using UnityEngine;
using UnityEngine.InputSystem;

namespace GtaCity
{
    /// <summary>
    /// Centralized input wrapper using Unity's New Input System (Keyboard/Mouse/Gamepad)
    /// combined seamlessly with on-screen Mobile Touch Controls.
    /// </summary>
    public class GameInput : MonoBehaviour
    {
        public static GameInput Instance { get; private set; }

        public Vector2 MoveInput { get; private set; }
        public Vector2 LookInput { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool AimHeld { get; private set; }
        public bool BrakeHeld { get; private set; }

        public bool JumpPressed { get; private set; }
        public bool AttackPressed { get; private set; }
        public bool AttackHeld { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool ReloadPressed { get; private set; }
        public bool ToggleTouchPressed { get; private set; }
        public bool ToggleCursorPressed { get; private set; }
        public int WeaponSwitchSlot { get; private set; } // 0 = none, 1 = fist, 2 = pistol
        public bool CycleWeaponPressed { get; private set; }

        // Mobile touch virtual inputs fed by MobileTouchControls
        [HideInInspector] public Vector2 TouchMove;
        [HideInInspector] public Vector2 TouchLookDelta;
        [HideInInspector] public bool TouchSprint;
        [HideInInspector] public bool TouchAim;
        [HideInInspector] public bool TouchBrake;
        private bool _touchJumpQueued;
        private bool _touchAttackQueued;
        private bool _touchAttackHeld;
        private bool _touchInteractQueued;
        private bool _touchCycleWeaponQueued;
        private bool _touchReloadQueued;

        public bool CursorLocked { get; private set; }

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
            bool isTouchDevice = Touchscreen.current != null && Application.isMobilePlatform;
            SetCursorLock(!isTouchDevice);
        }

        public void SetCursorLock(bool locked)
        {
            CursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void QueueTouchJump() => _touchJumpQueued = true;
        public void QueueTouchAttack() => _touchAttackQueued = true;
        public void SetTouchAttackHeld(bool held) => _touchAttackHeld = held;
        public void QueueTouchInteract() => _touchInteractQueued = true;
        public void QueueTouchCycleWeapon() => _touchCycleWeaponQueued = true;
        public void QueueTouchReload() => _touchReloadQueued = true;

        private void Update()
        {
            Vector2 move = Vector2.zero;
            Vector2 look = Vector2.zero;

            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var gamepad = Gamepad.current;

            bool sprint = TouchSprint;
            bool aim = TouchAim;
            bool brake = TouchBrake;

            bool jumpPressed = _touchJumpQueued;
            bool attackPressed = _touchAttackQueued;
            bool attackHeld = _touchAttackHeld;
            bool interactPressed = _touchInteractQueued;
            bool reloadPressed = _touchReloadQueued;
            bool toggleTouchPressed = false;
            bool toggleCursorPressed = false;
            int weaponSlot = 0;
            bool cycleWeapon = _touchCycleWeaponQueued;

            _touchJumpQueued = false;
            _touchAttackQueued = false;
            _touchInteractQueued = false;
            _touchCycleWeaponQueued = false;
            _touchReloadQueued = false;

            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;

                sprint |= kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                brake |= kb.spaceKey.isPressed;

                jumpPressed |= kb.spaceKey.wasPressedThisFrame;
                attackPressed |= kb.jKey.wasPressedThisFrame;
                attackHeld |= kb.jKey.isPressed;
                interactPressed |= kb.fKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame;
                reloadPressed |= kb.rKey.wasPressedThisFrame;
                toggleTouchPressed |= kb.mKey.wasPressedThisFrame;
                toggleCursorPressed |= kb.tabKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame;

                if (kb.digit1Key.wasPressedThisFrame) weaponSlot = 1;
                if (kb.digit2Key.wasPressedThisFrame) weaponSlot = 2;
                if (kb.qKey.wasPressedThisFrame) cycleWeapon = true;
            }

            if (mouse != null)
            {
                if (CursorLocked)
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    look += delta * 0.14f;
                }

                // Do not fire when clicking UI while cursor is unlocked
                bool pointerOverUi = UnityEngine.EventSystems.EventSystem.current != null &&
                                     UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
                bool allowMouseClick = CursorLocked || (Touchscreen.current == null && !pointerOverUi);
                if (allowMouseClick)
                {
                    if (mouse.leftButton.wasPressedThisFrame)
                    {
                        if (!CursorLocked && !MobileTouchControls.IsTouchUiVisible)
                            SetCursorLock(true);
                        attackPressed = true;
                    }
                    attackHeld |= mouse.leftButton.isPressed;
                }

                aim |= mouse.rightButton.isPressed;

                float scrollY = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.1f)
                    cycleWeapon = true;
            }

            if (gamepad != null)
            {
                Vector2 ls = gamepad.leftStick.ReadValue();
                if (ls.sqrMagnitude > 0.04f) move += ls;

                Vector2 rs = gamepad.rightStick.ReadValue();
                if (rs.sqrMagnitude > 0.04f) look += rs * 1.8f;

                sprint |= gamepad.leftStickButton.isPressed || gamepad.buttonEast.isPressed;
                aim |= gamepad.leftTrigger.ReadValue() > 0.35f;
                brake |= gamepad.buttonSouth.isPressed;
                jumpPressed |= gamepad.buttonSouth.wasPressedThisFrame;
                attackPressed |= gamepad.rightTrigger.wasPressedThisFrame || gamepad.buttonWest.wasPressedThisFrame;
                attackHeld |= gamepad.rightTrigger.ReadValue() > 0.35f || gamepad.buttonWest.isPressed;
                interactPressed |= gamepad.buttonNorth.wasPressedThisFrame;
                reloadPressed |= gamepad.buttonWest.wasPressedThisFrame;
            }

            if (TouchMove.sqrMagnitude > 0.001f)
                move += TouchMove;

            if (TouchLookDelta.sqrMagnitude > 0.0001f)
            {
                look += TouchLookDelta * 0.25f;
                TouchLookDelta = Vector2.zero;
            }

            if (move.sqrMagnitude > 1f)
                move.Normalize();

            if (toggleCursorPressed)
                SetCursorLock(!CursorLocked);

            MoveInput = move;
            LookInput = look;
            SprintHeld = sprint;
            AimHeld = aim;
            BrakeHeld = brake;

            JumpPressed = jumpPressed;
            AttackPressed = attackPressed;
            AttackHeld = attackHeld;
            InteractPressed = interactPressed;
            ReloadPressed = reloadPressed;
            ToggleTouchPressed = toggleTouchPressed;
            ToggleCursorPressed = toggleCursorPressed;
            WeaponSwitchSlot = weaponSlot;
            CycleWeaponPressed = cycleWeapon;
        }
    }
}
