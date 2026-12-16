using UnityEngine;

namespace DestroyTheMountain.Mountain
{
    // One directional light. UTC keeps the valley in phase across LAN clients
    // without adding time packets or changing the save format.
    [RequireComponent(typeof(Light))]
    public sealed class ValleyClock : MonoBehaviour
    {
        [SerializeField, Range(5f,120f)] private float cycleMinutes=30;
        private static readonly int Atmosphere=Shader.PropertyToID("_DTMAtmosphere");
        internal static float Night { get; private set; }
        private Light key;
        private Color fog,ambient,originalColor;
        private float originalIntensity;
        private Quaternion orientation;

        private void OnEnable()
        {
            key=GetComponent<Light>();
            fog=RenderSettings.fogColor;
            ambient=RenderSettings.ambientLight;
            originalColor=key.color;
            originalIntensity=key.intensity;
            orientation=transform.rotation;
            Update();
        }

        private void Update()
        {
            double minutes=System.DateTime.UtcNow.Ticks/(double)System.TimeSpan.TicksPerMinute;
            float phase=(float)(minutes%cycleMinutes/cycleMinutes);
            float angle=phase*2*Mathf.PI;
            float altitude=.33f+.64f*Mathf.Cos(angle);
            float night=1-Mathf.SmoothStep(0,1,(altitude+.15f)/.22f);
            Night=night;
            float dusk=(1-night)*(1-Mathf.SmoothStep(0,1,(altitude-.02f)/.44f));
            float elevation=6+Mathf.Abs(altitude)*55;
            float azimuth=-35+86*Mathf.Sin(angle);
            transform.rotation=Quaternion.Euler(elevation,azimuth,0);
            key.color=Color.Lerp(Color.Lerp(originalColor,new Color(1,.61f,.36f),dusk),
                new Color(.55f,.71f,1),night);
            key.intensity=Mathf.Lerp(originalIntensity*(1-.26f*dusk),.48f,night);
            RenderSettings.fogColor=Color.Lerp(Color.Lerp(fog,new Color(.99f,.64f,.48f),dusk),
                new Color(.17f,.235f,.405f),night);
            RenderSettings.ambientLight=Color.Lerp(ambient,new Color(.25f,.31f,.52f),night);
            Shader.SetGlobalVector(Atmosphere,new Vector4(dusk,night,0,0));
        }

        private void OnDisable()
        {
            Night=0;
            Shader.SetGlobalVector(Atmosphere,Vector4.zero);
            RenderSettings.fogColor=fog;
            RenderSettings.ambientLight=ambient;
            if (!key) return;
            key.intensity=originalIntensity;
            key.color=originalColor;
            transform.rotation=orientation;
        }
    }
}
