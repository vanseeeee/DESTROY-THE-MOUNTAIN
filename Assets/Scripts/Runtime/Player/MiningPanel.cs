using DestroyTheMountain.Mountain;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DestroyTheMountain.Player
{
    [DefaultExecutionOrder(-100)]
    public sealed class MiningPanel : MonoBehaviour
    {
        [SerializeField] private DestructibleMountain mountain;
        [SerializeField] private Transform counter;
        [SerializeField] private Camera view;
        private static readonly string[] Names = { "Земля", "Камень", "Уголь", "Железо", "Золото", "Алмазы", "Кристаллы" };
        private static readonly string[] Upgrades = { "Головка кирки", "Скорость", "Рюкзак" };
        private static readonly Color Ink = new Color(.035f,.09f,.116f,.96f);
        private static readonly Color Jade = new Color(.47f,.92f,.77f);
        private static readonly Color Gold = new Color(1,.76f,.36f);
        private static readonly Color Muted = new Color(.71f,.79f,.8f);
        private GUIStyle label;
        private string notice;
        private float expires;
        private bool open;
        private int closedFrame = -1;
        public bool BlocksInput => open || Time.frameCount == closedFrame;
        private MiningState Bag => mountain.Inventory;
        private MiningBalance Rules => mountain.Balance;
        private int Capacity => Bag.Capacity(Rules);
        private float Distance => Vector3.Distance(transform.position, counter.position);
        private bool InReach => Distance <= 5.5f;

        public void ShowYield(int amount)
        {
            for (int i = Names.Length-1; i >= 2; i--)
            {
                int rare = mountain.LastYield((Mineral)i);
                if (rare == 0) continue;
                Notify($"+{amount} ед. добычи   ·   {Names[i]} × {rare}");
                return;
            }
            Notify($"+{amount} ед. добычи");
        }

        public void Notify(string text)
        {
            notice = text;
            expires = Time.unscaledTime + 2.2f;
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (!mountain || !counter || keys == null) return;
            if (open)
            {
                if (keys.escapeKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame)
                    Close();
                else if (InReach)
                {
                    if (keys.rKey.wasPressedThisFrame) Sell();
                    else if (keys.digit1Key.wasPressedThisFrame) Buy(Upgrade.Head);
                    else if (keys.digit2Key.wasPressedThisFrame) Buy(Upgrade.Speed);
                    else if (keys.digit3Key.wasPressedThisFrame) Buy(Upgrade.Pack);
                }
            }
            else if (keys.tabKey.wasPressedThisFrame || (InReach && keys.eKey.wasPressedThisFrame))
            {
                open = true;
                Cursor.lockState = CursorLockMode.None;
            }
        }

        private void Close()
        {
            open = false;
            closedFrame = Time.frameCount;
            Cursor.lockState = CursorLockMode.Locked;
        }

        private void Sell()
        {
            if (!InReach) return;
            long revenue = Bag.Sell(Rules);
            Notify(revenue == 0 ? "Рюкзак пуст" : $"Продано  +{revenue:N0} мон.");
        }

        private void Buy(Upgrade item)
        {
            if (!InReach) return;
            int cost = Bag.NextCost(item, Rules);
            if (cost == 0) Notify("Максимальный уровень");
            else if (Bag.Buy(item, Rules)) Notify($"{Upgrades[(int)item]}  ·  ур. {Bag.Level(item)}");
            else Notify($"Не хватает {cost - Bag.Coins:N0} мон.");
        }

        private static void Fill(Rect area, Color tint)
        {
            var previous = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void Text(Rect area, string value, Color tint, int size = 16, TextAnchor align = TextAnchor.MiddleLeft)
        {
            label.fontSize = size;
            label.alignment = align;
            label.normal.textColor = tint;
            GUI.Label(area, value, label);
        }

        private bool Action(Rect area, string text, bool available)
        {
            bool hover = area.Contains(Event.current.mousePosition);
            Fill(area, available ? (hover ? new Color(.19f,.53f,.43f) : new Color(.105f,.36f,.3f)) :
                new Color(.13f,.19f,.22f));
            Text(area, text, available ? Color.white : Muted, 15, TextAnchor.MiddleCenter);
            return GUI.Button(area, GUIContent.none, GUIStyle.none);
        }

        private void OnGUI()
        {
            if (!mountain || !counter || !view) return;
            if (!open && Event.current.type != EventType.Repaint) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { padding = new RectOffset() };
            var previous = GUI.matrix;
            float scale = Mathf.Min(1.35f, Mathf.Min(Screen.width / 960f, Screen.height / 620f));
            if (scale <= 0) return;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w = Screen.width / scale, h = Screen.height / scale;
            if (open) DrawPack(w,h);
            else DrawHud(w,h,scale);
            if (Time.unscaledTime < expires)
            {
                var bar = new Rect(w/2-206,h-62,412,39);
                Fill(bar,Ink);
                Text(bar,notice,Gold,16,TextAnchor.MiddleCenter);
            }
            GUI.matrix = previous;
        }

        private void DrawHud(float w, float h, float scale)
        {
            Fill(new Rect(22,22,248,81),Ink);
            Text(new Rect(38,28,185,27),$"{Bag.Coins:N0} мон.",Gold,19);
            Text(new Rect(197,28,56,27),"TAB",Muted,13,TextAnchor.MiddleRight);
            Text(new Rect(38,55,218,24),$"Рюкзак    {Bag.Load:N0} / {Capacity:N0}",Color.white,15);
            Fill(new Rect(38,86,216,5),new Color(.2f,.29f,.31f));
            float fraction = Mathf.Clamp01((float)Bag.Load / Capacity);
            Fill(new Rect(38,86,216*fraction,5),fraction >= .9f ? Gold : Jade);
            if (InReach)
            {
                var prompt = new Rect(w/2-146,h*.68f,292,42);
                Fill(prompt,Ink);
                Text(prompt,"[ E ]   Продажа и мастерская",Jade,17,TextAnchor.MiddleCenter);
            }
            else if (Distance < 65 || fraction > .7f)
            {
                Vector3 p = view.WorldToScreenPoint(counter.position + Vector3.up*3.5f);
                float x = p.z > 0 ? Mathf.Clamp(p.x/scale,103,w-103) : p.x < Screen.width*.5f ? w-103 : 103;
                float y = p.z > 0 ? Mathf.Clamp(h-p.y/scale,128,h-96) : h/2;
                var marker = new Rect(x-87,y-16,174,32);
                Fill(marker, Ink);
                string location = $"Станция  {Distance:F0} м";
                if (x <= 103) location = "<  " + location;
                if (x >= w-103) location += "  >";
                Text(marker,location,Gold,14,TextAnchor.MiddleCenter);
            }
        }

        private void DrawPack(float w, float h)
        {
            Fill(new Rect(0,0,w,h),new Color(.013f,.04f,.05f,.52f));
            float x = w/2-392, y = h/2-242;
            Fill(new Rect(x,y,784,484),Ink);
            Fill(new Rect(x,y,784,4),Jade);
            Text(new Rect(x+28,y+20,410,40),InReach ? "Горная станция" : "Рюкзак",Color.white,26);
            Text(new Rect(x+400,y+20,240,40),$"{Bag.Coins:N0} мон.",Gold,20,TextAnchor.MiddleRight);
            if (Action(new Rect(x+671,y+23,85,34),"ESC   ×",true)) Close();
            Text(new Rect(x+28,y+82,325,24),$"ДОБЫЧА      {Bag.Load} / {Capacity}",Jade,15);
            Text(new Rect(x+412,y+82,335,24),"МАСТЕРСКАЯ",Jade,15);
            Fill(new Rect(x+383,y+84,1,359),new Color(.18f,.31f,.32f));
            for (int i = 0; i < Names.Length; i++)
            {
                float row = y+120+i*38;
                var kind = (Mineral)i;
                Text(new Rect(x+28,row,120,28),Names[i],Bag.Amount(kind)>0 ? Color.white : Muted);
                Text(new Rect(x+148,row,120,28),$"{Bag.Amount(kind)} × {Rules.Price(kind)}",Muted,15,TextAnchor.MiddleRight);
                Text(new Rect(x+275,row,80,28),$"{(long)Bag.Amount(kind)*Rules.Price(kind):N0}",Gold,15,TextAnchor.MiddleRight);
            }
            for (int i = 0; i < 3; i++)
            {
                float row = y+119+i*88;
                var item = (Upgrade)i;
                int cost = Bag.NextCost(item,Rules);
                Text(new Rect(x+412,row,216,28),$"{Upgrades[i]}   ·   ур. {Bag.Level(item)}",Color.white,17);
                string benefit = i == 0 ? "+22% радиуса, +25% силы" : i == 1 ? "+40% к темпу ударов" : "Вдвое больше места";
                Text(new Rect(x+412,row+30,230,25),benefit,Muted,14);
                string price = cost == 0 ? "Макс." : $"[{i+1}]  {cost:N0}";
                if (Action(new Rect(x+650,row+5,106,42),price,InReach && cost > 0 && Bag.Coins>=cost))
                {
                    if (InReach) Buy(item);
                    else Notify("Улучшения доступны на станции");
                }
            }
            string sale = InReach ? $"[ R ]   Продать всё за {Bag.Value(Rules):N0} мон." : $"Стоимость   {Bag.Value(Rules):N0} мон.";
            if (Action(new Rect(x+28,y+405,327,48),sale,InReach && Bag.Load>0) && InReach) Sell();
            Text(new Rect(x+412,y+403,350,48), InReach ? "Улучшения действуют сразу" :
                $"До станции {Distance:F0} м  ·  продажа и улучшения",Muted,15);
        }
    }
}
