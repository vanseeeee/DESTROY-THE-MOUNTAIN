using UnityEngine;

namespace DestroyTheMountain.Player
{
    // Baked meshes keep the instruments in the cab when the driver looks around.
    public sealed class CrawlerCab : MonoBehaviour
    {
        [SerializeField] private Transform leftStick, rightStick, rotorGauge, loadGauge;
        [SerializeField] private MeshFilter tens, units;
        [SerializeField] private Mesh[] digits;
        private int displayed = -1;
        private float left, right;

        public void Refresh(float metresPerSecond, float spin, float fill, float throttle, float turn, float dt)
        {
            int kmh = Mathf.Clamp(Mathf.RoundToInt(metresPerSecond*3.6f),0,99);
            if (kmh != displayed)
            {
                tens.sharedMesh = digits[kmh/10];
                units.sharedMesh = digits[kmh%10];
                displayed = kmh;
            }
            rotorGauge.localRotation = Angle(spin);
            loadGauge.localRotation = Angle(fill);
            left = Mathf.MoveTowards(left,Mathf.Clamp(throttle+turn,-1,1),dt*7);
            right = Mathf.MoveTowards(right,Mathf.Clamp(throttle-turn,-1,1),dt*7);
            leftStick.localRotation = Quaternion.Euler(left*12,0,0);
            rightStick.localRotation = Quaternion.Euler(right*12,0,0);
        }

        private static Quaternion Angle(float fraction) =>
            Quaternion.Euler(0,0,210-240*Mathf.Clamp01(fraction));
    }
}
