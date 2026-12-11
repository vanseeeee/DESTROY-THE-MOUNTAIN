using DestroyTheMountain.Mountain;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DestroyTheMountain.Player
{
    public sealed class PrototypePickaxe : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private float reach = 5f;
        [SerializeField] private float digRadius = 2.5f;
        [SerializeField] private float digStrength = 4f;
        [SerializeField] private float cooldown = .27f;
        private float nextDigAt;

        private void Awake() { if (!playerCamera) playerCamera = GetComponentInChildren<Camera>(); }

        private void Update()
        {
            if (Cursor.lockState != CursorLockMode.Locked || Mouse.current?.leftButton.isPressed != true ||
                Time.time < nextDigAt || !playerCamera) return;
            nextDigAt = Time.time + cooldown;
            if (Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward,
                out RaycastHit hit, reach) &&
                hit.collider.GetComponentInParent<DestructibleMountain>() is DestructibleMountain mountain)
            {
                mountain.ApplyDig(new DigCommand(hit.point, digRadius, digStrength));
            }
        }
    }
}
