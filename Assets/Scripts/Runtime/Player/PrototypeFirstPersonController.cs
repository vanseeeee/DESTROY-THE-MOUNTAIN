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
        internal float GroundPace
        {
            get
            {
                if (!controller || !controller.isGrounded) return 0;
                var velocity=controller.velocity;
                velocity.y=0;
                return Mathf.Clamp01(velocity.magnitude/8f);
            }
        }
        private CharacterController controller;
        private MiningPanel panel;
        [SerializeField] private float pitch = -24f;
        [SerializeField, Range(0, .05f)] private float impactMotion = .023f;
        private float verticalSpeed;
        private float impactAt = -1;
        private Vector3 eye;

        private void Awake()
        {
            home=transform.position;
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

        internal void FaceMountain()
        {
            transform.rotation=Quaternion.identity;
            pitch=-24f;
            if (playerCamera) playerCamera.transform.localRotation=Quaternion.Euler(pitch,0,0);
        }

        public void Kick() => impactAt = Time.time;

        private void LateUpdate()
        {
            if (!playerCamera) return;
            float t = Mathf.Clamp01((Time.time - impactAt) / .145f);
            float offset = impactMotion * (1 - t) * (1 - t) * Mathf.Cos(10 * t);
            playerCamera.transform.localPosition = eye + new Vector3(0, offset * .55f, -offset);
        }

        private Vector3 flightVelocity, home;
        private float returnHold;

        private void Fly(Keyboard keys,Vector3 horizontal)
        {
            if (Cursor.lockState!=CursorLockMode.Locked || keys==null) return;
            float dt=Time.deltaTime;
            returnHold=keys.gKey.isPressed ? returnHold+dt : 0;
            panel.RecallFraction=returnHold*.5f;
            if (returnHold>=2)
            {
                controller.enabled=false;
                transform.position=home;
                controller.enabled=true;
                Land();
                FaceMountain();
                panel.Notify("Возвращение на станцию");
                return;
            }
            if (keys.vKey.wasPressedThisFrame)
            {
                if (controller.isGrounded || Physics.Raycast(transform.position+Vector3.up*.25f,
                    Vector3.down,out _,1.3f)) { Land(); return; }
                panel.Notify("Для посадки снизься до земли · Ctrl");
            }
            float up=(keys.spaceKey.isPressed ? 1 : 0)-(keys.leftCtrlKey.isPressed ? 1 : 0);
            float speed=(keys.leftShiftKey.isPressed ? 35 : 18)+panel.LiftLevel*4;
            Vector3 target=horizontal*speed+Vector3.up*(up*speed);
            flightVelocity=Vector3.MoveTowards(flightVelocity,target,dt*72);
            Vector3 p=transform.position;
            Vector3 delta=flightVelocity*dt;
            // Keep the observer inside the valley, above the floor and below the journal ceiling.
            delta.x=Mathf.Clamp(p.x+delta.x,-550,550)-p.x;
            delta.z=Mathf.Clamp(p.z+delta.z,-550,550)-p.z;
            delta.y=Mathf.Clamp(p.y+delta.y,-2,655)-p.y;
            controller.Move(delta);
        }

        private void Land()
        {
            panel.Flying=false;
            panel.RecallFraction=returnHold=verticalSpeed=0;
            flightVelocity=Vector3.zero;
        }

        private void Update()
        {
            if (panel && panel.BlocksInput)
            {
                if (panel.Flying) { flightVelocity=Vector3.zero; returnHold=panel.RecallFraction=0; }
                return;
            }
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
            var keys=Keyboard.current;
            if (panel && panel.Flying) { Fly(keys,horizontal); return; }
            if (panel && panel.CanFly && Cursor.lockState==CursorLockMode.Locked && keys?.vKey.wasPressedThisFrame==true)
            {
                panel.Flying=true;
                panel.Charge=1;
                controller.Move(Vector3.up*.45f);
                flightVelocity=Vector3.up*12;
                verticalSpeed=0;
                return;
            }
            float speed = Keyboard.current?.leftShiftKey.isPressed == true ? sprintSpeed : walkSpeed;
            if (panel) speed *= panel.MovementFactor;
            if (controller.isGrounded && verticalSpeed < 0f) verticalSpeed = -2f;
            if (controller.isGrounded && Keyboard.current?.spaceKey.wasPressedThisFrame == true)
                verticalSpeed = Mathf.Sqrt(jumpHeight * (panel ? panel.JumpFactor : 1f) * -2f * Physics.gravity.y);
            verticalSpeed += Physics.gravity.y * Time.deltaTime;
            controller.Move((horizontal * speed + Vector3.up * verticalSpeed) * Time.deltaTime);
        }
    }
}
