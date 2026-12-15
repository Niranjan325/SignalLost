using UnityEngine;
using Stage = Mission.Stage;

public partial class SignalLost
{
    readonly System.Random scenarioRandom = new System.Random();
    readonly TextMesh[] valveLabels = new TextMesh[2];
    readonly TextMesh[,] mapLabels = new TextMesh[4,4];
    readonly Renderer[,] mapLights = new Renderer[4,4];
    readonly TextMesh[] bayLabels = new TextMesh[2];
    readonly Transform[] bars = new Transform[2];
    readonly Renderer[] fuses = new Renderer[2];
    readonly string[] bays = {"PortBay","StarboardBay"};
    TextMesh cipherLabel, pumpLabel;
    Transform challengeButton;
    AudioSource alarm;

    void BuildMap(int room)
    {
        string[] labels = {"HUB","O2","LINK","FOOD"};
        Part("Route",new(0,2.322f,1.82f),new(1.59f,.014f,.025f),steel);
        for(int i=0;i<4;i++)
        {
            float x = (i-1.5f)*.54f;
            Part("Module",new(x,2.32f,1.79f),new(.504f,.137f,.044f),dark);
            mapLights[room,i] = Part("Status",new(x,2.26f,1.76f),new(.49f,.012f,.014f),steel).GetComponent<Renderer>();
            mapLabels[room,i] = Label(labels[i],x,2.321f,1.75f,.041f,Color.white);
        }
    }

    void BuildDiagnostics()
    {
        challengeButton = Group("Challenge mode",Vector3.zero);
        section = challengeButton;
        Part("Mode",new(.737f,1.91f,1.58f),new(.627f,.137f,.085f),dark);
        Label("CHALLENGE",.737f,1.91f,1.515f,.056f,amber);
        Target("Challenge",new(.737f,1.91f,1.53f),.62f,.14f);
        section = challengeButton.parent;
        Transform engineering = section;
        for(int i=0;i<2;i++)
        {
            int side = i*2-1;
            section = Group(bays[i]+" housing",new(side*1.85f,1.53f,.4f));
            section.localRotation = Quaternion.Euler(0,side*78,0);
            Part("Service panel",Vector3.zero,new(1.36f,1.24f,.14f),steel);
            Part("Inset",new(0,0,-.08f),new(1.29f,1.17f,.04f),dark);
            Label(i==0?"PORT   /   01":"STARBOARD   /   02",0,.465f,-.13f,.082f,Color.white);
            for(int slot=0;slot<12;slot++)
            {
                float angle = Mathf.PI*slot/6;
                Part("Contact",new(.318f*Mathf.Sin(angle),.318f*Mathf.Cos(angle),-.135f),
                    new(.034f,.063f,.03f),steel).localRotation=Quaternion.Euler(0,0,-30*slot);
            }
            fuses[i]=Part("Relay",new(0,0,-.14f),new(.53f,.07f,.53f),green,PrimitiveType.Cylinder).GetComponent<Renderer>();
            fuses[i].transform.localRotation=Quaternion.Euler(90,0,0);
            Target(bays[i],new(0,0,-.22f),.56f,.56f);
            bayLabels[i]=Label("ONLINE",0,0,-.24f,.076f,dark);
            Part("Track",new(0,-.44f,-.13f),new(.94f,.051f,.023f),steel);
            bars[i]=Part("Repair progress",new(0,-.44f,-.16f),new(.94f,.048f,.027f),cyan);
            section=engineering;
        }
        alarm = Group("Fault locator",Vector3.zero).gameObject.AddComponent<AudioSource>();
        alarm.spatialBlend=1;
        alarm.minDistance=1.9f;
    }

    void UpdateDiagnostics()
    {
        var m = mission;
        challengeButton.gameObject.SetActive(m.Step==Stage.Standby);
        valveLabels[0].text = $"INTAKE   /   SET {m.IntakeGoal}";
        valveLabels[1].text = $"VENT   /   SET {m.VentGoal}";
        pumpLabel.text = $"COOLANT   /   {m.PumpOrder[0]}   {m.PumpOrder[1]}   {m.PumpOrder[2]}";
        cipherLabel.text = $"{m.Cipher}   /   EACH DIGIT - 1";
        for(int i=0;i<4;i++)
        {
            bool done = i switch
            {
                0 => m.Supplied,
                1 => m.OxygenReady,
                2 => m.Step==Stage.Launch || m.Step==Stage.Escaped,
                _ => m.FoodReady
            };
            bool here = i==m.Room;
            Color tint = done ? green : here ? amber : steel;
            if(here && m.Step==Stage.Lost) tint=coral;
            var label = mapLabels[m.Room,i];
            string name = i==0?"HUB":i==1?"O2":i==2?"LINK":"FOOD";
            string state = here && m.Step==Stage.Lost ? "FAIL" : done?"OK":here?"HERE":i==2?"LOCK":"OPEN";
            label.text = (here?"> ":"")+name+" / "+state;
            label.color = tint==steel ? Color.white : tint;
            mapLights[m.Room,i].sharedMaterial = Paint(tint);
        }
        for(int i=0;i<2;i++)
        {
            bool fault = m.Step==Stage.Fault && bays[i]==m.FaultPanel;
            fuses[i].sharedMaterial = Paint(fault?coral:green);
            bayLabels[i].text = fault?"HOLD":"ONLINE";
            bars[i].gameObject.SetActive(fault);
            if(fault) alarm.transform.position=controls[bays[i]].position;
        }
    }

    void ServiceRelay(string target,float dt)
    {
        if(mission.Step!=Stage.Fault) return;
        mission.HoldRepair(target,dt);
        if(mission.Step==Stage.Power)
        {
            alarm.Stop();
            Tone(740);
            yaw=0;
            pitch=6;
            nextPing=Time.time+1;
            return;
        }
        int side = mission.FaultPanel==bays[0]?0:1;
        float progress = mission.Repair;
        bars[side].localScale=new(.94f*progress,.048f,.027f);
        bars[side].localPosition=new(.47f*(progress-1),-.44f,-.16f);
        bayLabels[side].text=progress>0?$"{(int)(progress*100)}%":"HOLD";
        fuses[side].sharedMaterial=Paint(Mathf.Sin(Time.time*6)>0?coral:amber);
        if(mission.Seconds<592)
            prompts[0].text=side==0?"Check the left panel. Hold the flashing relay.":"Check the right panel. Hold the flashing relay.";
    }
}