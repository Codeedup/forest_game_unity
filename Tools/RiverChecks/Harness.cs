using System;
using System.Linq;
using System.IO;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Reflection;
using Underfoot;
using UnityEngine;
using State=Underfoot.UnderfootRiver.State;
using River=Underfoot.UnderfootRiver;

class Program
{
    static River r;
    static int assertions, completed;
    static readonly Vector3 bank = new(0,.14f,-.45f);
    static readonly string source = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Layout.txt"));
    static Vector3[] Positions(string key)
    {
        string line=source.Split('\n').Single(x=>x.Contains("Vector3[] "+key+" ="));
        return Regex.Matches(line,@"new Vector3\(([^)]+)\)").Select(m=>{
            var p=m.Groups[1].Value.Split(',').Select(x=>float.Parse(x.Trim().TrimEnd('f'),CultureInfo.InvariantCulture)).ToArray();
            return new Vector3(p[0],p[1],p[2]);
        }).ToArray();
    }
    static readonly Vector3[] starts = Positions("starts"), ends=Positions("sockets");
    static void Test(bool ok,string message)
    {
        assertions++;
        if(!ok) throw new InvalidOperationException(message);
    }
    static bool Close(float x,float y)=>MathF.Abs(x-y)<.0001f;
    static bool Near(Vector3 a,Vector3 b)=>Vector3.Distance(a,b)<.0001f;
    static void Call(string method) => typeof(River).GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(r,null);
    static void Step(int n=1)
    {
        for(int k=0;k<n;k++)
        {
            if(!r.demo.settings.Paused) Time.time+=.02f;
            Call("FixedUpdate"); Call("Update");
        }
    }
    static void Aim(int i)
    {
        var player=r.demo.player;
        player.orbit.transform.forward=(starts[i]-player.transform.position-Vector3.up*(player.Height*.8f)).normalized;
        Call("Update");
        Test(r.Focus==i && r.stones.Count(x=>x.focus.gameObject.activeSelf)==1 && r.stones[i].focus.gameObject.activeSelf,"focus "+i);
    }
    static void CheckReset()
    {
        Test(!r.Restored && !r.Awakening && !r.Obstructed && r.Awakenings==0 && r.Freed==0 && r.Flow==0 && r.Focus==-1 && r.Moving==-1,"reset logical state");
        Test(Close(r.water.values["_Front"],.68f) && r.water.values["_Seep"]==0 && r.home.Welcome==0 && Close(r.lamps[0].intensity,.36f) && Close(r.lamps[1].intensity,.78f),"reset visual values");
        Test(!r.thread.enabled && r.sparks.emitted==0 && r.swarm.emitted==0 && r.demo.player.CastPose==0,"reset spell effects");
        Test(!r.wisp.enabled && r.wisp.intensity==0 && !r.crown.enabled &&
             r.stones.All(s=>!s.corona.enabled) && r.water.values["_Surge"]==0,"reset staged lights");
        for(int i=0;i<3;i++) Test(r.stones[i].state==State.Lodged && Near(r.stones[i].body.position,starts[i]) && !r.stones[i].focus.gameObject.activeSelf,"reset stone "+i);
    }
    static void Load(bool reduced=false)
    {
        r=new River {demo=new(), water=new(), home=new(), lamps=[new(),new()], sparks=new(), swarm=new(), thread=new(), hand=new(), crown=new(), wisp=new(),
            stones=Enumerable.Range(0,3).Select(i=>new River.Stone {bed=starts[i],socket=ends[i],body=new(),rune=new(),focus=new(),corona=new()}).ToArray(),
            ripples=[new(),new(),new()], blooms=[new(),new()]};
        r.demo.settings.ReducedEffects=reduced;
        r.ripples[0].transform.position=new Vector3(1.1f,.078f,.3f);
        r.ripples[2].transform.position=new Vector3(-1.1f,.078f,.3f);
        r.blooms[0].bounds.center=new(1,.25f,.3f);
        r.blooms[1].bounds.center=new(-1,.25f,.3f);
        r.demo.player.transform.position=bank;
        Call("Start");
        CheckReset();
    }
    static void Complete(int i)
    {
        int before=r.Freed;
        Aim(i);
        Test(r.Cast() && r.Moving==i && !r.Cast() && r.thread.enabled && r.stones[i].state==State.Moving,"casting and duplicate lock "+i);
        Step(42);
        Test(r.Moving==i && r.Freed==before && !r.Restored && !r.Awakening && !r.Cast() && r.demo.player.CastPose>.97f,"mid-cast lock and gesture");
        bool reduced = r.demo.settings.ReducedEffects;
        Test(r.wisp.enabled!=reduced && r.stones[i].corona.enabled!=reduced,"moving light and reduced mode");
        Test(Near(r.thread.points[12],r.stones[i].body.position)&&Near(r.thread.points[24],ends[i]),"spell thread points");
        Test(r.stones[i].body.position.y>(starts[i].y+ends[i].y)*.5f+.27f,"arc lift");
        Step(41);
        Test(r.Freed==before+1 && r.Moving==-1 && r.stones[i].state==State.Resting && !r.thread.enabled && Near(r.stones[i].body.position,ends[i]),"landed "+i);
        Test(Close(r.water.values["_Seep"],r.Freed/3f),"partial flow fraction");
        Test(r.demo.soundscape.lastCue==before+1,"music cue follows landing count");
        if(before<2) Test(r.Awakenings==0 && !r.Restored && r.Flow==0,"premature completion");
        else Test(r.Awakenings==1 && r.Restored && r.Awakening && !r.Cast(),"completed and locked");
        Step(13);
        Test(r.crown.enabled && r.stones.Count(s=>s.corona.enabled)==r.Freed,"permanent light at each socket");
        // Keep the final rays more than twice as bright as the second landing
        // while preserving the waterfall and Moon seal in the centre of the burst.
        Test(reduced ? !r.wisp.enabled && r.water.values["_Surge"]==0 && r.crown.values["_Radiance"]<.1f :
            r.wisp.enabled && r.water.values["_Surge"]>0 &&
            (before==2 ? r.crown.values["_Radiance"] is > 1.2f and < 1.35f :
                r.crown.values["_Radiance"] > .2f*(before+1) && r.crown.values["_Radiance"] < .26f*(before+1)),
            "landing crescendo and reduced mode");
        if (before<2)
        {
            Step(55);
            Test(!r.wisp.enabled && r.water.values["_Surge"]==0 && Close(r.lamps[1].intensity,.78f+.29f*r.Freed),
                "light settles at a new level before the third landing");
        }
    }
    static void Main()
    {
        Load();
        var p=r.demo.player;
        r.demo.InCave=false;
        Test(!r.Cast(),"outside cave");
        r.demo.InCave=true;
        p.transform.position=new(-.9f,.14f,-1.1f);
        Test(!r.Cast(),"outside reach");
        p.transform.position=bank;
        r.demo.settings.Paused=true;
        Test(!r.Cast(),"paused");
        r.demo.settings.Paused=false;
        p.orbit.transform.forward=new(0,0,-1);
        Test(!r.Cast(),"back turned");
        foreach(float h in new[]{.08f,.15f})
        {
            p.Height=h;
            p.Controller.radius=.18f*h;
            foreach(float pitch in new[]{0f,6f,12f,20f})
            {
                int[] paths=new int[3];
                int[] mins={180,180,180}, maxs={-1,-1,-1};
                for(int j=0;j<=90;j++)
                {
                    float yaw=j*MathF.PI/180;
                    float rise=-pitch*MathF.PI/180;
                    int choice=r.Select(new Vector3(MathF.Sin(yaw)*MathF.Cos(rise),MathF.Sin(rise),MathF.Cos(yaw)*MathF.Cos(rise)));
                    if(choice>=0) {paths[choice]++;mins[choice]=Math.Min(j,mins[choice]);maxs[choice]=Math.Max(j,maxs[choice]);}
                }
                Console.WriteLine($"h={h:F2} pitch={pitch:F0} selectable local yaw [0..90] per stone: " + string.Join(" ",Enumerable.Range(0,3).Select(k=>$"{mins[k]}..{maxs[k]}")));
                Test(paths.All(n=>n>=3),"all targets selectable using horizontal orbit only");
            }
        }
        p.Height=.08f;
        p.Controller.radius=.0144f;
        for(int i=0;i<3;i++)
        {
            Aim(i);
            Test(r.Cast(),"initial "+i);
            Step(16);
            Vector3 before=r.stones[i].body.position;
            r.demo.settings.Paused=true;
            Step(60);
            Test(Near(r.stones[i].body.position,before) && r.Moving==i,"paused mid-flight");
            r.demo.settings.Paused=false;
            p.transform.position=before-Vector3.up*.04f;
            Step(3);
            Test(Near(r.stones[i].body.position,before) && r.Obstructed && !r.Cast(),"obstruction");
            p.transform.position=bank;
            Step(2);
            Test(!r.Obstructed && !Near(before,r.stones[i].body.position),"obstruction cleared");
            r.ResetRiver();
            CheckReset();
        }
        Console.WriteLine("PASS range, out-of-cave, paused, interrupted and obstructed casts, recovery and midflight reset for each stone");
        Load();
        for (int i=0;i<3;i++)
        {
            Aim(i);
            Test(r.Cast(),"immediate recast");
            Step(82);
            float light=r.wisp.intensity;
            Step();
            Test(r.Freed==i+1 && r.wisp.intensity>=light-.01f && r.stones[i].corona.enabled,
                "light passes from the rising stone to the cradle");
        }
        Step(14);
        Test(r.wisp.enabled && r.water.values["_Surge"]>.95f,"rapid casts reach full response");
        r.demo.settings.ReducedEffects=true;
        Step();
        Test(!r.wisp.enabled && r.water.values["_Surge"]==0 && r.swarm.emitted==0 &&
            r.stones.All(s=>s.corona.enabled),"reduce effects mid-chorus while keeping permanent cues");
        r.ResetRiver();
        CheckReset();
        Console.WriteLine("PASS immediate recasts, light continuity and reduced effects mid-chorus");
        foreach(bool reduced in new[]{false,true})
        foreach(int[] order in new int[][]{[0,1,2],[0,2,1],[1,0,2],[1,2,0],[2,0,1],[2,1,0]})
        {
            Load(reduced);
            foreach(int i in order) Complete(i);
            Test(r.demo.soundscape.launches==3 && r.demo.soundscape.settles==3 && r.demo.soundscape.songs==1,"audio events");
            Step(34);
            Test(r.Flow>0 && r.Flow<1 && r.blooms[0].color.r>r.blooms[1].color.r && r.home.Welcome==0,"travelling wave before home");
            Test(reduced ? r.swarm.emitted==0 && r.sparks.emitted==0 : r.swarm.emitted==65 && r.sparks.emitted>0,"reduced effects");
            r.demo.settings.Paused=true;
            float f=r.Flow;
            Step(120);
            Test(Close(f,r.Flow),"awakening holds while paused");
            r.demo.settings.Paused=false;
            r.ResetRiver(); CheckReset();
            foreach(int i in order.Reverse()) Complete(i);
            Step(300);
            Test(r.Restored && !r.Awakening && Near(new Vector3(r.Flow,r.home.Welcome,r.Awakenings),Vector3.one) && r.demo.soundscape.songs==2 && !r.Cast(),"complete replay once");
            Test(r.ripples.All(x=>x.gameObject.activeSelf!=reduced),"ripples restored");
            Test(Close(r.water.values["_Front"],-1.9f) && Close(r.water.values["_Sparkle"],reduced?0:1),"wave after");
            Test(r.water.values["_Surge"]==0 && !r.wisp.enabled && r.crown.enabled,"wisp settles after the final chord");
            r.ResetRiver();
            CheckReset();
            completed+=2;
        }
        Console.WriteLine($"PASS all six permutations from local near-bank (0,.14,-.45), reduced effects on/off, reset during awakening, reverse replay, full reset. {completed} complete sets, {assertions} assertions.");
    }
}
