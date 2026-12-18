using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using DestroyTheMountain.Coop;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DestroyTheMountain.Player
{
    public sealed partial class TrailMenu
    {
        private LanSession link;
        private readonly RemoteMiner[] partners=new RemoteMiner[LanSession.Limit];
        private readonly bool[] muted=new bool[LanSession.Limit];
        private readonly ProximityVoice mic=new ProximityVoice();
#if DTM_STEAM && UNITY_STANDALONE_WIN
        private readonly SteamBridge steam=new SteamBridge();
        private bool announced;
#endif

        private void ClearPartners()
        {
            mic.Stop();
            for (int i=0;i<partners.Length;i++)
            {
                partners[i]?.Destroy();
                partners[i]=null;
                muted[i]=false;
            }
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) mic.Stop();
        }
        private bool lobby, previousBackground;
        private string address="", code="", status="", hostAddress;
        private Vector3 spawn;
        private int hostPin;
        private GUIStyle entry;

        private static string LocalAddress()
        {
            foreach (var adapter in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
            {
                if (adapter.OperationalStatus!=System.Net.NetworkInformation.OperationalStatus.Up) continue;
                foreach (var item in adapter.GetIPProperties().UnicastAddresses)
                    if (LanWire.Local(item.Address) && !IPAddress.IsLoopback(item.Address))
                        return item.Address.ToString();
            }
            return "127.0.0.1";
        }

        private void StartLink(bool host,bool viaSteam=false,bool radmin=false)
        {
            if (link!=null) return;
            if (host && save.ReadOnly) { status="мир открыт только для чтения"; return; }
            if (!host && !viaSteam && (code.Length!=6 || !int.TryParse(code,out _)))
            { status="введи шестизначный код"; return; }
            try
            {
                previousBackground=Application.runInBackground;
                Application.runInBackground=true;
                link=new LanSession(save,panel.Station);
                if (!host) finishSeen=false;
                link.Impact=point =>
                {
                    if (Vector3.Distance(point,view.transform.position)<36)
                        GetComponent<PrototypePickaxe>().CrawlerImpact(point,Vector3.up,0);
                };
                var industry=GetComponent<IndustrialTools>();
                if (industry) link.Beam=industry.Trace;
                link.Swing=id=>partners[id]?.Strike();
                link.Voice=(id,data)=>{ if (!muted[id] && !open) partners[id]?.Hear(data); };
                link.Notice=message=>{ status=message; panel.Notify(message); };
                link.Full=()=>panel.Notify("Рюкзак полон · продайте добычу");
                if (host)
                {
                    hostPin=UnityEngine.Random.Range(100000,1000000);
                    link.Listen(hostPin,radmin:radmin);
                    hostAddress=link.VpnAddress?.ToString() ?? LocalAddress();
                    panel.Session=link;
                }
#if DTM_STEAM && UNITY_STANDALONE_WIN
                else if (viaSteam) link.Join(steam.Connect(),steam.Code);
#endif
                else link.Join(address,int.Parse(code));
                status="";
            }
            catch (Exception e) { StopLink(e.Message); }
        }

        private void StopLink(string reason)
        {
            Application.runInBackground=previousBackground;
            link?.Dispose();
            link=null;
            panel.Session=null;
            panel.Transmitting=false;
            ClearPartners();
            if (save.Visiting)
            {
                CloseDelivery();
                finishSeen=false;
                save.Leave();
                var crawler=GetComponent<DrillCrawler>();
                if (crawler) crawler.RestoreLocalRig();
                if (open && playing) { restore[0]=true; motor.enabled=false; }
                var walker=GetComponent<CharacterController>();
                walker.enabled=false;
                transform.position=spawn;
                motor.FaceMountain();
                walker.enabled=true;
            }
            status=reason;
            if (playing) panel.Notify(reason);
            if (playing && open) Time.timeScale=0;
        }

        private void UpdateLink()
        {
#if DTM_STEAM && UNITY_STANDALONE_WIN
            steam.Tick(link);
            if (steam.Invited && link==null && !announced)
            {
                announced=true;
                if (open && !settings) lobby=true;
                else panel.Notify("Приглашение Steam · Esc → Кооператив");
            }
            if (!steam.Invited) announced=false;
#endif
            if (link==null) return;
            bool waiting=!link.Ready;
            try
            {
                link.Cutting=panel.Driving && !open && Mouse.current?.leftButton.isPressed==true;
                link.Flying=panel.Flying;
                link.Module=panel.Module;
                link.Outfit=(byte)Workwear.Selected;
                link.Tick(Time.unscaledTime,transform.position,transform.eulerAngles.y,
                    playing ? view.transform.localEulerAngles.x : 0,save.World.Inventory.SelectedSlot);
            }
            catch (Exception error) when (error is IOException || error is InvalidDataException ||
                error is SocketException || error is ArgumentException || error is OverflowException)
            {
                StopLink(waiting ? "проверь адрес, версию и код" : "связь прервана · твой мир восстановлен");
                return;
            }
            if (waiting && link.Ready)
            {
                panel.Session=link;
                status="";
                if (!link.Hosting)
                {
                    var walker=GetComponent<CharacterController>();
                    walker.enabled=false;
                    transform.position=spawn+Vector3.right*(link.LocalId==2 ? -1.6f : link.LocalId==3 ? 3.2f : 1.6f);
                    motor.FaceMountain();
                    walker.enabled=true;
                }
                if (!playing || (!link.Hosting && lobby))
                {
                    lobby=false;
                    resume=true;
                }
                panel.Notify("Напарник подключён");
            }
            var keys=Keyboard.current;
            for (int i=0;i<partners.Length;i++)
            {
                var pose=link.Players[i];
                if (!pose.Visible)
                {
                    partners[i]?.Destroy();
                    partners[i]=null;
                    muted[i]=false;
                    continue;
                }
                partners[i] ??= new RemoteMiner();
                partners[i].Draw(pose,view.transform.position,save.World.Inventory.PickLevel);
                partners[i].Mix(view.transform.position,muted[i] || open ? 0 : mic.Volume,soundscape.Inside);
                if (!open && keys!=null && keys[(Key)((int)Key.F1+i)].wasPressedThisFrame)
                {
                    muted[i]=!muted[i];
                    panel.Notify($"Игрок {i+1} · голос "+(muted[i] ? "выключен" : "включён"));
                }
            }
            try
            {
                mic.Capture(link,link.Ready && playing && !open && !panel.BlocksInput &&
                    Application.isFocused && (mic.Automatic || keys?.tKey.isPressed==true));
            }
            catch (Exception)
            {
                mic.Fail();
                panel.Notify("Проверь микрофон и доступ к нему");
            }
            panel.Transmitting=mic.Transmitting;
            panel.VoiceAuto=mic.Automatic;
        }

        private void DrawLobby(float x,float y)
        {
            Text(new Rect(x,y,460,62),"Кооператив",42,Color.white,true);
            Text(new Rect(x,y+66,450,28),mic.Automatic ? "ДО 4 ИГРОКОВ   ·   АВТОГОЛОС   ·   F1–F4  ЗВУК" : "ДО 4 ИГРОКОВ   ·   T  ГОВОРИТЬ   ·   F1–F4  ЗВУК",15,Ice,true);
            if (link!=null)
            {
                Text(new Rect(x,y+123,460,38),link.Ready ? $"В карьере   {link.Count} / 4   ·   ты №{link.LocalId+1}" :
                    link.Hosting ? "Ждём напарника…" : "Подключение…",23,Color.white,true);
                if (link.Hosting)
                {
                    Text(new Rect(x,y+177,430,37),(link.VpnAddress==null ? "LAN    " : "Radmin VPN    ")+hostAddress,21,Ice,true);
                    Text(new Rect(x,y+223,430,40),"Код    "+hostPin,27,Gold,true);
                }
#if DTM_STEAM && UNITY_STANDALONE_WIN
                if (link.Hosting && steam.Available && link.Count<LanSession.Limit &&
                    Button(x,y+317,"Позвать друга",true,"STEAM")) steam.Invite(hostPin);

#endif
                if (link.Hosting && !playing && Button(x,y+468,"Начать и ждать")) { lobby=false; resume=true; }
                if (Button(x,y+388,link.Ready ? "Завершить сеанс" : "Отменить"))
                    StopLink("сеанс закрыт");
            }
            else if (!panel.Driving && !panel.Flying)
            {
#if DTM_STEAM && UNITY_STANDALONE_WIN
                if (steam.Invited)
                {
                    if (Button(x,y+110,"Принять приглашение",true,"STEAM")) StartLink(false,true);
                    if (GUI.Button(new Rect(x,y+173,356,32),"Отклонить")) steam.Decline();
                }
                else
#endif
                {
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
                    if (Button(x,y+135,"Открыть мир",true,"LAN")) StartLink(true);
#else
                    if (Button(x,y+102,"Открыть мир",true,"RADMIN VPN")) StartLink(true,radmin:true);
                    if (Button(x,y+167,"Открыть мир",false,"LAN")) StartLink(true);
#endif
                }
                Text(new Rect(x,y+236,226,28),"IPv4 хоста",16,Ice,true);
                Text(new Rect(x+233,y+236,125,28),"Код",16,Ice,true);
                if (entry==null) entry=new GUIStyle(GUI.skin.textField)
                    { fontSize=18, alignment=TextAnchor.MiddleCenter };
                address=GUI.TextField(new Rect(x,y+267,219,43),address,15,entry);
                code=GUI.TextField(new Rect(x+233,y+267,123,43),code,6,entry);
                if (Button(x,y+322,"Присоединиться")) StartLink(false);
#if UNITY_STANDALONE_OSX || UNITY_EDITOR_OSX
                Text(new Rect(x,y+383,440,26),"подключитесь к одной сети Wi-Fi или Ethernet",15,Soft);
#else
                Text(new Rect(x,y+383,440,26),"для Radmin введи IP друга вида 26.x.x.x",15,Soft);
#endif
            }
            else Text(new Rect(x,y+140,460,50),"Выйди из техники для подключения",16,Soft);
            if (link==null) Text(new Rect(x,y+411,470,40),status,15,Gold);
            if (link!=null && status!="") Text(new Rect(x,y+270,460,35),status,15,Gold);
            if ((link==null || playing && (link.Hosting || link.Ready)) && Button(x,y+468,"Назад",false,"ESC")) lobby=false;
        }
    }
}
