using System;

public sealed class Mission
{
    public enum Stage { Standby, Hub, Water, Light, Harvest, Packed, Fault, Power, Cables, Circuit, Leak, Pressure, Cooling, Dish, Memory, Radio, Decode, Launch, Escaped, Lost }
    public Stage Step { get; private set; }
    public int Room { get; private set; }
    public float Seconds = 600, Oxygen = 75, Frequency = 90, Lock;
    public int Mistakes, Selected = -1, Connected, Switches, Intake, Exhaust, Coolant, Dish;
    public readonly float[] RoomSeconds = new float[4];
    public readonly int[] RoomErrors = new int[4];
    public string Sequence { get; private set; } = "";
    public int Matched { get; private set; }
    public float Playback { get; private set; }
    public const float Beat = .85f;
    public bool Playing => Step==Stage.Memory && Playback < Beat * (Sequence.Length+1);
    public int Flash
    {
        get
        {
            if(!Playing) return -1;
            int beat = (int)((Playback+.00001f)/Beat);
            if(beat<1 || beat>Sequence.Length || Playback-beat*Beat>.58f) return -1;
            return Sequence[beat-1]-'1';
        }
    }
    public bool Carrying;
    public string Entry = "", Note = "";
    public bool Over => Step == Stage.Escaped || Step == Stage.Lost;
    public bool Running => Step != Stage.Standby && !Over;
    public int Score => Math.Max(0, (Step == Stage.Escaped ? 500 : (OxygenReady?100:0)+(FoodReady?100:0)) +
        (int)(Oxygen*2) + (int)(Seconds/2) - Mistakes*25);
    public event Action Changed;

    void Error(string reason)
    {
        Note = reason;
        Mistakes++;
        RoomErrors[Room]++;
    }

    public int IntakeGoal { get; private set; } = 3;
    public int VentGoal { get; private set; } = 1;
    public int TargetMHz { get; private set; } = 108;
    public string PumpOrder { get; private set; } = "231";
    public string Pin { get; private set; } = "742";
    public int Cipher => int.Parse(Pin) + 111;
    public string FaultPanel { get; private set; }
    public bool Challenge => FaultPanel != null;
    public float Repair { get; private set; }

    public void StartChallenge(Random random)
    {
        if(Step != Stage.Standby) return;
        FaultPanel = random.Next(2)==0 ? "PortBay" : "StarboardBay";
        IntakeGoal = random.Next(1,5);
        VentGoal = random.Next(1,5);
        TargetMHz = random.Next(96,113);
        string[] permutations = {"123","132","213","231","312","321"};
        PumpOrder = permutations[random.Next(permutations.Length)];
        Pin = $"{random.Next(1,9)}{random.Next(1,9)}{random.Next(1,9)}";
        for(int i=0;i<4;i++) Sequence+=random.Next(1,10).ToString();
        Spectrum = random.Next(1,4);
        Step = Stage.Hub;
        Changed?.Invoke();
    }

    public void HoldRepair(string panel, float dt)
    {
        if(Step != Stage.Fault) return;
        Repair = panel==FaultPanel ? Math.Min(1, Repair+dt/1.25f) : 0;
        if(Repair<1) return;
        Step = Stage.Power;
        Changed?.Invoke();
    }

    public int Watered { get; private set; }
    public int Spectrum { get; private set; } = 2;
    public int Harvested { get; private set; }
    public int Food => (Harvested&1) + ((Harvested>>1)&1) + ((Harvested>>2)&1);
    public bool FoodReady => Food==3;
    public bool OxygenReady => Coolant==3;
    public bool Supplied => FoodReady && OxygenReady;
    public bool AtHub => Step==Stage.Hub || Step==Stage.Standby;
    public readonly bool[] Visited = {true,false,false,false};
    Stage oxygenTask=Stage.Leak, foodTask=Stage.Water;

    public bool CanReturn => (Room==1 && Step!=Stage.Leak || Room==3) && !Over;

    void ReturnToHub()
    {
        if(Room==1) oxygenTask=Step;
        if(Room==3) foodTask=Step;
        Room=0;
        Step=Stage.Hub;
    }

    public float SealProgress { get; private set; }
    public float OxygenRate => !Running ? 0 : Coolant==3 ? 4 :
        Step==Stage.Leak ? -1.5f : Room==1 ? 0 : -.25f;

    public void Seal(bool holding, float dt)
    {
        if(Step!=Stage.Leak) return;
        SealProgress = Math.Max(0, Math.Min(1, SealProgress + (holding ? .5f : -.35f)*dt));
        if(SealProgress<1) return;
        Step=Stage.Pressure;
        Changed?.Invoke();
    }

    public void Press(string id)
    {
        if(Over) return;
        Note = "";
        if(id=="Return" && CanReturn) ReturnToHub();
        switch(Step)
        {
            case Stage.Standby:
                if(id=="Go") Step = Stage.Hub;
                break;
            case Stage.Hub:
                if(id=="Left") { Room=1; Step=oxygenTask; }
                if(id=="Right") { Room=3; Step=foodTask; }
                if(id=="Go" && Supplied) Step=Challenge ? Stage.Fault : Stage.Power;
                break;
            case Stage.Water:
                if(id=="Crop0" || id=="Crop1" || id=="Crop2")
                {
                    Watered |= 1 << (id[4]-'0');
                    if(Watered==7) Step=Stage.Light;
                }
                break;
            case Stage.Light:
                if(id=="Lamp1" || id=="Lamp2" || id=="Lamp3")
                {
                    if(id[4]-'0'==Spectrum) Step=Stage.Harvest;
                    else Error($"Wrong spectrum. Select light {Spectrum}.");
                }
                break;
            case Stage.Harvest:
                if(id=="Crop0" || id=="Crop1" || id=="Crop2")
                {
                    Harvested |= 1 << (id[4]-'0');
                    if(FoodReady) Step=Stage.Packed;
                }
                break;
            case Stage.Packed:
                if(id=="Go") ReturnToHub();
                break;
            case Stage.Power:
                if(id=="Cell") Carrying = !Carrying;
                if(id=="Socket" && Carrying)
                {
                    Carrying = false;
                    Step = Stage.Cables;
                }
                break;
            case Stage.Cables:
                if(id.StartsWith("Wire"))
                {
                    int index = id[4]-'0';
                    if((Connected & (1<<index))==0) Selected = index;
                }
                if(id.StartsWith("Port") && Selected>=0)
                {
                    if(id[4]-'0' != 1-Selected) Error("Wrong port. Match the shapes.");
                    else
                    {
                        Connected |= 1<<Selected;
                        Selected = -1;
                        if(Connected==3) Step = Stage.Circuit;
                    }
                }
                break;
            case Stage.Circuit:
                if(id.Length==1 && "ABC".Contains(id)) Switches ^= 1<<"ABC".IndexOf(id);
                if(id=="Go")
                {
                    if(Switches!=5) Error("Route A and C only. Try again.");
                    else { Room=2; Step=Stage.Dish; }
                }
                break;
            case Stage.Pressure:
                if(id=="Intake") Intake = (Intake+1)%5;
                if(id=="Exhaust") Exhaust = (Exhaust+1)%5;
                if(Intake==IntakeGoal && Exhaust==VentGoal) Step=Stage.Cooling;
                break;
            case Stage.Cooling:
                if(Coolant<3 && id.StartsWith("Pump"))
                {
                    if(id[4]==PumpOrder[Coolant]) Coolant++;
                    else { Coolant=0; Error($"Flow interrupted. Start with {PumpOrder[0]}."); }
                }
                if(Coolant==3 && id=="Go") ReturnToHub();
                break;
            case Stage.Dish:
                if(id=="Azimuth") Dish=(Dish+15)%90;
                if(Dish==45) Step=Challenge ? Stage.Memory : Stage.Radio;
                break;
            case Stage.Memory:
                if(Playing) break;
                if(id=="Go")
                {
                    Matched=0;
                    Playback=0;
                }
                else if(id.StartsWith("Key"))
                {
                    if(id[3]!=Sequence[Matched])
                    {
                        Error("Signal mismatch. Watch the new playback.");
                        Matched=0;
                        Playback=0;
                    }
                    else if(++Matched==Sequence.Length) Step=Stage.Radio;
                }
                break;
            case Stage.Decode:
                if(id.StartsWith("Key"))
                {
                    Entry+=id[3];
                    if(Entry.Length==3)
                    {
                        if(Entry==Pin) Step=Stage.Launch;
                        else { Entry=""; Error("Access denied. Subtract 1 per digit."); }
                    }
                }
                break;
            case Stage.Launch:
                if(id=="Go") Step=Stage.Escaped;
                break;
        }
        Visited[Room]=true;
        Changed?.Invoke();
    }

    public void Tick(float dt,float tuning)
    {
        if(!Running) return;
        float rate = OxygenRate;
        float remaining = rate<0 ? Math.Min(Seconds,Oxygen/-rate) : Seconds;
        dt = Math.Min(remaining,dt);
        RoomSeconds[Room]+=dt;
        Seconds = Math.Max(0,Seconds-dt);
        Oxygen = rate<0 && dt>=Oxygen/-rate ? 0 : Math.Min(100,Oxygen+dt*rate);
        if(Seconds<=0 || Oxygen<=0)
        {
            Step=Stage.Lost;
            Note=Oxygen<=0?"OXYGEN DEPLETED":"MISSION TIME EXPIRED";
            Carrying=false;
            Changed?.Invoke();
            return;
        }
        if(Playing)
        {
            Playback+=dt;
            if(!Playing)
            {
                Note="";
                Changed?.Invoke();
            }
        }
        if(Step!=Stage.Radio) return;
        Frequency=Math.Max(90,Math.Min(114,Frequency+tuning));
        Lock=Math.Abs(Frequency-TargetMHz)<=.5f ? Lock+dt : 0;
        if(Lock>=.65f) Step=Stage.Decode;
        if(tuning!=0 || Step==Stage.Decode) Changed?.Invoke();
    }
}
