using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace AstroScout
{
    // One place that merges keyboard, mouse, gamepad and on-screen touch controls.
    public static class GameInput
    {
        // written by on-screen controls (UI)
        public static Vector2 UIStick;
        public static bool UIJumpHeld, UIJumpTap, UIScanTap;
        public static Vector2 UICamDelta;
        public static float UIZoom;

        // written by the dev bridge (editor tests)
        public static Vector2 DevStick; public static float DevStickUntil;
        public static float DevJumpUntil; public static bool DevJumpTap, DevScanTap;

        // read by the game
        public static Vector2 Move;
        public static bool Run, JumpHeld, JumpDown, ScanDown, PauseDown, MapDown, ConfirmDown;
        public static Vector2 CamDelta;
        public static float Zoom;
        public static bool TouchMode;
        static bool jumpWasHeld;

        public static void Init()
        {
            TouchMode = Application.isMobilePlatform;
        }

        public static void Update()
        {
            Vector2 move = Vector2.zero; bool run = false, jump = false, scan = false, pause = false, map = false, confirm = false;
            Vector2 cam = Vector2.zero; float zoom = 0f;
            float dt = Time.unscaledDeltaTime;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1;
                run |= kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                jump |= kb.spaceKey.isPressed;
                scan |= kb.eKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame;
                pause |= kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame;
                map |= kb.mKey.wasPressedThisFrame;
                confirm |= kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
                if (move.sqrMagnitude > 0 || kb.spaceKey.wasPressedThisFrame) TouchMode = false;
                if (kb.qKey.isPressed) cam.x -= 90f * dt;
                if (kb.rKey.isPressed) cam.x += 90f * dt;
            }
            var ms = Mouse.current;
            if (ms != null)
            {
                float sc = ms.scroll.ReadValue().y;
                if (Mathf.Abs(sc) > 0.01f) zoom -= Mathf.Clamp(sc, -240f, 240f) / 120f * 0.12f;
                if (ms.rightButton.isPressed) cam += ms.delta.ReadValue() * 0.25f;
            }
            var gp = Gamepad.current;
            if (gp != null)
            {
                Vector2 ls = gp.leftStick.ReadValue();
                if (ls.sqrMagnitude > 0.04f) { move += ls; TouchMode = false; }
                Vector2 rs = gp.rightStick.ReadValue();
                if (rs.sqrMagnitude > 0.04f) cam += new Vector2(rs.x, -rs.y) * 160f * dt;
                jump |= gp.buttonSouth.isPressed;
                scan |= gp.buttonWest.wasPressedThisFrame;
                run |= gp.leftStickButton.isPressed || gp.rightTrigger.ReadValue() > 0.5f;
                pause |= gp.startButton.wasPressedThisFrame;
                confirm |= gp.buttonSouth.wasPressedThisFrame;
                zoom += (gp.leftShoulder.isPressed ? 1f : 0f) * dt - (gp.rightShoulder.isPressed ? 1f : 0f) * dt;
            }
            var ts = Touchscreen.current;
            if (ts != null && ts.primaryTouch.press.isPressed) TouchMode = true;
#else
            move.x = Input.GetAxisRaw("Horizontal"); move.y = Input.GetAxisRaw("Vertical");
            run = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            jump = Input.GetKey(KeyCode.Space);
            scan = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F);
            pause = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P);
            map = Input.GetKeyDown(KeyCode.M);
            confirm = Input.GetKeyDown(KeyCode.Return);
            zoom -= Input.mouseScrollDelta.y * 0.12f;
            if (Input.GetMouseButton(1)) cam += new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 6f;
            if (Input.touchCount > 0) TouchMode = true;
            if (move.sqrMagnitude > 0) TouchMode = false;
#endif
            // on-screen controls
            if (UIStick.sqrMagnitude > 0.0001f)
            {
                move += UIStick;
                if (UIStick.magnitude > 0.92f) run = true;
            }
            jump |= UIJumpHeld;
            scan |= UIScanTap;
            cam += UICamDelta; zoom += UIZoom;

            // dev bridge
            if (Time.unscaledTime < DevStickUntil) move += DevStick;
            if (Time.unscaledTime < DevJumpUntil) jump = true;
            bool devJumpTap = DevJumpTap; DevJumpTap = false;
            if (DevScanTap) { scan = true; DevScanTap = false; }

            Move = Vector2.ClampMagnitude(move, 1f);
            Run = run;
            JumpDown = (jump && !jumpWasHeld) || UIJumpTap || devJumpTap;
            JumpHeld = jump || devJumpTap;
            jumpWasHeld = jump;
            ScanDown = scan; PauseDown = pause; MapDown = map; ConfirmDown = confirm;
            CamDelta = cam; Zoom = zoom;

            UIJumpTap = false; UIScanTap = false; UICamDelta = Vector2.zero; UIZoom = 0f;
        }
    }
}
