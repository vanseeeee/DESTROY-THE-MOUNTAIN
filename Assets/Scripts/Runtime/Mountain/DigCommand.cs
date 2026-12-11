using UnityEngine;

namespace DestroyTheMountain.Mountain
{
    /// <summary>Deterministic world-space operation to replay on host/clients later.</summary>
    public readonly struct DigCommand
    {
        public readonly Vector3 Center;
        public readonly float Radius;
        public readonly float Strength;

        public DigCommand(Vector3 center, float radius, float strength)
        {
            Center = center;
            Radius = Mathf.Max(0.05f, radius);
            Strength = Mathf.Max(0f, strength);
        }
    }
}
