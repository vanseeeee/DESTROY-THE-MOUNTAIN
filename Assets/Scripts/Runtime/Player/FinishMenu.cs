using DestroyTheMountain.Mountain;
using UnityEngine;

namespace DestroyTheMountain.Player
{
    public sealed partial class TrailMenu
    {
#if UNITY_EDITOR
        [UnityEditor.MenuItem("Tools/Destroy the Mountain/Preview finale (Play Mode)")]
        private static void PreviewDelivery()
        {
            var menu=Object.FindFirstObjectByType<TrailMenu>();
            if (!Application.isPlaying || !menu || !menu.playing || menu.open || menu.panel.BlocksInput ||
                menu.link!=null || menu.save.World.RemovedSamples<=0)
            {
                Debug.LogWarning("Начни одиночную игру, добудь немного породы и закрой меню.");
                return;
            }
            menu.BeginDelivery();
        }
#endif
        private LastDelivery delivery;
        private bool finishSeen;
        private float reveal;
        private bool Complete => save.World.InitialSamples>0 && save.World.RemovedSamples>=save.World.InitialSamples &&
            (!save.Visiting || link!=null && link.ConfirmedVolume>=save.World.InitialSamples);

        private void BeginDelivery()
        {
            if (!open) Show();
            finishSeen=true;
            resume=false;
            var center=save.World.transform.TransformPoint(new Vector3(0,0,-65));
            delivery=new LastDelivery(view,center);
        }

        private void CloseDelivery()
        {
            delivery?.Dispose();
            delivery=null;
        }

        private bool UpdateDelivery(bool advance)
        {
            if (!Complete) { finishSeen=false; reveal=0; }
            if (Complete && !finishSeen && save.World.LastBreak is Vector3 point)
            {
                save.World.LastBreak=null;
                reveal=1.65f;
                save.SaveFinish();
                if (Vector3.Distance(point,view.transform.position)<70)
                    GetComponent<PrototypePickaxe>().CrawlerImpact(point,Vector3.up,3);
            }
            if (reveal>0)
            {
                reveal-=Time.unscaledDeltaTime;
                return false;
            }
            if (delivery==null && playing && !open && !finishSeen && Complete && !panel.BlocksInput)
                BeginDelivery();
            if (delivery==null) return false;
            if (advance)
            {
                if (!delivery.Results) delivery.Skip();
                else { CloseDelivery(); resume=true; }
            }
            else delivery.Tick(Time.unscaledDeltaTime);
            return true;
        }

        private void DrawDelivery(float w,float h)
        {
            if (!delivery.Results)
            {
                Box(new Rect(0,0,w,88),Ink);
                Box(new Rect(0,h-67,w,67),Ink);
                string title=delivery.TimeInShot<5.4f ? "Поздравляем. Теперь у вас ровный участок." :
                    "Доставка грунта   ·   1 шт.";
                Text(new Rect(0,0,w,88),title,22,Gold,true,TextAnchor.MiddleCenter);
                Text(new Rect(0,h-67,w,67),"ENTER  /  ESC     Пропустить",16,Soft,true,TextAnchor.MiddleCenter);
                return;
            }
            var bag=save.World.Inventory;
            int total=save.World.RemovedSamples, seconds=bag.PlayedSeconds;
            float x=(w-598)*.5f,y=(h-682)*.5f;
            Box(new Rect(0,0,w,h),new Color(.035f,.055f,.14f,.54f));
            Box(new Rect(x-16,y-14,630,710),Ink,26);
            Box(new Rect(x+247,y+1,104,4),Gold,2);
            Text(new Rect(x,y+21,598,32),Complete ? "КАРЬЕР ЗАКРЫТ     /     100 %" : "ПРОСМОТР     /     ТЕКУЩИЕ ИТОГИ",
                17,Ice,true,TextAnchor.MiddleCenter);
            Text(new Rect(x,y+65,598,44),"Теперь у вас ровный участок",31,Color.white,true,TextAnchor.MiddleCenter);
            Text(new Rect(x,y+114,598,32),$"{seconds/3600:D2}:{seconds/60%60:D2}:{seconds%60:D2}    ·    {total:N0} ед.    ·    {bag.ProductiveHits:N0} ударов",17,Soft,true,TextAnchor.MiddleCenter);
            Text(new Rect(x,y+151,598,34),$"Продажи и премии    {bag.Sales+bag.Bonuses:N0} монет",19,Gold,true,TextAnchor.MiddleCenter);
            int row=0,previous=total,oldHits=bag.ProductiveHits;
            void Line(string name,int units,int hits,Color accent)
            {
                float top=y+238+row++*52;
                Box(new Rect(x+12,top,574,46),new Color(.16f,.20f,.34f),9);
                Text(new Rect(x+26,top,220,43),name,17,accent,true);
                Text(new Rect(x+248,top,176,43),$"{units:N0}",17,Color.white,true,TextAnchor.MiddleRight);
                Text(new Rect(x+433,top,136,43),$"{hits:N0}",17,Soft,true,TextAnchor.MiddleRight);
                Box(new Rect(x+23,top+41,552f*units/total,3),accent,1);
            }
            Text(new Rect(x+26,y+202,198,30),"УЧАСТНИК",14,Soft,true);
            Text(new Rect(x+248,y+202,176,30),"ДОБЫТО",14,Soft,true,TextAnchor.MiddleRight);
            Text(new Rect(x+433,y+202,136,30),"УДАРЫ",14,Soft,true,TextAnchor.MiddleRight);
            for(int i=0;i<=MiningState.Bores;i++)
            {
                int units=bag.Units(i), hits=bag.Hits(i);
                previous-=units;
                oldHits-=hits;
                bool machine=i==MiningState.Bores;
                if (i>0 && units==0 && (machine || link==null || link.JoinedFinished || !(i==link.LocalId || link.Players[i].Visible))) continue;
                string name=machine ? "Автобуры" : i==0 ? "Хозяин карьера" : $"Игрок {i+1}";
                bool self=link?.JoinedFinished!=true && i==(link?.LocalId ?? 0);
                Line(self ? name+"  ·  ты" : name,units,hits,self ? Gold : Ice);
            }
            if (previous>0 || oldHits>0) Line("Прошлые смены",Mathf.Max(0,previous),Mathf.Max(0,oldHits),Soft);
            Text(new Rect(x,y+562,598,32),"Участок сдан. Грунт доставлен за наш счёт.",16,Soft,false,TextAnchor.MiddleCenter);
            if (Button(x+121,y+609,"Вернуться в мир",true,"ENTER"))
            {
                CloseDelivery();
                resume=true;
            }
        }
    }
}
