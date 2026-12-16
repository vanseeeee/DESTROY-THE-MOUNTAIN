using UnityEngine;

namespace DestroyTheMountain.Player
{
    internal sealed partial class ToolGeometry
    {
        internal enum DeliveryPart { Cab, Axle, Tipper, Load, Heap, Clod, Ram }
        private const int Sun=0xffb52b, Orange=0xe47723, Glass=0x275975, Soil=0x995638;

        internal Mesh Delivery(DeliveryPart part)
        {
            vertices.Clear(); colors.Clear(); indices.Clear();
            switch (part)
            {
                case DeliveryPart.Cab: TruckCab(); break;
                case DeliveryPart.Axle: TruckAxle(); break;
                case DeliveryPart.Tipper: TruckBed(); break;
                case DeliveryPart.Load:
                    Section(Y*60,Y*905,1690,929,1660,940,Soil);
                    Section(Y*905,Y*1270,1660,940,840,530,0xb67546);
                    break;
                case DeliveryPart.Heap:
                    Section(-Y*25,Y*385,1850,1480,1200,1100,0x844732);
                    Section(Y*385,Y*890,1200,1100,554,596,Soil);
                    Section(Y*890,Y*1100,554,596,245,225,0xb67546);
                    for (int i=0;i<36;i++)
                    {
                        float a=i*2.4f, r=250+(i*431)%1680;
                        Vector3 p=X*(r*Mathf.Cos(a))+Z*(r*.86f*Mathf.Sin(a))+Y*Mathf.Max(18,1190-r*.74f);
                        int size=69+i*97%151;
                        Tube(p-Y*60,p+Y*size,size*1.35f,size*.58f,i%3==0 ? 0x7d4637 : 0xad6741,6);
                    }
                    break;
                case DeliveryPart.Ram:
                    for (int side=-1;side<=1;side+=2)
                    {
                        var z=Z*(side*818);
                        Tube(z,z+Y*1000,72,72,Edge);
                        Tube(z,z+Y*548,114,114,Iron);
                        Tube(z+Y*456,z+Y*527,131,131,Sun);
                    }
                    break;
                case DeliveryPart.Clod:
                    Tube(-Y*107,Y*78,119,76,0xb57147,6);
                    break;
            }
            return Finish("Delivery "+part);
        }

        private void TruckCab()
        {
            Housing(Y*910,5820,494,1760,140,Ink);
            Housing(Y*1190-X*680,4310,234,2030,89,Iron);
            Housing(X*1960+Y*1720,1950,1130,2110,185,Orange);
            Housing(X*1910+Y*2380,1790,1470,2080,211,Ink);
            Housing(X*1940+Y*2480,1540,903,2132,130,Glass);
            Housing(X*1930+Y*3120,2040,207,2300,76,Sun);
            Housing(X*2030+Y*1680,2070,763,2180,110,Sun);
            Housing(X*3040+Y*1610,172,654,1610,68,Rubber);
            Housing(X*2970+Y*934,560,341,2360,86,Iron);
            for (int i=0;i<5;i++) Housing(X*3140+Y*(1410+101*i),63,42,1280,17,Ink);
            for (int side=-1;side<=1;side+=2)
            {
                Vector3 edge=Z*(side*1080);
                Housing(edge+Y*2500+X*1710,106,998,87,28,Ink);
                Housing(edge+Y*2520+X*1490,209,700,68,54,0x488ba2);
                Housing(edge+Y*1720+X*1490,239,83,115,23,Rubber);
                Housing(edge+Y*1380+X*2070,1590,120,330,38,Orange);
                Housing(edge+Y*790+X*830,690,539,274,68,Ink);
                for (int j=0;j<3;j++)
                    Housing(edge+Y*(570+j*182)+X*850,565,59,336,19,Edge);
                Housing(Z*(side*938)+X*3080+Y*1570,200,331,253,71,Ivory);
                Housing(edge+Y*1030-X*2830,192,166,200,52,0xff4734);
                Tube(edge+X*2460+Y*2670,edge*1.29f+X*2460+Y*2670,36,36,Ink);
                Housing(edge*1.25f+X*2460+Y*2530,154,365,169,62,Rubber);
                var beacon=X*1870+Z*(side*728);
                Tube(beacon+Y*3210,beacon+Y*3260,148,150,Ink);
                Tube(beacon+Y*3260,beacon+Y*3410,116,76,Orange);
            }
            for (int i=0;i<4;i++)
                Housing(X*(1650+285*i)+Y*1680,130,68,2190,21,Ivory);
            Tube(X*810+Y*1230+Z*810,X*810+Y*3510+Z*810,82,82,Iron);
            Tube(X*810+Y*3460+Z*810,X*675+Y*3620+Z*810,82,82,Rubber);
        }

        private void TruckAxle()
        {
            for (int side=-1;side<=1;side+=2)
            {
                var z=Z*side;
                Tube(z*680,z*1125,592,592,Ink,24);
                Tube(z*1125,z*1190,570,479,Rubber,24);
                Tube(z*1190,z*1220,353,323,Iron,20);
                Tube(z*1220,z*1240,249,221,Sun,16);
                Tube(z*1240,z*1280,116,110,Ink);
                for (int j=0;j<8;j++)
                {
                    Vector3 pin=(X*Mathf.Cos(j*Mathf.PI/4)+Y*Mathf.Sin(j*Mathf.PI/4))*173;
                    Tube(pin+z*1240,pin+z*1260,29,27,Edge,6);
                }
            }
        }

        // Local pivot sits on the rear hinge. Leave the discharge end open.
        private void TruckBed()
        {
            Housing(X*1760,3670,202,2250,65,Orange);
            Housing(X*3480+Y*688,210,1520,2360,83,Sun);
            for (int side=-1;side<=1;side+=2)
            {
                Vector3 edge=Z*(side*1090);
                Housing(edge+X*1660+Y*528,3650,1100,132,147,Orange);
                Housing(edge+X*1640+Y*1075,3820,142,232,54,Sun);
                Housing(edge+X*1720+Y*64,3520,112,185,42,Sun);
                for (int i=0;i<6;i++)
                {
                    var p=edge+X*(113+i*624);
                    Housing(p+Y*549,143,988,222,41,Sun);
                    Housing(p+Y*855,112,118,243,20,Ivory);
                }
                Tube(edge,edge*1.14f,136,111,Iron);
            }
        }
    }
}
