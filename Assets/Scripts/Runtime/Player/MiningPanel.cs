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
        private static readonly string[] Upgrades = { "Мощность", "Темп ударов", "Рюкзак", "Ботинки", "Скупка кристаллов", "Дальность", "Высота прыжка" };
        private static readonly Color Ink = new Color(.087f,.105f,.205f,.96f);
        private static readonly Color Ice = new Color(.55f,.81f,1);
        private static readonly Color Gold = new Color(1,.76f,.36f);
        private static readonly Color Muted = new Color(.76f,.81f,.94f);
        private static readonly Color Panel = new Color(.095f,.118f,.22f);
        private static readonly Color Card = new Color(.16f,.19f,.335f);
        private static readonly Color Rule = new Color(.252f,.304f,.478f);
        private static readonly Color[] Accents = { new Color(.69f,.65f,1), new Color(1,.68f,.47f), Ice };
        private static readonly float[] UpgradeRows = { 0, 412, 788, 1254 };
        private static readonly float[] MiningRows = { 0, 410, 801, 1254 };
        private Texture2D survey, scope, ribbon, consolePlate;
        private static Texture2D field, reticle;
        private static readonly Color Apricot = new Color(1,.68f,.47f);
        private static readonly Color Violet = new Color(.69f,.65f,1);
        private Texture2D tools, minerals, coin, handTools, advanced, beacon, boots, moduleIcons;
        private int markerMeters = -1;
        private string markerLabel;
        private readonly GUIContent priceLabel = new GUIContent();
        private bool noticeWithCoin;
        private GUIStyle label;
        private int purchased = -1;
        private float purchaseTime;

        private void Awake()
        {
            ribbon = Resources.Load<Texture2D>("Station/Ribbon");
            consolePlate = Resources.Load<Texture2D>("Station/Console");
            survey = Resources.Load<Texture2D>("Station/Survey");
            scope = Resources.Load<Texture2D>("Station/Scope");
            advanced = Resources.Load<Texture2D>("Station/Advanced");
            moduleIcons = Resources.Load<Texture2D>("Station/Modules");
            handTools = Resources.Load<Texture2D>("Station/HandTools");
            beacon = Resources.Load<Texture2D>("Station/Beacon");
            boots = Resources.Load<Texture2D>("Station/Boots");
            coin = Resources.Load<Texture2D>("Station/Coin");
            tools = Resources.Load<Texture2D>("Station/Upgrades");
            minerals = Resources.Load<Texture2D>("Station/Inventory");
        }

        private static readonly int LampId = Shader.PropertyToID("_DtmHeadlamp");
        private bool lampOn;

        private void LateUpdate()
        {
            Shader.SetGlobalFloat(LampId, lampOn && !Driving ? 1f : 0f);
        }

        private void OnDisable() => Shader.SetGlobalFloat(LampId,0f);

        private string notice;
        private float expires;
        private bool open;
        private int closedFrame = -1;
        internal bool HasGarage { get; set; }
        internal float HelpUntil { get; set; }
        internal float RecallFraction { get; set; }
        internal float Stroke { get; set; }
        internal bool Industry { get; set; }
        internal int Module { get; set; }
        internal int ActiveBores { get; set; }
        internal float Charge { get; set; } = 1;
        private static readonly string[] Modules = { "1   Бур", "2   Лазер", "3   Аннигилятор" };
        internal bool Transmitting { get; set; }
        internal Coop.LanSession Session { get; set; }
        internal bool Guest => Session!=null && !Session.Hosting;
        internal Vector3 Station => counter.position;
        internal bool Driving { get; set; }
        internal string VehiclePrompt { get; set; }
        public bool BlocksInput => open || Time.frameCount == closedFrame;
        private MiningState Bag => mountain.Inventory;
        private MiningBalance Rules => mountain.Balance;
        internal float MovementFactor => Bag.MovementFactor;
        private int Capacity => Bag.Capacity(Rules);
        private float Distance => Vector3.Distance(transform.position, counter.position);
        private bool InReach => Distance <= 5.5f;

        private static readonly string[] ToolKeys = { "1", "2", "3", "4", "5", "6" };
        private static readonly string[] ToolNames = { "Кирка", "Отбойник", "Ручной бур", "Коронка", "Плазморез", "Резонатор" };
        private static readonly string[] ShortNames = { "Кирка", "Отбойник", "Бур", "Коронка", "Плазма" };
        private static readonly string[] ToolDetails = { "Точный удар", "Частые удары", "Проходка · 7 м", "Глубокий рез · 9 м", "Луч · 24 м", "Импульс · 31 м" };
        private static readonly string[] VehicleNames = { "Буровая", "Скайлифт", "Усилитель" };
        private static readonly string[] VehicleDetails = { "Бур и 2 автобура", "Воздушный карьер", "+5 м к радиусу" };
        private static readonly string[] Pages = { "Улучшения", "Ручные 1–3", "Ручные 4–6", "Техника", "Модули" };
        private int page;
        private const int Report=5;
        private long previousBonus=-1, prize;
        private float prizeUntil;
        private bool wasGuest;
        internal float JumpFactor => Bag.JumpFactor;
        internal bool Flying { get; set; }
        internal bool CanFly => Session==null && Industry && Bag.SkiffReady;
        internal int LiftLevel => Bag.LiftLevel;
        internal HandTool Equipped { get; set; }
        internal Mineral? AimedOre { get; set; }

        private float saleUntil;
        private long recentSales;

        public void ShowAutoSale(long coins)
        {
            if (Time.unscaledTime >= saleUntil) recentSales = 0;
            recentSales += coins;
            saleUntil = Time.unscaledTime + 2.2f;
        }

        public void ShowYield(int amount, Mineral? aimed = null)
        {
            if (aimed.HasValue && mountain.LastYield(aimed.Value) > 0)
            {
                int count = mountain.LastYield(aimed.Value);
                Notify($"{Names[(int)aimed.Value]} × {count}   ·   За удар {amount} ед.");
                return;
            }
            for (int i = Names.Length-1; i >= 2; i--)
            {
                int rare = mountain.LastYield((Mineral)i);
                if (rare == 0) continue;
                Notify($"+{amount} ед. добычи   ·   {Names[i]} × {rare}");
                return;
            }
            Notify($"+{amount} ед. добычи");
        }

        public void Notify(string text, bool money = false)
        {
            noticeWithCoin = money;
            notice = text;
            expires = Time.unscaledTime + 2.2f;
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (!mountain || !counter || keys == null) return;
            if (wasGuest!=Guest) { previousBonus=-1; prizeUntil=0; wasGuest=Guest; }
            if (previousBonus>=0 && Bag.Bonuses>previousBonus)
            {
                prize=Bag.Bonuses-previousBonus;
                prizeUntil=Time.unscaledTime+5;
            }
            previousBonus=Bag.Bonuses;
            if (Driving) return;
            if (!BlocksInput && Cursor.lockState==CursorLockMode.Locked && keys.lKey.wasPressedThisFrame)
            {
                lampOn = !lampOn;
                Notify(lampOn ? "Налобный фонарь включён" : "Фонарь выключен");
            }
            if (open)
            {
                if (keys.escapeKey.wasPressedThisFrame || keys.tabKey.wasPressedThisFrame || keys.eKey.wasPressedThisFrame)
                    Close();
                else if (InReach || page!=0)
                {
                    if (InReach && keys.rKey.wasPressedThisFrame) Sell();
                    else if (page==2 ? keys.digit4Key.wasPressedThisFrame : keys.digit1Key.wasPressedThisFrame) Choose(0);
                    else if (page==2 ? keys.digit5Key.wasPressedThisFrame : keys.digit2Key.wasPressedThisFrame) Choose(1);
                    else if (page==2 ? keys.digit6Key.wasPressedThisFrame : keys.digit3Key.wasPressedThisFrame) Choose(2);
                    else if (page==0 && keys.digit4Key.wasPressedThisFrame) Buy(Upgrade.Boots);
                    else if (page==0 && keys.digit5Key.wasPressedThisFrame) Buy(Upgrade.CrystalTrade);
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
            if (Guest) { Session.Sell(); return; }
            long revenue = Bag.Sell(Rules);
            Notify(revenue == 0 ? "Рюкзак пуст" : $"Продано  +{revenue:N0}", revenue > 0);
        }

        private void Buy(Upgrade item)
        {
            if (!InReach) return;
            if (Guest) { Notify("Покупки делает хост"); return; }
            int cost = Bag.NextCost(item, Rules);
            if (cost == 0) Notify("Максимальный уровень");
            else if (Bag.Buy(item, Rules))
            {
                purchased = (int)item;
                purchaseTime = Time.unscaledTime;
                Notify($"{Upgrades[purchased]}   ·   открыт уровень {Bag.Level(item)}");
            }
            else Notify($"Не хватает {cost - Bag.Coins:N0}", true);
        }

        private static void Plate(Rect area, Texture2D texture)
        {
            if (texture) GUI.DrawTextureWithTexCoords(area,texture,new Rect(0,0,1,1));
            else Fill(area,Ink,12);
        }

        internal static void DrawReticle()
        {
            if (!reticle) reticle=Resources.Load<Texture2D>("Station/Reticle");
            float size=Mathf.Max(22,HudScale*29);
            var area=new Rect((Screen.width-size)/2,(Screen.height-size)/2,size,size);
            if (reticle) GUI.DrawTextureWithTexCoords(area,reticle,new Rect(0,0,1,1));
            else Fill(new Rect(Screen.width*.5f-2,Screen.height*.5f-2,4,4),Color.white,2);
        }

        private static void Field(float x)
        {
            if (!field) field=Resources.Load<Texture2D>("Station/Field");
            Plate(new Rect(x,22,248,81),field);
        }

        private static void Meter(float x,float y,float width,float value,Color color)
        {
            Fill(new Rect(x,y,width,6),Panel,3);
            if (value>0) Fill(new Rect(x,y,Mathf.Max(3,width*Mathf.Clamp01(value)),6),color,3);
        }

        private void Keycap(float x,float y,float width,string key,Color color)
        {
            Fill(new Rect(x,y,width,22),color,6);
            Text(new Rect(x,y,width,22),key,Panel,13,TextAnchor.MiddleCenter,true);
        }

        private void Dial(Rect area)
        {
            if (scope) GUI.DrawTextureWithTexCoords(area,scope,new Rect(0,0,1,1));
            else Fill(area,Rule,10);
        }

        private static void Fill(Rect area, Color tint, float radius = 0)
        {
            GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, tint, 0, radius);
        }

        // Atlas rows are measured from the top of the original 1254px illustrations.
        private static void Art(Texture2D atlas, float[] rows, int tile, float cx, float cy, float size)
        {
            if (!atlas) return;
            int row = tile / 3;
            float top = rows[row] + 4, bottom = rows[row+1] - 4;
            var uv = new Rect((tile % 3 * 418 + 4)/1254f, 1-bottom/1254f, 410/1254f, (bottom-top)/1254f);
            float width = size * Mathf.Min(1,410/(bottom-top));
            float height = size * Mathf.Min(1,(bottom-top)/410);
            GUI.DrawTextureWithTexCoords(new Rect(cx-width/2,cy-height/2,width,height),atlas,uv);
        }

        private void Icon(int tile, float x, float y, float size) => Art(minerals, MiningRows, tile,x,y,size);

        private void Text(Rect area, string value, Color tint, int size = 16,
            TextAnchor align = TextAnchor.MiddleLeft, bool bold = false)
        {
            label.fontSize = size;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.alignment = align;
            label.normal.textColor = tint;
            GUI.Label(area, value, label);
        }

        // Measure the whole price so the coin stays next to the last digit in every locale.
        private void Money(Rect area, string text, Color tint, int size, TextAnchor align = TextAnchor.MiddleCenter)
        {
            float diameter = size + 5;
            if (!coin) text += " мон.";
            priceLabel.text = text;
            label.fontStyle = FontStyle.Bold;
            label.fontSize = size;
            float space = coin ? diameter + 5 : 0;
            float width = label.CalcSize(priceLabel).x;
            while (width + space > area.width && label.fontSize > 10)
            {
                label.fontSize--;
                width = label.CalcSize(priceLabel).x;
            }
            float remaining = Mathf.Max(0, area.width - space - width);
            float left = area.x + (align == TextAnchor.MiddleRight ? remaining :
                align == TextAnchor.MiddleCenter ? remaining/2 : 0);
            Text(new Rect(left,area.y,width+2,area.height), text, tint, label.fontSize, TextAnchor.MiddleLeft, true);
            if (coin)
                GUI.DrawTextureWithTexCoords(new Rect(left+width+5,area.y+(area.height-diameter)/2,diameter,diameter),
                    coin,new Rect(0,0,1,1));
        }

        private bool Action(Rect area, string text, bool available, Color accent, bool money = false)
        {
            bool hover = area.Contains(Event.current.mousePosition);
            Fill(area, available ? (hover ? Color.Lerp(accent, Color.white, .2f) : accent) : Rule, 10);
            if (money) Money(area,text,available ? Panel : Muted,16);
            else Text(area,text,available ? Panel : Muted,16,TextAnchor.MiddleCenter,true);
            return GUI.Button(area, GUIContent.none, GUIStyle.none);
        }

        private void OnGUI()
        {
            if (!mountain || !counter || !view) return;
            if (!open && Event.current.type != EventType.Repaint) return;
            if (label == null) label = new GUIStyle(GUI.skin.label) { padding = new RectOffset() };
            var previous = GUI.matrix;
            float scale = HudScale;
            if (scale <= 0) return;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w = Screen.width / scale, h = Screen.height / scale;
            if (open) DrawPack(w,h);
            else DrawHud(w,h,scale);
            if (!open && Time.unscaledTime<prizeUntil)
            {
                int stage=MiningState.Stage(mountain.RemovedSamples,mountain.InitialSamples);
                var award=new Rect(w/2-234,h-215,468,40);
                Plate(award,ribbon);
                if (stage==10) Text(award,"Поздравляем. Теперь у вас ровный участок",Gold,17,TextAnchor.MiddleCenter,true);
                else Money(award,$"Добыто {stage*10}%   ·   премия +{prize:N0}",Gold,17);
            }
            if (Time.unscaledTime < expires)
            {
                var bar = new Rect(w/2-206,Driving ? 192 : h-(open ? 48 : 169),412,36);
                Plate(bar,ribbon);
                if (noticeWithCoin) Money(bar,notice,Gold,16);
                else Text(bar,notice,Gold,16,TextAnchor.MiddleCenter);
            }
            GUI.matrix = previous;
        }

        private void DrawTarget(float x, float y, Mineral kind)
        {
            Fill(new Rect(x-7,y-7,14,14),Ink,7);
            Fill(new Rect(x-5,y-5,10,10),Ice,5);
            Fill(new Rect(x-2,y-2,4,4),Panel,2);

            float left = x-132, top = y+65;
            Plate(new Rect(left,top,264,58),ribbon);
            Icon((int)kind,left+29,top+29,42);
            Text(new Rect(left+56,top+6,117,24),Names[(int)kind],Color.white,17,TextAnchor.MiddleLeft,true);
            Text(new Rect(left+56,top+29,120,21),"Цена за 1 ед.",Muted,13);
            Money(new Rect(left+157,top+6,94,46),$"{Bag.SalePrice(kind,Rules):N0}",Gold,18,TextAnchor.MiddleRight);
        }

        internal void ShowLockedTool(int slot)
        {
            if (!Bag.CanUnlock(slot)) Notify($"Сначала {ToolNames[slot-1]} · ур. {MiningState.Gate}");
            else Notify($"На станции  ·  {ToolNames[slot]}  {Rules.ToolCost(slot):N0}",true);
        }

        private string VehicleRequirement(int id) => id==2 ? "Нужен скайлифт" :
            !Bag.AutoSell ? "Нужен рюкзак III" : id==0 ? "Коронка · ур. 5" : "Плазма · ур. 5";

        private static readonly string[] MachineNames={"Ротор","Лазер","Аннигилятор","Автобуры"};
        private int AvailableModules => IndustrialTools.Available(mountain.RemovedSamples,mountain.InitialSamples);
        private bool Tuning(int key) => page==4 || (page==3 && key==2);
        private Machine Part(int key) => page==4 ? (Machine)key : Machine.Bores;
        private int VehicleSlot(int key) => key==1 && Bag.SkiffReady ? 2 : key;
        private string Requirement(Machine machine) => !Bag.CrawlerReady ? "Нужна буровая" :
            machine==Machine.Laser ? "Добыть 0,1% горы" : "Добыть 1% горы";

        private void Choose(int slot)
        {
            if (page==Report)
            {
                if (slot<2) Buy(slot==0 ? Upgrade.Reach : Upgrade.Jump);
                return;
            }
            if (page==0) { Buy((Upgrade)slot); return; }
            if (page>=3)
            {
                if (Session!=null) { Notify("Техника пока доступна в одиночной игре"); return; }
                if (!InReach) { Notify("Покупка на станции"); return; }
                if (Tuning(slot))
                {
                    Machine part=Part(slot);
                    if (Bag.MachineLevel(part)==MiningState.MachineLimit) Notify("Максимальный уровень");
                    else if (!Bag.CanTune(part,AvailableModules)) Notify(Requirement(part));
                    else if (!Bag.Tune(part,AvailableModules,Rules))
                        Notify($"Не хватает {Bag.TunePrice(part,Rules)-Bag.Coins:N0}",true);
                    else Notify($"{MachineNames[(int)part]} · ур. {Bag.MachineLevel(part)}");
                    return;
                }
                slot=VehicleSlot(slot);
                if (VehicleOwned(slot)) { Notify("Уже куплено"); return; }
                if (!Bag.CanBuyVehicle(slot)) { Notify(VehicleRequirement(slot)); return; }
                if (!Bag.BuyVehicle(slot,Rules))
                    Notify($"Не хватает {Rules.VehicleCost(slot,Bag.LiftLevel)-Bag.Coins:N0}",true);
                else Notify(slot==0 ? "Буровая в гараже · F" : slot==1 ? "Скайлифт · V для взлёта" :
                    $"Усилитель скайлифта · ур. {Bag.LiftLevel}");
                return;
            }
            slot+=(page-1)*3;
            if (Bag.SelectTool(slot)) Notify($"Выбрано  ·  {ToolNames[slot]}");
            else if (!InReach || !Bag.CanUnlock(slot)) ShowLockedTool(slot);
            else if (Guest) Notify("Покупки делает хост");
            else if (Bag.BuyTool(slot,Rules)) Notify($"Куплено  ·  {ToolNames[slot]}");
            else { Notify($"Не хватает {Rules.ToolCost(slot)-Bag.Coins:N0}",true); return; }
            if (Bag.SelectedSlot==slot) purchased=-1;
        }

        private void ToolIcon(int slot, float x, float y, float size)
        {
            var atlas=slot<3 ? handTools : advanced;
            float count=slot<3 ? 3 : 5;
            if (atlas)
                GUI.DrawTextureWithTexCoords(new Rect(x-size/2,y-size/2,size,size),atlas,
                    new Rect((slot<3 ? slot : slot-3)/count,0,1/count,1));
        }

        private bool VehicleOwned(int id) => id==0 ? Bag.CrawlerReady : id==1 ? Bag.SkiffReady :
            Bag.LiftLevel==MiningState.LiftLimit;

        private void DrawTuning(int key,float x,float y)
        {
            Machine part=Part(key);
            int level=Bag.MachineLevel(part);
            int next=Mathf.Min(level+1,MiningState.MachineLimit);
            bool full=next==level;
            int price=Bag.TunePrice(part,Rules);
            bool unlocked=Bag.CanTune(part,AvailableModules);
            bool ready=unlocked && InReach && Session==null && Bag.Coins>=price;
            var accent=Accents[key];
            var area=new Rect(x,y,192,405);
            Fill(area,area.Contains(Event.current.mousePosition) ? accent : Rule,16);
            Fill(new Rect(x+2,y+2,188,401),Card,15);
            Dial(new Rect(x+10,y+10,172,174));
            if (moduleIcons) GUI.DrawTextureWithTexCoords(new Rect(x+22,y+23,148,148),moduleIcons,
                new Rect((int)part*.25f,0,.25f,1));
            Text(new Rect(x,y+193,192,28),MachineNames[(int)part],Color.white,17,TextAnchor.MiddleCenter,true);
            for (int i=0;i<MiningState.MachineLimit;i++)
                Fill(new Rect(x+24+i*50,y+228,44,5),i<level ? accent : Rule,2);
            string state=full ? "Максимум" : !unlocked ? Requirement(part) : $"Уровень {level} → {next}";
            Text(new Rect(x,y+239,192,23),state,accent,14,TextAnchor.MiddleCenter,true);
            float radius=MiningState.Radius(part,next);
            string effect=part==Machine.Bores ? $"{MiningState.Steps(next)} шагов · {MiningState.BorePeriod(next):F2} с" :
                $"Темп +{Mathf.RoundToInt((MiningState.Rate(next)-1)*100)}%";
            Text(new Rect(x,y+267,192,23),$"Радиус {radius:0.#} м",Color.white,15,TextAnchor.MiddleCenter);
            Text(new Rect(x,y+292,192,23),effect,Muted,14,TextAnchor.MiddleCenter);
            Fill(new Rect(x+12,y+345,168,46),ready || full ? accent : Rule,10);
            var button=new Rect(x+18,y+345,156,46);
            if (full) Text(button,"Улучшено",Panel,16,TextAnchor.MiddleCenter,true);
            else Money(button,$"[{key+1}]   {price:N0}",ready ? Panel : Muted,16);
            if (GUI.Button(area,GUIContent.none,GUIStyle.none)) Choose(key);
        }

        private void DrawMachine(int key, float x, float y)
        {
            if (Tuning(key)) { DrawTuning(key,x,y); return; }
            bool vehicle=page==3;
            int slot=vehicle ? VehicleSlot(key) : key+(page-1)*3;
            bool owned=vehicle ? VehicleOwned(slot) : slot<Bag.OwnedTools;
            bool selected=!vehicle && slot==Bag.SelectedSlot;
            bool unlocked=vehicle ? Bag.CanBuyVehicle(slot) : Bag.CanUnlock(slot);
            int price=owned ? 0 : vehicle ? Rules.VehicleCost(slot,Bag.LiftLevel) : Rules.ToolCost(slot);
            var area=new Rect(x,y,192,405);
            var accent=Accents[key];
            Fill(area,selected ? Ice : area.Contains(Event.current.mousePosition) ? accent : Rule,16);
            Fill(new Rect(x+2,y+2,188,401),Card,15);
            Dial(new Rect(x+10,y+10,172,174));
            ToolIcon(vehicle ? (key==0 ? 7 : 6) : slot,x+96,y+97,158);
            string title=vehicle ? VehicleNames[slot] : ToolNames[slot];
            Text(new Rect(x+5,y+195,182,28),title,Color.white,16,TextAnchor.MiddleCenter,true);
            string state=owned ? (selected ? "В руках" : "Куплено") : unlocked ? "Доступно" :
                vehicle ? VehicleRequirement(slot) : $"{ShortNames[slot-1]} · ур. 5";
            Text(new Rect(x+4,y+226,184,25),state,selected ? Ice : accent,14,TextAnchor.MiddleCenter,true);
            string info=vehicle ? VehicleDetails[slot] : ToolDetails[slot];
            string detail=vehicle ? key==0 ? "F · у гаража" : slot==1 ? "V · взлёт и посадка" :
                $"Уровень {Bag.LiftLevel} / 3" : $"Уровень {Bag.Rank(slot)} / 10";
            Text(new Rect(x+5,y+263,182,23),info,Muted,14,TextAnchor.MiddleCenter);
            Text(new Rect(x+5,y+288,182,23),detail,Muted,14,TextAnchor.MiddleCenter);
            int shortcut=page==2 ? slot+1 : key+1;
            bool ready=owned || (unlocked && InReach && Bag.Coins>=price);
            Fill(new Rect(x+12,y+345,168,46),ready ? accent : Rule,10);
            var button=new Rect(x+18,y+345,156,46);
            if (owned) Text(button,vehicle ? "Открыто" : selected ? "Выбрано" : $"[{shortcut}]  Взять",Panel,16,TextAnchor.MiddleCenter,true);
            else Money(button,$"[{shortcut}]   {price:N0}",ready ? Panel : Muted,16);
            if (GUI.Button(area,GUIContent.none,GUIStyle.none)) Choose(key);
        }

        private void DrawTools(float center, float top)
        {
            Plate(new Rect(center-268,top-12,536,112),consolePlate);
            for (int i=0;i<ToolKeys.Length;i++)
            {
                bool active = i==(int)Equipped;
                bool owned = i<Bag.OwnedTools;
                float x=center+(i-2.5f)*84, y=top-(active ? 7 : 0);
                if (active) Fill(new Rect(x-37,y-3,74,95),Ice,13);
                Dial(new Rect(x-34,y,68,66));
                ToolIcon(i,x,y+33,61);
                if (!owned)
                {
                    Fill(new Rect(x-34,y,68,66),new Color(.055f,.064f,.14f,.54f),9);
                    Fill(new Rect(x+13,y+42,15,16),Ink,7);
                    Fill(new Rect(x+16,y+45,9,10),Muted,4);
                    Fill(new Rect(x+10,y+49,21,13),Ink,3);
                    Fill(new Rect(x+19,y+52,3,6),Gold,1);
                }
                else
                {
                    int rank=Bag.Rank(i);
                    for (int j=0;j<MiningState.AxisLimit*2;j++)
                        Fill(new Rect(x-29+j*6,y+61,4,3),j>=rank ? Rule : j<MiningState.Gate ? Ice : Apricot,1);
                }
                if (!active) Fill(new Rect(x-13,y+68,26,20),owned ? Rule : Panel,6);
                Text(new Rect(x-20,y+65,40,26),ToolKeys[i],active ? Panel : owned ? Color.white : Muted,
                    15,TextAnchor.MiddleCenter,true);
            }
        }

        private static float HudScale => Mathf.Min(1.35f, Mathf.Min(Screen.width / 1080f, Screen.height / 706f));

        internal static void DrawProgress(GUIStyle style, string amount, string percent, float fraction)
        {
            float scale = HudScale;
            if (scale <= 0) return;
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            float x = Screen.width/scale - 270;
            Field(x);
            Fill(new Rect(x+133,33,99,23),Panel,8);
            style.fontSize = 13;
            style.alignment = TextAnchor.MiddleCenter;
            style.normal.textColor = Ice;
            GUI.Label(new Rect(x+133,33,99,23),percent,style);
            style.alignment = TextAnchor.MiddleLeft;
            style.normal.textColor = Violet;
            GUI.Label(new Rect(x+16,33,111,23),"ДОБЫТО",style);
            style.normal.textColor = Color.white;
            style.fontSize = 21;
            GUI.Label(new Rect(x+16,54,216,29),amount,style);
            Meter(x+16,86,216,fraction,Violet);
            GUI.matrix = previous;
        }

        private void DrawHud(float w, float h, float scale)
        {
            Field(22);
            if (Driving)
            {
                if (Industry)
                {
                    Plate(new Rect(w-270,111,248,39),ribbon);
                    Text(new Rect(w-256,113,220,25),Modules[Module]+$"  ·  ур. {Bag.MachineLevel((Machine)Module)}",Module==2 ? Gold : Ice,15,TextAnchor.MiddleCenter,true);
                    Meter(w-254,139,216,Module==0 ? Stroke : Charge,Module==2 ? Apricot : Ice);
                    if (Module!=0)
                    {
                        Fill(new Rect(w/2-5,h/2-5,10,10),Ink,5);
                        Fill(new Rect(w/2-3,h/2-3,6,6),Charge>=1 ? Ice : Gold,3);
                    }
                }
                if (RecallFraction > 0)
                {
                    Plate(new Rect(w/2-130,24,260,46),ribbon);
                    Text(new Rect(w/2-130,25,260,32),"Возврат в гараж",Gold,15,TextAnchor.MiddleCenter,true);
                    Meter(w/2-112,57,224,RecallFraction,Gold);
                }
                else if (Time.unscaledTime < HelpUntil)
                {
                    var controls = new Rect(w/2-250,24,500,Industry ? 91 : 65);
                    Plate(controls,consolePlate);
                    Text(new Rect(w/2-250,29,500,26),"W S   ход     A D   поворот     ЛКМ   бурить",Ice,16,TextAnchor.MiddleCenter,true);
                    if (Industry) Text(new Rect(w/2-250,81,500,25),"1  Бур    2  Лазер    3  Аннигилятор    Пробел  тормоз",Gold,14,TextAnchor.MiddleCenter);
                    Text(new Rect(w/2-250,55,500,26),"L   фары     F   выйти     G  2 с   гараж     H   помощь",Muted,15,TextAnchor.MiddleCenter);
                }
            }
            else if (Flying)
            {
                Plate(new Rect(w/2-278,h-96,556,76),consolePlate);
                string info=RecallFraction>0 ? $"На базу · {Mathf.Clamp01(RecallFraction):P0}" :
                    $"Скайлифт   ·   высота {transform.position.y:F0} м   ·   радиус {14+5*LiftLevel} м";
                Text(new Rect(w/2-270,h-91,540,27),info,Ice,16,TextAnchor.MiddleCenter,true);
                Text(new Rect(w/2-270,h-63,540,25),"Space ↑    Ctrl ↓    Shift ускорение    V посадка    G 2 с на базу",Color.white,14,TextAnchor.MiddleCenter);
                Meter(w/2-250,h-34,500,RecallFraction>0 ? RecallFraction : Charge,RecallFraction>0 ? Gold : Ice);
            }
            else DrawTools(w/2,h-117);
            Money(new Rect(38,29,164,27),$"{Bag.Coins:N0}",Gold,19,TextAnchor.MiddleLeft);
            Keycap(211,32,42,Driving ? "H  ?" : "TAB",Violet);
            Text(new Rect(38,56,216,24),$"Рюкзак   {Bag.Load:N0} / {Capacity:N0}",Color.white,15);
            float fraction = Mathf.Clamp01((float)Bag.Load / Capacity);
            Meter(38,86,216,fraction,fraction>=.9f ? Apricot : Ice);
            float row=111;
            if (Bag.AutoSell)
            {
                var badge=new Rect(22,row,248,35);
                Plate(badge,ribbon);
                if (Time.unscaledTime<saleUntil) Money(new Rect(34,row,224,35),$"Автопродажа  +{recentSales:N0}",Gold,15);
                else Text(badge,"Автопродажа включена",Ice,14,TextAnchor.MiddleCenter,true);
                row+=41;
            }
            if (Session==null && Industry && Bag.CrawlerReady && (!Driving || ActiveBores>0))
            {
                Plate(new Rect(22,row,248,35),ribbon);
                if (!Driving) Keycap(36,row+6,25,"Q",Violet);
                Text(new Rect(70,row,174,35),ActiveBores==0 ? "Автобуры   0 / 2" : $"Шаги   A {Bag.Bore(0).Remaining}   ·   B {Bag.Bore(1).Remaining}",Color.white,14,TextAnchor.MiddleCenter,true);
                row+=41;
            }
            if (Session!=null)
            {
                Plate(new Rect(22,row,248,35),ribbon);
                Text(new Rect(22,row,248,35),Session.Ready ? (Transmitting ? "●   Микрофон включён" : $"№{Session.LocalId+1}   ·   {Session.Count} / 4   ·   T  голос") :
                    "LAN   ·   ждём напарника",Ice,14,TextAnchor.MiddleCenter,true);
            }
            if (!InReach) DrawBeacon(w,h,scale);
            if (Driving) return;
            Plate(new Rect(w-199,111,177,35),ribbon);
            Keycap(w-187,117,25,"L",lampOn ? Gold : Muted);
            Text(new Rect(w-160,111,128,35),lampOn ? "Фонарь вкл." : "Фонарь выкл.",lampOn ? Gold : Muted,14,TextAnchor.MiddleCenter);
            if (CanFly && !Flying)
            {
                Plate(new Rect(22,row,248,35),ribbon);
                Keycap(36,row+6,25,"V",Apricot);
                Text(new Rect(70,row,174,35),"Скайлифт",Color.white,14,TextAnchor.MiddleCenter,true);
            }
            if (VehiclePrompt != null)
            {
                var prompt = new Rect(w/2-211,h/2+74,422,42);
                Plate(prompt,ribbon);
                Text(prompt,VehiclePrompt,Ice,16,TextAnchor.MiddleCenter,true);
                return;
            }
            bool targeting = AimedOre.HasValue && Cursor.lockState == CursorLockMode.Locked;
            if (targeting)
                DrawTarget(w/2,h/2,AimedOre.Value);
            if (InReach)
            {
                var prompt = new Rect(w/2-146,h/2+(targeting ? 134 : 78),292,42);
                Plate(prompt,ribbon);
                Text(prompt,"[ E ]   Продажа и мастерская",Ice,17,TextAnchor.MiddleCenter);
            }
        }

        private void DrawBeacon(float w,float h,float scale)
        {
            Vector3 p=view.WorldToScreenPoint(counter.position+Vector3.up*3.5f);
            float x=p.z>0 ? Mathf.Clamp(p.x/scale,64,w-64) : p.x<Screen.width*.5f ? w-64 : 64;
            float y=p.z>0 ? Mathf.Clamp(h-p.y/scale,272,h-200) : h/2;
            // Keep the drill sight and ore readout clear even in a tunnel.
            if (Mathf.Abs(x-w/2)<185 && Mathf.Abs(y-h/2)<170) y=h/2-106;
            int meters=Mathf.RoundToInt(Distance);
            if (meters!=markerMeters)
            {
                markerMeters=meters;
                markerLabel=$"{meters} м";
            }
            Fill(new Rect(x-37,y+12,74,25),Ink,12);
            if (beacon) GUI.DrawTextureWithTexCoords(new Rect(x-26,y-36,52,52),beacon,new Rect(0,0,1,1));
            Text(new Rect(x-37,y+12,74,25),markerLabel,Gold,14,TextAnchor.MiddleCenter,true);
            if (x<=64 || x>=w-64)
            {
                bool left=x<=64;
                Text(new Rect(left ? x-54 : x+26,y-29,28,34),left ? "‹" : "›",Gold,32,TextAnchor.MiddleCenter,true);
            }
        }

        private void DrawPack(float w, float h)
        {
            Fill(new Rect(0,0,w,h),new Color(.045f,.055f,.14f,.46f));
            float x = w/2-506, y = h/2-294;
            Fill(new Rect(x-3,y+6,1018,592),new Color(0,0,0,.26f),26);
            if (survey) GUI.DrawTextureWithTexCoords(new Rect(x,y,1012,588),survey,new Rect(0,0,1,1));
            else Fill(new Rect(x,y,1012,588),Panel,24);
            if (beacon) GUI.DrawTextureWithTexCoords(new Rect(x+24,y+13,70,70),beacon,new Rect(0,0,1,1));
            Text(new Rect(x+105,y+12,440,36),InReach ? "Горная станция" : "Снаряжение",
                Color.white,28,TextAnchor.MiddleLeft,true);
            string stationInfo = $"{ToolNames[Bag.SelectedSlot]}   ·   уровень {Bag.Rank(Bag.SelectedSlot)} / 10";
            if (Bag.SelectedSlot==Bag.OwnedTools-1 && Bag.OwnedTools<MiningState.ToolCount)
                stationInfo+=Bag.CanUnlock(Bag.OwnedTools) ? "   ·   следующий доступен" : "   ·   следующий с 5 ур.";
            Text(new Rect(x+106,y+49,510,25),InReach ? stationInfo :
                $"До станции {Distance:F0} м  ·  подойди, чтобы торговать",Muted,15);
            if (Action(new Rect(x+574,y+22,116,46),"Сводка",page==Report,Ice)) page=page==Report ? 0 : Report;
            Fill(new Rect(x+701,y+22,185,46),Card,23);
            Money(new Rect(x+711,y+22,165,46),$"{Bag.Coins:N0}",Gold,21);
            if (Action(new Rect(x+906,y+22,81,46),"ESC   ×",false,Ice)) Close();
            Fill(new Rect(x+24,y+91,964,1),Rule);
            DrawCargo(x+26,y+110);
            if (page==0)
            {
                DrawSharedUpgrade(Upgrade.Boots,x+386,y+493);
                DrawSharedUpgrade(Upgrade.CrystalTrade,x+692,y+493);
            }
            for (int i=0;i<Pages.Length;i++)
                if (Action(new Rect(x+386+i*122,y+105,117,39),Pages[i],page==i,Ice)) page=i;
            if (page==Report) { DrawReport(x+386,y+158); return; }
            for (int i = 0; i < 3; i++)
            {
                if (page!=0) DrawMachine(i,x+386+i*204,y+158);
                else DrawUpgrade((Upgrade)i,x+386+i*204,y+158);
            }
        }

        private void DrawReport(float x,float y)
        {
            int removed=mountain.RemovedSamples, total=Mathf.Max(1,mountain.InitialSamples);
            int stage=MiningState.Stage(removed,total);
            Fill(new Rect(x,y,600,117),Card,15);
            string title=stage==10 ? "Поздравляем. Теперь у вас ровный участок" :
                $"Добыто {100d*removed/total:F2}%    ·    цель {(stage+1)*10}%";
            Text(new Rect(x+18,y+9,560,31),title,Color.white,19,TextAnchor.MiddleLeft,true);
            for (int i=0;i<10;i++)
                Meter(x+19+i*57,y+53,50,(10f*removed/total)-i,i<stage ? Gold : Ice);
            Text(new Rect(x+18,y+71,275,31),$"{removed:N0} ед. добыто",Muted,15);
            if (stage<10) Money(new Rect(x+290,y+71,286,31),$"Премия +{Rules.Reward(stage+1):N0}",Gold,16,TextAnchor.MiddleRight);
            else Text(new Rect(x+290,y+71,286,31),"Все 10 этапов пройдены",Gold,15,TextAnchor.MiddleRight);
            void Stat(int col,int row,string caption,string value,Color tint,bool cash=false)
            {
                float left=x+col*306, top=y+128+row*62;
                Fill(new Rect(left,top,294,55),Card,10);
                Text(new Rect(left+13,top+3,268,22),caption,Muted,13);
                var line=new Rect(left+13,top+22,268,30);
                if (cash) Money(line,value,tint,17,TextAnchor.MiddleLeft);
                else Text(line,value,tint,17,TextAnchor.MiddleLeft,true);
            }
            int seconds=Bag.PlayedSeconds;
            Stat(0,0,"Время в мире",$"{seconds/3600:D2}:{seconds/60%60:D2}:{seconds%60:D2}",Ice);
            Stat(0,1,"Удары с добычей",$"{Bag.ProductiveHits:N0}",Violet);
            Stat(0,2,"Продажи",$"{Bag.Shipments:N0}",Ice);
            Stat(1,0,"Выручка от продаж",$"{Bag.Sales:N0}",Gold,true);
            Stat(1,1,"Получено премий",$"{Bag.Bonuses:N0}",Gold,true);
            Stat(1,2,"Всего заработано",$"{Bag.Sales+Bag.Bonuses:N0}",Gold,true);
            DrawSharedUpgrade(Upgrade.Reach,x,y+332);
            DrawSharedUpgrade(Upgrade.Jump,x+306,y+332);
        }

        private void DrawCargo(float x, float y)
        {
            Text(new Rect(x,y,161,30),"Добыча",Color.white,21,TextAnchor.MiddleLeft,true);
            Text(new Rect(x+160,y,164,30),$"{Bag.Load:N0} / {Capacity:N0}",Ice,16,TextAnchor.MiddleRight,true);
            Fill(new Rect(x,y+40,324,6),Rule,3);
            float ratio = Mathf.Clamp01((float)Bag.Load / Capacity);
            if (ratio > 0) Fill(new Rect(x,y+40,324*ratio,6),ratio > .9f ? Gold : Ice,3);
            for (int i = 0; i < Names.Length; i++)
            {
                float row = y+57+i*48;
                var kind = (Mineral)i;
                int count = Bag.Amount(kind), price = Bag.SalePrice(kind,Rules);
                Icon(i,x+20,row+21,42);
                long total = (long)count*price;
                bool stacked = total >= 10000 || price >= 10000;
                Text(new Rect(x+49,row,109,stacked ? 20 : 42),Names[i],count>0 ? Color.white : Muted,16);
                var unit = stacked ? new Rect(x+49,row+21,152,20) : new Rect(x+148,row,100,42);
                Money(unit,$"{count} × {price:N0}",Muted,stacked ? 12 : 14,
                    stacked ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight);
                if (count > 0)
                    Money(new Rect(x+204,row,120,42),$"{total:N0}",Gold,15,TextAnchor.MiddleRight);
                else Text(new Rect(x+254,row,70,42),"—",Muted,15,TextAnchor.MiddleRight);
            }
            if (Bag.AutoSell)
                Text(new Rect(x+105,y,76,30),"АВТО",Ice,12,TextAnchor.MiddleLeft,true);
            string sale = InReach ? $"[ R ]   Продать за {Bag.Value(Rules):N0}" : $"Стоимость   {Bag.Value(Rules):N0}";
            if (Action(new Rect(x,y+405,324,48),sale,InReach && Bag.Load>0,Gold,true) && InReach) Sell();
        }

        private void DrawSharedUpgrade(Upgrade item,float x,float y)
        {
            bool trade=item==Upgrade.CrystalTrade;
            int level=Bag.Level(item), price=Bag.NextCost(item,Rules);
            bool ready=InReach && !Guest && price>0 && Bag.Coins>=price;
            var accent=trade ? Gold : Ice;
            var area=new Rect(x,y,294,70);
            Fill(area,area.Contains(Event.current.mousePosition) ? accent : Rule,15);
            Fill(new Rect(x+2,y+2,290,66),Card,14);
            if (item==Upgrade.Reach) ToolIcon(0,x+31,y+35,52);
            else if (trade) Icon((int)Mineral.Crystal,x+31,y+35,52);
            else if (boots) GUI.DrawTextureWithTexCoords(new Rect(x+5,y+9,52,52),boots,new Rect(0,0,1,1));
            string title=trade ? "Цена кристаллов" : item==Upgrade.Boots ? "Ходьба и бег" : Upgrades[(int)item];
            Text(new Rect(x+60,y+6,227,26),$"{title}   {level}/{MiningState.Limit(item)}",Color.white,16,TextAnchor.MiddleLeft,true);
            int step=trade ? MiningState.TradePercent : item==Upgrade.Jump ? 15 : MiningState.StepPercent;
            string next=price>0 ? $" → +{(level+1)*step}%" : "";
            string benefit=item==Upgrade.Reach ? $"+{Bag.ReachBonus:0.##} м"+(price>0 ? " (+0,75)" : "") : $"+{level*step}%{next}";
            Text(new Rect(x+60,y+32,114,29),benefit,accent,13);
            int key=page==Report ? (int)item-4 : (int)item+1;
            var button=new Rect(x+173,y+32,112,29);
            Fill(button,ready ? accent : Rule,8);
            if (price==0) Text(button,"Улучшено",Muted,13,TextAnchor.MiddleCenter,true);
            else Money(button,$"[{key}] {price:N0}",ready ? Panel : Muted,13);
            if (GUI.Button(area,GUIContent.none,GUIStyle.none))
            {
                if (InReach) Buy(item);
                else Notify("Улучшения доступны на станции");
            }
        }

        private void DrawUpgrade(Upgrade item, float x, float y)
        {
            int i = (int)item, level = Bag.Level(item), price = Bag.NextCost(item,Rules);
            bool max = price == 0;
            bool available = InReach && !max && Bag.Coins >= price;
            var area = new Rect(x,y,192,325);
            bool hover = area.Contains(Event.current.mousePosition);
            float age = Time.unscaledTime - purchaseTime;
            bool fresh = purchased == i && age < 1.4f;
            var accent = Accents[i];
            Fill(area, fresh || hover ? accent : Rule,16);
            Fill(new Rect(x+2,y+2,188,321),Card,15);
            Dial(new Rect(x+43,y+6,106,106));
            int limit=MiningState.Limit(item);
            int tier = Mathf.Clamp(((max || fresh ? level : level+1)*3+limit-1)/limit,1,3);
            float pulse = fresh ? Mathf.Sin(Mathf.Clamp01(age/.5f)*Mathf.PI)*8 : 0;
            Art(tools,UpgradeRows,i*3+tier-1,x+96,y+59,95+pulse+(hover ? 4 : 0));
            for (int dot=0; dot<limit; dot++)
                Fill(new Rect(x+23+(150/limit)*dot,y+118,150/limit-4,5), dot < level ? accent : Rule,2);
            Text(new Rect(x+10,y+136,172,30),Upgrades[i],Color.white,20,TextAnchor.MiddleCenter,true);
            string status = fresh ? $"Уровень {level} открыт!" : max ? "Максимум" : $"Ур. {level}   →   {level+1}";
            Text(new Rect(x+8,y+170,176,24),status,accent,15,TextAnchor.MiddleCenter,true);
            bool current = fresh || max;
            string benefit = item == Upgrade.Head ? (current ? $"Радиус ×{Bag.RadiusFactor:F2}" : "+7,6% радиуса") :
                item == Upgrade.Speed ? (current ? $"Темп ×{Bag.SpeedFactor:F1}" : "+12% к темпу") : "Вместимость";
            string detail = item == Upgrade.Head ? (current ? $"Сила ×{Bag.StrengthFactor:F2}" : "+11% силы") : item == Upgrade.Speed ? "ударов" :
                current ? $"{Capacity:N0} ед." : $"{Capacity:N0} → {Capacity*2:N0}";
            if (item == Upgrade.Pack && tier == 3)
                benefit = Bag.AutoSell ? "Автопродажа вкл." : "+ Автопродажа";
            Text(new Rect(x+8,y+203,176,22),benefit,Muted,15,TextAnchor.MiddleCenter);
            Text(new Rect(x+8,y+224,176,22),detail,Muted,15,TextAnchor.MiddleCenter);
            Fill(new Rect(x+12,y+265,168,46), available ? accent : Rule,10);
            var button = new Rect(x+18,y+265,156,46);
            if (max) Text(button,"Улучшено",Muted,15,TextAnchor.MiddleCenter,true);
            else Money(button,fresh ? $"Далее  {price:N0}" : $"[{i+1}]   {price:N0}",available ? Panel : Muted,16);
            if (GUI.Button(area,GUIContent.none,GUIStyle.none))
            {
                if (InReach) Buy(item);
                else Notify("Улучшения доступны на станции");
            }
        }
    }
}
