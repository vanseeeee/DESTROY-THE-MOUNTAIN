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
        private CharacterController controller;
        [SerializeField] private float pitch = -14f;
        private float verticalSpeed;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (!playerCamera) playerCamera = GetComponentInChildren<Camera>();
            if (playerCamera) playerCamera.nearClipPlane = .03f;
            controller.radius = Mathf.Max(controller.radius, .4f);
            Cursor.lockState = CursorLockMode.Locked;
        }

        private void Update()
        {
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
