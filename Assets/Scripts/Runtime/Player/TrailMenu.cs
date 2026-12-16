using DestroyTheMountain.Mountain;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DestroyTheMountain.Player
{
    // Keep the observer at the trailhead while only the camera orbits the live save.
    [DefaultExecutionOrder(-200)]
    public sealed partial class TrailMenu : MonoBehaviour
    {
        [SerializeField] private MountainSave save;
        private Camera view;
        private ValleyGraphics visuals;
        private bool graphicsOptions;
        private MiningPanel panel;
        private PrototypeFirstPersonController motor;
        private Behaviour[] controls;
        private bool[] restore;
        private bool open, playing, settings, resume, orbit;
        private float angle, volume, sensitivity, fov, oldScale;
        private Vector3 eyes;
        private Quaternion look;
        private GUIStyle label, thumb;
        private Texture2D shade, margin;
        private static readonly Color Ink = new Color(.09f,.106f,.2f);
        private static readonly Color Ice = new Color(.60f,.815f,1);
        private static readonly Color Gold = new Color(1,.76f,.26f);
        private static readonly Color Soft = new Color(.80f,.835f,.97f);

        private void Start()
        {
#if DTM_STEAM && UNITY_STANDALONE_WIN
            try { steam.Start(); }
            catch (System.Exception e) { Debug.LogWarning("Steam unavailable: "+e.Message); steam.Dispose(); }
#endif
            mic.Automatic=PlayerPrefs.GetInt("dtm.voiceAuto",0)==1;
            mic.Volume=Mathf.Clamp01(PlayerPrefs.GetFloat("dtm.voiceVolume",1));
            mic.Threshold=Mathf.Clamp(PlayerPrefs.GetFloat("dtm.voiceGate",.027f),.005f,.12f);
            mic.Device=PlayerPrefs.GetString("dtm.mic","");
            spawn=transform.position;
            view=GetComponentInChildren<Camera>();
            visuals=new ValleyGraphics();
            visuals.Select(PlayerPrefs.GetInt("dtm.graphics",0));
            motor=GetComponent<PrototypeFirstPersonController>();
            panel=GetComponent<MiningPanel>();
            soundscape=new Soundscape(GetComponent<PrototypePickaxe>());
            controls=new Behaviour[] { motor, panel, GetComponent<PrototypePickaxe>(),
                GetComponent<DrillCrawler>(), GetComponent<IndustrialTools>() };
            restore=new bool[controls.Length];
            eyes=view.transform.localPosition;
            look=view.transform.localRotation;
            volume=Mathf.Clamp01(PlayerPrefs.GetFloat("dtm.volume",AudioListener.volume));
            sensitivity=Mathf.Clamp(PlayerPrefs.GetFloat("dtm.mouse",motor.Sensitivity),.5f,4);
            fov=Mathf.Clamp(PlayerPrefs.GetFloat("dtm.fov",view.fieldOfView),55,95);
            Workwear.Selected=(int)Mathf.Clamp(PlayerPrefs.GetInt("dtm.outfit",0),0,Workwear.Names.Length-1);
            orbit=PlayerPrefs.GetInt("dtm.orbit",1)!=0;
            Apply();
            margin=Resources.Load<Texture2D>("Station/Margin");
            shade=new Texture2D(128,1,TextureFormat.RGBA32,false);
            shade.wrapMode=TextureWrapMode.Clamp;
            for (int i=0;i<128;i++)
                shade.SetPixel(i,0,new Color(.065f,.085f,.195f,.94f*(1-Mathf.SmoothStep(0,1,i/127f))));
            shade.Apply(false,true);
            Show();
            Panorama();
        }

        private void Show()
        {
            open=true;
            save.MenuVisible=true;
            for (int i=0;i<controls.Length;i++)
            {
                restore[i]=controls[i].enabled;
                controls[i].enabled=false;
            }
            if (playing)
            {
                oldScale=Time.timeScale;
                if (link==null) Time.timeScale=0;
                AudioListener.pause=true;
            }
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
        }

        private void Apply()
        {
            AudioListener.volume=volume;
            motor.Sensitivity=sensitivity;
            if (playing) view.fieldOfView=fov;
        }

        private void Store()
        {
            PlayerPrefs.SetInt("dtm.graphics",visuals.Mode);
            PlayerPrefs.SetFloat("dtm.volume",volume);
            PlayerPrefs.SetFloat("dtm.ambience",soundscape.Ambience);
            PlayerPrefs.SetFloat("dtm.music",soundscape.Music);
            PlayerPrefs.SetFloat("dtm.mouse",sensitivity);
            PlayerPrefs.SetFloat("dtm.fov",fov);
            PlayerPrefs.SetInt("dtm.outfit",Workwear.Selected);
            PlayerPrefs.SetInt("dtm.orbit",orbit ? 1 : 0);
            PlayerPrefs.SetInt("dtm.voiceAuto",mic.Automatic ? 1 : 0);
            PlayerPrefs.SetFloat("dtm.voiceVolume",mic.Volume);
            PlayerPrefs.SetFloat("dtm.voiceGate",mic.Threshold);
            PlayerPrefs.SetString("dtm.mic",mic.Device ?? "");
            PlayerPrefs.Save();
        }

        private void Play()
        {
            if (!playing)
            {
                view.transform.localPosition=eyes;
                view.transform.localRotation=look;
            }
            else
            {
                Time.timeScale=oldScale;
                AudioListener.pause=false;
            }
            open=resume=false;
            playing=true;
            save.MenuVisible=false;
            Apply();
            for (int i=0;i<controls.Length;i++) controls[i].enabled=restore[i];
            Cursor.lockState=CursorLockMode.Locked;
        }

        private void Panorama()
        {
            // Offset the peak to leave the left third clear for the title.
            float a=angle*Mathf.Deg2Rad;
            var position=new Vector3(760*Mathf.Sin(a),210,-760*Mathf.Cos(a));
            var right=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            var focus=Vector3.up*262-right*(205*Mathf.Min(1,view.aspect/1.6f));
            view.transform.SetPositionAndRotation(position,Quaternion.LookRotation(focus-position));
            view.fieldOfView=47;
        }

        private void LateUpdate()
        {
            if (visuals.Mode!=0) visuals.Track(view.transform.position);
        }

        private void Update()
        {
            soundscape.Tick(view.transform.position,save.World,playing);
            UpdateLink();
            var keys=Keyboard.current;
            bool escape=keys?.escapeKey.wasPressedThisFrame==true;
            if (UpdateDelivery(escape || keys?.enterKey.wasPressedThisFrame==true)) return;
            if (!open)
            {
                if (escape && !panel.BlocksInput) Show();
                return;
            }
            // Let the menu consume the click or Escape before gameplay sees it.
            if (resume)
            {
                if (!escape && Mouse.current?.leftButton.isPressed!=true) Play();
                return;
            }
            if (lobby)
            {
                if (escape)
                {
                    if (link!=null && (!playing || !link.Hosting && !link.Ready)) StopLink("подключение отменено");
                    lobby=false;
                }
                return;
            }
            if (escape && settings) Back();
            else if (!settings && ((playing && escape) || keys?.enterKey.wasPressedThisFrame==true))
                resume=true;
            if (!playing && orbit)
            {
                angle=Mathf.Repeat(angle+Time.unscaledDeltaTime*1.35f,360);
                Panorama();
            }
        }

        private void Back()
        {
            Store();
            if (graphicsOptions) { graphicsOptions=false; return; }
            if (audioOptions) { soundscape.Preview(false); audioOptions=false; return; }
            if (wardrobe) { wardrobe=false; return; }
            if (voiceOptions) { voiceOptions=false; return; }
            settings=false;
        }

        private static void Box(Rect r,Color color,float radius=0) =>
            GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,color,0,radius);

        private void Text(Rect r,string value,int size,Color color,bool bold=false,TextAnchor align=TextAnchor.MiddleLeft)
        {
            label.fontSize=size;
            label.fontStyle=bold ? FontStyle.Bold : FontStyle.Normal;
            label.normal.textColor=color;
            label.alignment=align;
            GUI.Label(r,value,label);
        }

        private bool Button(float x,float y,string title,bool primary=false,string hint=null)
        {
            var rect=new Rect(x,y,356,57);
            bool hover=rect.Contains(Event.current.mousePosition);
            Box(rect,primary ? (hover ? new Color(.75f,.89f,1) : Ice) :
                new Color(.16f,.195f,.35f,hover ? .98f : .85f),13);
            Text(new Rect(x+22,y,240,57),title,20,primary ? Ink : Color.white,true);
            if (hint!=null) Text(new Rect(x+225,y,110,57),hint,13,primary ? Ink : Soft,true,TextAnchor.MiddleRight);
            return GUI.Button(rect,GUIContent.none,GUIStyle.none);
        }

        private float Slider(float x,float y,string title,float value,float min,float max,string display)
        {
            Text(new Rect(x,y,275,29),title,18,Color.white,true);
            Text(new Rect(x+275,y,81,29),display,17,Ice,true,TextAnchor.MiddleRight);
            var track=new Rect(x,y+33,356,26);
            float next=GUI.HorizontalSlider(track,value,min,max,GUIStyle.none,thumb);
            float width=(next-min)/(max-min)*340;
            Box(new Rect(x+8,y+43,340,6),new Color(.31f,.365f,.56f),3);
            Box(new Rect(x+8,y+43,width,6),Ice,3);
            Box(new Rect(x+width,y+38,16,16),Color.white,8);
            return next;
        }

        private Soundscape soundscape;
        private bool voiceOptions, wardrobe, audioOptions;
        private Texture2D portraits;

        private void Wardrobe(float x,float y)
        {
            Text(new Rect(x,y,380,56),"Экипировка",38,Color.white,true);
            Text(new Rect(x,y+54,420,28),"Куртка, каска и рукава · видно друзьям",16,Soft);
            for (int i=0;i<Workwear.Names.Length;i++)
            {
                float u=x+i%3*122, v=y+101+i/3*167;
                bool selected=Workwear.Selected==i;
                var card=new Rect(u,v,112,155);
                Box(card,selected ? Gold : new Color(.26f,.34f,.51f,.95f),13);
                Box(new Rect(u+2,v+2,108,151),selected ? new Color(.20f,.23f,.33f) : Ink,11);
                if (portraits)
                    GUI.DrawTextureWithTexCoords(new Rect(u+5,v+6,102,119),portraits,
                        new Rect(i%3/3f,.5f-i/3*.5f,1f/3,.5f));
                Text(new Rect(u,v+122,112,26),Workwear.Names[i],15,selected ? Gold : Color.white,true,TextAnchor.MiddleCenter);
                if (GUI.Button(card,GUIContent.none,GUIStyle.none)) Workwear.Selected=i;
            }
            if (Button(x,y+453,"Готово",true,"ESC")) Back();
        }

        private void Options(float x,float y)
        {
            if (graphicsOptions)
            {
                Text(new Rect(x,y,360,60),"Графика",39,Color.white,true);
                for (int i=0;i<ValleyGraphics.Names.Length;i++)
                {
                    float top=y+70+i*103;
                    bool active=visuals.Mode==i;
                    if (Button(x,top,ValleyGraphics.Names[i],active,active ? "ВЫБРАНО" : null))
                        visuals.Select(i);
                    string note=i==0 ? "Исходная графика и вся трава" :
                        i==1 ? "До 90%  ·  чёткие тени  ·  трава 120 м" :
                        "До 75%  ·  без теней солнца  ·  трава 65 м";
                    Text(new Rect(x+3,top+58,390,32),note,16,Soft);
                }
                if (Button(x,y+385,"Облёт горы",false,orbit ? "ВКЛ" : "ВЫКЛ")) orbit=!orbit;
                if (Button(x,y+455,"Готово",true,"ESC")) Back();
                return;
            }
            if (audioOptions)
            {
                Text(new Rect(x,y,390,60),"Звук",39,Color.white,true);
                volume=Slider(x,y+81,"Общая громкость",volume,0,1,$"{volume*100:0}%");
                soundscape.Ambience=Slider(x,y+162,"Окружение",soundscape.Ambience,0,1,$"{soundscape.Ambience*100:0}%");
                soundscape.Music=Slider(x,y+243,"Музыка",soundscape.Music,0,1,$"{soundscape.Music*100:0}%");
                Apply();
                if (Button(x,y+354,"Готово",true,"ESC")) Back();
                return;
            }
            if (wardrobe) { Wardrobe(x,y); return; }
            if (voiceOptions)
            {
                Text(new Rect(x,y,380,60),"Голосовой чат",38,Color.white,true);
                if (Button(x,y+76,mic.Automatic ? "По голосу" : "По клавише",false,mic.Automatic ? "АВТО" : "T"))
                    mic.Automatic=!mic.Automatic;
                string name=string.IsNullOrEmpty(mic.Device) ? "Системный" : mic.Device;
                if (Button(x,y+145,name.Length>18 ? name.Substring(0,17)+"…" : name,false,"МИКРОФОН"))
                {
                    var devices=Microphone.devices;
                    int index=System.Array.IndexOf(devices,mic.Device)+1;
                    mic.Device=index<devices.Length ? devices[index] : "";
                    mic.Stop();
                }
                mic.Volume=Slider(x,y+223,"Голоса игроков",mic.Volume,0,1,$"{mic.Volume*100:0}%");
                mic.Threshold=Slider(x,y+297,"Порог активации",mic.Threshold,.005f,.12f,$"{mic.Threshold*100:F1}%");
                if (Button(x,y+393,"Готово",true,"ESC")) Back();
                return;
            }
            Text(new Rect(x,y,360,60),"Настройки",39,Color.white,true);
            if (Button(x,y+64,"Звук",false,$"{volume*100:0}%"))
            {
                soundscape.Preview(true);
                audioOptions=true;
            }
            sensitivity=Slider(x,y+130,"Чувствительность мыши",sensitivity,.5f,4,$"{sensitivity:0.00}");
            fov=Slider(x,y+196,"Поле зрения",fov,55,95,$"{fov:0}°");
            Apply();
            if (Button(x,y+263,"Графика",false,ValleyGraphics.Names[visuals.Mode])) graphicsOptions=true;
            if (Button(x,y+328,"Экипировка",false,Workwear.Names[Workwear.Selected]))
            {
                if (!portraits) portraits=Resources.Load<Texture2D>("Station/Workwear");
                wardrobe=true;
            }
            if (Button(x,y+394,"Голосовой чат",false,mic.Automatic ? "АВТО" : "T")) voiceOptions=true;
            if (Button(x,y+465,"Готово",true,"ESC")) Back();
        }

        private void OnGUI()
        {
            if (!open) return;
            if (label==null)
            {
                label=new GUIStyle(GUI.skin.label) { padding=new RectOffset() };
                thumb=new GUIStyle { fixedWidth=16, fixedHeight=26 };
            }
            float scale=Mathf.Min(Screen.width/640f,Screen.height/780f);
            if (scale<=0) return;
            var previous=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale;
            float x=Mathf.Min(w*.077f,120),y=(h-516)*.5f;
            if (delivery!=null)
            {
                DrawDelivery(w,h);
                GUI.matrix=previous;
                return;
            }
            if (playing) Box(new Rect(0,0,w,h),new Color(.04f,.05f,.145f,.39f));
            GUI.DrawTexture(new Rect(0,0,Mathf.Max(845,w*.66f),h),shade);
            if (margin) GUI.DrawTextureWithTexCoords(new Rect(0,0,240,h),margin,new Rect(0,0,1,1));
            for (int side=0;side<2;side++)
            {
                float edge=side==0 ? 28 : w-31;
                float left=side==0 ? 28 : w-95;
                Box(new Rect(left,29,67,3),Ice,1);
                Box(new Rect(left,h-32,67,3),Ice,1);
                Box(new Rect(edge,29,3,47),Ice,1);
                Box(new Rect(edge,h-76,3,47),Ice,1);
                for (int i=0;i<5;i++)
                    Box(new Rect(edge-1,h*.5f-31+i*14,5,7),i==2 ? Gold : Soft,2);
            }
            if (lobby) DrawLobby(x,y);
            else if (settings) Options(x,y+25);
            else
            {
                Box(new Rect(x,y+10,32,4),Ice,2);
                Text(new Rect(x+44,y,320,24),"DESTROY THE MOUNTAIN",15,Ice,true);
                Text(new Rect(x-4,y+32,460,99),playing && Complete ? "ФИНАЛ" : "СНЕСИ",84,Color.white,true);
                if (playing && Complete)
                {
                    if (Button(x,y+139,"Повторить финал",false,"100 %")) BeginDelivery();
                }
                else Text(new Rect(x-4,y+113,460,99),"ГОРУ",84,Gold,true);
                Text(new Rect(x,y+212,445,32),playing ? "Пауза" : save.MenuStatus,16,Color.white,true);
                if (Button(x,y+265,playing || save.HasWorld ? "Продолжить" : "Играть",true,"ENTER")) resume=true;
                if (Button(x,y+334,"Кооператив",false,link==null ? "VPN / LAN" : $"{link.Count} / 4"))
                    lobby=true;
                if (Button(x,y+403,"Настройки")) settings=true;
                if (Button(x,y+472,"Выйти из игры"))
                {
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying=false;
#else
                    Application.Quit();
#endif
                }
            }
            if (save.ReadOnly) Text(new Rect(x,h-64,540,36),"Ошибка загрузки. Сохранение отключено.",17,Gold,true);
            GUI.matrix=previous;
        }

        private void OnDisable()
        {
            CloseDelivery();
            mic.Stop();
            if (settings) Store();
            if (open && playing)
            {
                Time.timeScale=oldScale;
                AudioListener.pause=false;
            }
        }

        private void OnDestroy()
        {
            if (link!=null) Application.runInBackground=previousBackground;
            link?.Dispose();
            ClearPartners();
#if DTM_STEAM && UNITY_STANDALONE_WIN
            steam.Dispose();
#endif
            visuals?.Dispose();
            soundscape?.Dispose();
            if (shade) Destroy(shade);
        }
    }
}
