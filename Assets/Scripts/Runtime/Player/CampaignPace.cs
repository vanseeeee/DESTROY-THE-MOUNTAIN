#if UNITY_EDITOR
using System;
using DestroyTheMountain.Mountain;
using UnityEditor;
using UnityEngine;

namespace DestroyTheMountain.Player
{
    // An estimate for one solo route, not a timed playthrough. Sample the generator
    // directly so changes to tool diameter, prices and the mountain affect the report.
    internal static class CampaignPace
    {
        [MenuItem("Tools/Destroy the Mountain/Estimate solo campaign")]
        internal static void Estimate()
        {
            var rules=new MiningBalance();
            var terrain=new RockField(42);
            int total=terrain.InitialSamples;
            long value=0;
            int width=MountainDensity.Across*MountainDensity.CellsPerChunkAxis;
            for (int z=0;z<width;z++)
            for (int x=0;x<width;x++)
            for (int y=0;y<terrain.Heights[z*(width+1)+x];y++)
                if (terrain.Read(x,y,z)>0) value+=rules.Price(terrain.MaterialAt(x,y,z,42));
            double average=(double)value/total;
            double seconds=0, units=0, cash=0;
            int stage=0;

            // Sweep a fresh strip across the southern slope, sampling at 1.35 radii.
            int Yield(float radius)
            {
                var field=new RockField(terrain.Heights,total);
                int hits=0, x=width/2;
                float spacing=MountainDensity.Spacing;
                int n=Mathf.CeilToInt(radius/spacing);
                for (float z=-245;z<170;z+=radius*1.35f)
                {
                    int k=(int)((z+MountainDensity.HalfWidth)/spacing);
                    float y=field.Heights[k*(width+1)+x]-.34f*radius/spacing;
                    if (y<0) continue;
                    hits++;
                    for (int i=x-n;i<=x+n;i++)
                    for (int j=Math.Max(0,(int)y-n);j<=y+n;j++)
                    for (int a=k-n;a<=k+n;a++)
                    {
                        float d=Mathf.Sqrt((i-x)*(i-x)+(j-y)*(j-y)+(a-k)*(a-k))*spacing;
                        if (d<radius) field.Remove(i,j,a,(radius-d)*1.7f,out _);
                    }
                }
                return Math.Max(1,field.RemovedSamples/Math.Max(1,hits));
            }

            void MineUntil(double cost,float radius,float period)
            {
                int yield=Yield(radius);
                while (units<total && cash<cost)
                {
                    double mined=Math.Min(yield,total-units);
                    seconds+=period;
                    units+=mined;
                    cash+=average*mined;
                    while (stage<MiningState.Stage((int)units,total)) cash+=rules.Reward(++stage);
                }
                cash-=cost;
            }

            for (int i=0;i<5;i++)
            {
                var tool=new ToolCycle((HandTool)i);
                double cost=i==0 ? rules.packCosts[0]+rules.packCosts[1]+rules.packCosts[2] : 0;
                for (int j=0;j<3;j++) cost+=rules.headCosts[j]*rules.upgradeScale[i];
                for (int j=0;j<2;j++) cost+=rules.speedCosts[j]*rules.upgradeScale[i];
                cost+=i==4 ? rules.skiffCost : rules.ToolCost(i+1);
                MineUntil(cost,3.2f*tool.Radius,tool.BasePeriod);
            }
            double firstFlight=seconds;
            for (int i=0;i<=MiningState.LiftLimit;i++)
                MineUntil(i==MiningState.LiftLimit ? double.PositiveInfinity : rules.liftCosts[i],
                    14+5*i,rules.LiftDelay(i));
            Debug.Log($"Campaign estimate, seed 42. {total} samples, {value} base coins. " +
                $"Continuous fire: skiff {firstFlight/60:F1} min, finish {seconds/60:F1} min. " +
                $"At 40/50/60% effective duty: {seconds/24:F0}/{seconds/30:F0}/{seconds/36:F0} min.");
        }
    }
}
#endif
