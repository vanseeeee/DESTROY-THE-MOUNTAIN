using UnityEngine;
using UnityEngine.InputSystem;

namespace DestroyTheMountain.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PrototypeFirstPersonController : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private float walkSpeed = 5f;
        [SerializeField] private float sprintSpeed = 8f;
        [SerializeField] private float mouseSensitivity = 1.8f;
        [SerializeField] private float jumpHeight = 1.2f;
        internal float Sensitivity { get => mouseSensitivity; set => mouseSensitivity=value; }
        private CharacterController controller;
        private MiningPanel panel;
        [SerializeField] private float pitch = -24f;
        [SerializeField, Range(0, .05f)] private float impactMotion = .023f;
        private float verticalSpeed;
        private float impactAt = -1;
        private Vector3 eye;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            panel = GetComponent<MiningPanel>();
            if (!playerCamera) playerCamera = GetComponentInChildren<Camera>();
            if (playerCamera)
            {
                playerCamera.nearClipPlane = .03f;
                eye = playerCamera.transform.localPosition;
            }
            controller.radius = Mathf.Max(controller.radius, .4f);
            Cursor.lockState = CursorLockMode.Locked;
        }

        public void Kick() => impactAt = Time.time;

        private void LateUpdate()
        {
            if (!playerCamera) return;
            float t = Mathf.Clamp01((Time.time - impactAt) / .145f);
            float offset = impactMotion * (1 - t) * (1 - t) * Mathf.Cos(10 * t);
            playerCamera.transform.localPosition = eye + new Vector3(0, offset * .55f, -offset);
        }

        private void Update()
        {
            if (panel && panel.BlocksInput) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) Cursor.lockState = CursorLockMode.None;
            if (Mouse.current?.leftButton.wasPressedThisFrame == true && Cursor.lockState != CursorLockMode.Locked)
                Cursor.lockState = CursorLockMode.Locked;
            if (Cursor.lockState == CursorLockMode.Locked && playerCamera)
            {
                transform.Rotate(Vector3.up, (Mouse.current?.delta.ReadValue().x ?? 0f) * mouseSensitivity * .05f);
                pitch = Mathf.Clamp(pitch - (Mouse.current?.delta.ReadValue().y ?? 0f) * mouseSensitivity * .05f, -85f, 85f);
                playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            }

            Vector3 horizontal = transform.TransformDirection(new Vector3(((Keyboard.current?.dKey.isPressed == true ? 1f : 0f) - (Keyboard.current?.aKey.isPressed == true ? 1f : 0f)), 0f,
                ((Keyboard.current?.wKey.isPressed == true ? 1f : 0f) - (Keyboard.current?.sKey.isPressed == true ? 1f : 0f))).normalized);
            float speed = Keyboard.current?.leftShiftKey.isPressed == true ? sprintSpeed : walkSpeed;
            if (controller.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
            if (controller.isGrounded && Keyboard.current?.spaceKey.wasPressedThisFrame == true)
                verticalSpeed = Mathf.Sqrt(jumpHeight * -2f * Physics.gravity.y);
            verticalSpeed += Physics.gravity.y * Time.deltaTime;
            controller.Move((horizontal * speed + Vector3.up * verticalSpeed) * Time.deltaTime);
        }
    }
}
