using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using DestroyTheMountain.Coop;
using UnityEngine;

namespace DestroyTheMountain.Player
{
    public sealed partial class TrailMenu
    {
        private LanSession link;
        private RemoteMiner partner;
        private bool lobby, previousBackground;
        private string address="127.0.0.1", code="", status="", hostAddress;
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

        private void StartLink(bool host)
        {
            if (link!=null) return;
            if (host && save.ReadOnly) { status="мир открыт только для чтения"; return; }
            if (!host && (code.Length!=6 || !int.TryParse(code,out _)))
            { status="введи шестизначный код"; return; }
            try
            {
                previousBackground=Application.runInBackground;
                Application.runInBackground=true;
                link=new LanSession(save,panel.Station);
                link.Impact=point =>
                {
                    if (Vector3.Distance(point,view.transform.position)<36)
                        GetComponent<PrototypePickaxe>().CrawlerImpact(point,Vector3.up,0);
                };
                link.PartnerSwing=()=>partner?.Strike();
                link.Full=()=>panel.Notify("Рюкзак полон · продайте добычу");
                if (host)
                {
                    hostAddress=LocalAddress();
                    hostPin=UnityEngine.Random.Range(100000,1000000);
                    link.Listen(hostPin);
                    panel.Session=link;
                }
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
            partner?.Destroy();
            partner=null;
            if (save.Visiting)
            {
                save.Leave();
                var walker=GetComponent<CharacterController>();
                walker.enabled=false;
                transform.position=spawn;
                walker.enabled=true;
            }
            status=reason;
            if (playing) panel.Notify(reason);
            if (playing && open) Time.timeScale=0;
        }

        private void UpdateLink()
        {
            if (link==null) return;
            bool waiting=!link.Ready;
            try
            {
                link.Tick(Time.unscaledTime,transform.position,transform.eulerAngles.y,
                    playing ? view.transform.localEulerAngles.x : 0,save.World.Inventory.SelectedSlot);
            }
            catch (Exception error) when (error is IOException || error is InvalidDataException ||
                error is SocketException || error is ArgumentException || error is OverflowException)
            {
                if (link.Hosting)
                {
                    partner?.Destroy();
                    partner=null;
                    link.WaitForGuest();
                    status=waiting ? "проверьте код подключения" : "напарник вышел · мир открыт";
                    panel.Notify(status);
                }
                else StopLink(waiting ? "проверь адрес и код хоста" : "связь прервана · твой мир восстановлен");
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
                    transform.position=spawn+Vector3.right*1.6f;
                    walker.enabled=true;
                }
                if (!playing || (!link.Hosting && lobby))
                {
                    lobby=false;
                    resume=true;
                }
                panel.Notify("Напарник подключён");
            }
            if (link.Visible)
            {
                partner ??= new RemoteMiner();
                partner.Draw(link,view.transform.position);
            }
        }

        private void DrawLobby(float x,float y)
        {
            Text(new Rect(x,y,460,62),"Кооператив",42,Color.white,true);
            Text(new Rect(x,y+66,450,28),"ЛОКАЛЬНАЯ СЕТЬ    /    2 ИГРОКА",15,Ice,true);
            if (link!=null)
            {
                Text(new Rect(x,y+123,460,38),link.Ready ? "Вместе в карьере" :
                    link.Hosting ? "Ждём напарника…" : "Подключение…",23,Color.white,true);
                if (link.Hosting)
                {
                    Text(new Rect(x,y+177,430,37),"IP    "+hostAddress,21,Ice,true);
                    Text(new Rect(x,y+223,430,40),"Код    "+hostPin,27,Gold,true);
                }
                if (link.Hosting && !link.Ready && Button(x,y+317,"Начать и ждать",true))
                { panel.Session=link; lobby=false; resume=true; }
                if (Button(x,y+388,link.Ready ? "Завершить сеанс" : "Отменить"))
                    StopLink("сеанс закрыт");
            }
            else if (!panel.Driving && !panel.Flying && panel.ActiveBores==0)
            {
                if (Button(x,y+110,"Открыть мир",true,"ХОСТ")) StartLink(true);
                Text(new Rect(x,y+174,440,29),"Откроется твоё текущее сохранение",15,Soft);
                Text(new Rect(x,y+222,226,28),"IPv4 хоста",16,Ice,true);
                Text(new Rect(x+233,y+222,125,28),"Код",16,Ice,true);
                if (entry==null) entry=new GUIStyle(GUI.skin.textField)
                    { fontSize=18, alignment=TextAnchor.MiddleCenter };
                address=GUI.TextField(new Rect(x,y+254,219,43),address,15,entry);
                code=GUI.TextField(new Rect(x+233,y+254,123,43),code,6,entry);
                if (Button(x,y+315,"Присоединиться")) StartLink(false);
                Text(new Rect(x,y+383,440,26),"Общий рюкзак · покупки у хоста",15,Soft);
            }
            else Text(new Rect(x,y+140,460,50),"Выйди из техники и дождись автобуров",16,Soft);
            if (link==null) Text(new Rect(x,y+411,470,40),status,15,Gold);
            if (link!=null && status!="") Text(new Rect(x,y+270,460,35),status,15,Gold);
            if ((link==null || playing && (link.Hosting || link.Ready)) && Button(x,y+468,"Назад",false,"ESC")) lobby=false;
        }
    }
}
