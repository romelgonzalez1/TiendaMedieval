using UnityEngine;
using UnityEngine.InputSystem;

namespace TiendaMedieval
{
    /// <summary>Caminar (WASD, Shift para correr) y mirar con el mouse. De noche suelta el mouse para el menú.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        public Transform cameraPivot;
        public float walkSpeed = 3.5f;
        public float runSpeed = 5.5f;
        [Tooltip("Grados por píxel de movimiento del mouse.")]
        public float lookSensitivity = 0.12f;
        public float gravity = -20f;

        CharacterController controller;
        float pitch;
        float verticalSpeed;
        bool inMenu;

        void Awake() => controller = GetComponent<CharacterController>();

        void Start() => SetCursorLocked(true);

        void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null) return;

            // Resumen de la noche: el mouse queda libre para los botones del pedido.
            var shop = ShopManager.Instance;
            bool menuOpen = shop != null && shop.Phase == DayPhase.Summary;
            if (menuOpen)
            {
                if (!inMenu) SetCursorLocked(false);
                inMenu = true;
                return;
            }
            if (inMenu)
            {
                inMenu = false;
                SetCursorLocked(true);
            }

            if (keyboard.escapeKey.wasPressedThisFrame) SetCursorLocked(false);
            else if (mouse.leftButton.wasPressedThisFrame) SetCursorLocked(true);

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                Vector2 look = mouse.delta.ReadValue() * lookSensitivity;
                transform.Rotate(0f, look.x, 0f);
                pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
                cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            float x = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
            float z = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
            Vector3 move = transform.right * x + transform.forward * z;
            if (move.sqrMagnitude > 1f) move.Normalize();
            float speed = keyboard.leftShiftKey.isPressed ? runSpeed : walkSpeed;

            if (controller.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
            verticalSpeed += gravity * Time.deltaTime;

            controller.Move((move * speed + Vector3.up * verticalSpeed) * Time.deltaTime);
        }

        static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
