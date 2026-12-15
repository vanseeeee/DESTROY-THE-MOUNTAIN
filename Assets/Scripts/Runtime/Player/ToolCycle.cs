using UnityEngine;

namespace DestroyTheMountain.Player
{
    // One timing source for pose, contact and sound. No catch-up bursts after a slow frame.
    internal sealed class ToolCycle
    {
        public HandTool Selected { get; private set; }
        public bool Running { get; private set; }
        public float Phase { get; private set; } = 1;
        public float Lower { get; private set; }
        public bool Started { get; private set; }
        private HandTool requested;
        private float switchAt = -1;
        private float start, duration;
        private bool pending;

        private static readonly float[] Radii = { 1,1.34f,1.78f,2.38f,3.18f,4.35f };
        private static readonly float[] Periods = { .27f,.19f,.15f,.175f,.21f,.31f };
        public ToolCycle(HandTool tool=HandTool.Pick) => Selected=requested=tool;
        internal float BasePeriod => Periods[(int)Selected];
        public float Radius => Radii[(int)Selected];
        public float Strength => Radius*Radius;
        public float Advance => Selected==HandTool.Corer ? 2.8f : Selected==HandTool.Auger ? .72f : 0;
        public float Reach => Selected switch
        {
            HandTool.Corer => 9, HandTool.Plasma => 24, HandTool.Resonator => 31,
            HandTool.Auger => 7, _ => 5
        };

        public void Cancel()
        {
            requested = Selected;
            switchAt = -1;
            Lower = 0;
            pending = Started = Running = false;
            Phase = 1;
        }

        public bool Tick(float now, bool held, float scroll, int slot, float pickPeriod, float speed)
        {
            Started = false;
            if (slot >= 0 && slot < Radii.Length) requested = (HandTool)slot;
            else if (scroll != 0) requested = (HandTool)(((int)requested + (scroll > 0 ? Radii.Length-1 : 1)) % Radii.Length);
            if (requested != Selected && switchAt < 0) switchAt = now;
            if (switchAt >= 0)
            {
                Running = pending = false;
                Phase = 1;
                float t = (now-switchAt)/.24f;
                Lower = Mathf.Sin(Mathf.Clamp01(t)*Mathf.PI);
                if (t >= .5f) Selected = requested;
                if (t < 1) return false;
                Lower = 0;
                switchAt = -1;
            }
            Running = held && Selected != HandTool.Pick;
            if (Phase < 1) Phase = Mathf.Clamp01((now-start)/duration);
            if (pending && Phase >= .55f)
            {
                pending = false;
                Phase = .55f;
                return true;
            }
            if (!held || Phase < 1) return false;
            Started = true;
            start = now;
            float period = Selected == HandTool.Pick ? pickPeriod : Periods[(int)Selected];
            duration = Mathf.Max(.055f,period/Mathf.Max(1,speed));
            Phase = 0;
            pending = Selected == HandTool.Pick;
            return !pending;
        }
    }
}
