using System;
using Stage = Mission.Stage;

public static class MissionChecks
{
    static void Require(bool ok,string message)
    {
        if(!ok) throw new Exception(message);
    }

    public static void Run()
    {
        var m=new Mission();
        var rng=new Random(70);
        for(int run=0;run<100;run++)
        {
            m=new Mission();
            m.StartChallenge(rng);
            Press("Right Crop0 Return Right Crop1 Crop2");
            m.Press("Lamp"+m.Spectrum);
            Press("Crop0 Crop0 Crop1 Crop2 Go Go");
            Require(m.Step==Stage.Hub && m.Food==3,"Food reward and oxygen gate");
            Press("Left Return");
            m.Tick(4,0);
            Require(m.Step==Stage.Leak && m.Oxygen==69,"Rapid oxygen loss");
            m.Seal(true,1);
            m.Seal(false,.5f);
            Require(m.SealProgress<.5f,"Release should interrupt seal");
            m.Seal(true,2);
            m.Tick(3,0);
            Require(m.Step==Stage.Pressure && m.Oxygen==69,"Pressure stable");
            for(int i=0;i<m.IntakeGoal;i++) m.Press("Intake");
            for(int i=0;i<m.VentGoal;i++) m.Press("Exhaust");
            foreach(char n in m.PumpOrder) m.Press("Pump"+n);
            Press("Go Go");
            m.HoldRepair(m.FaultPanel,.75f);
            m.HoldRepair(null,.01f);
            Require(m.Repair==0 && m.Step==Stage.Fault,"Interrupted repair");
            m.HoldRepair(m.FaultPanel,1.26f);
            Press("Cell Socket Wire0 Port1 Wire1 Port0 A C Go Azimuth Azimuth Azimuth");
            Require(m.Step==Stage.Memory && m.Playing,"Missing sequence");
            m.Press("Key1");
            Require(m.Matched==0,"Premature key");
            for(int i=0;i<4;i++)
            {
                m.Tick(Mission.Beat,0);
                Require(m.Flash==m.Sequence[i]-'1',"Flash order");
            }
            m.Tick(1,0);
            m.Press("Go");
            Require(m.Playing,"Repeat playback");
            m.Tick(5,0);
            m.Press(m.Sequence[0]=='1'?"Key2":"Key1");
            Require(m.Playing && m.RoomErrors[2]==1,"Wrong key");
            m.Tick(5,0);
            foreach(char digit in m.Sequence) m.Press("Key"+digit);
            m.Tick(1,m.TargetMHz-90);
            foreach(char n in m.Cipher.ToString()) m.Press("Key"+(n-'1'));
            m.Press("Go");
            Require(m.Step==Stage.Escaped && m.RoomSeconds[2]>10 && m.Mistakes==1,"Challenge "+run);
        }
        m=new Mission();
        void Press(string keys)
        {
            foreach(string key in keys.Split(' ')) m.Press(key);
        }
        m.Tick(700,0);
        Require(m.Seconds==600,"Standby timer");
        Press("Go Left");
        m.Seal(true,2);
        Press("Intake Intake Intake Exhaust Pump1 Pump2 Pump3 Pump1 Pump1");
        Require(m.OxygenReady && m.Mistakes==1,"Cooling");
        m.Tick(1,0);
        Require(m.Oxygen==79,"Refill");
        Press("Go Go");
        Require(m.Step==Stage.Hub && !m.FoodReady,"Food gate");
        Press("Right Crop2 Crop1 Crop0 Lamp2 Crop1 Return Right Crop0 Crop2 Go");
        Require(m.Food==3 && m.Supplied,"Resume harvest");
        Press("Go Cell Socket Wire0 Port0 Wire0 Port1 Wire1 Port0 A B C Go");
        Require(m.Room==0 && m.Mistakes==3,"Invalid circuit");
        Press("B Go Azimuth Azimuth Azimuth");
        m.Tick(.25f,18);
        Require(m.Step==Stage.Radio,"Premature signal");
        m.Tick(.8f,0);
        Press("Key8 Key5 Key3 Key7 Key4 Key2 Go");
        Require(m.Step==Stage.Escaped && m.Mistakes==4,"Escape");
        m=new Mission();
        Press("Go");
        m.Tick(401,0);
        Require(m.Step==Stage.Lost && m.Oxygen==0,"Oxygen failure");
        m=new Mission();
        Press("Go Left");
        m.Tick(67,0);
        Require(m.Step==Stage.Lost && m.Oxygen==0,"Leak failure");
        m=new Mission();
        Press("Go Left");
        m.Seal(true,2);
        Press("Intake Intake Intake Exhaust Pump2 Pump3 Pump1 Go");
        m.Tick(601,0);
        Require(m.Step==Stage.Lost && m.Oxygen==100,"Deadline");
    }
}
