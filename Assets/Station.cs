using UnityEngine;

public partial class SignalLost
{
    readonly Color coral = new Color(1,.32f,.25f);
    readonly string[] rooms = {"HUB + POWER", "O2 REFILL", "COMMS", "FOOD LAB"};
    void BuildStation()
    {
        var rng = new System.Random(41);
        for (int i=0;i<430;i++)
        {
            var point = new Vector3(rng.Next(-60,61),rng.Next(-12,41),rng.Next(24,45));
            Part("Star",point,Vector3.one*rng.Next(2,10)*.01f,i%3==0?cyan:Color.white);
        }
        var planet = Group("Dawn",new(6,-6,20));
        Part("Atmosphere",Vector3.zero,Vector3.one*20.2f,cyan,PrimitiveType.Sphere,planet);
        Part("Ocean",new(0,0,-.42f),Vector3.one*20,new(.08f,.33f,.71f),PrimitiveType.Sphere,planet);
        for(int i=0;i<9;i++)
        {
            var ring = Part("Latitude",new(0,5+i*.5f,-.5f),
                new(17.5f-i*.91f,.035f,17.5f-i*.91f),steel,PrimitiveType.Cylinder,planet);
            ring.localRotation = Quaternion.Euler(0,0,12);
        }

        for(int room=0;room<4;room++)
        {
            section=transform;
            section=Group(rooms[room],RoomOrigin(room));
            Color accent=room==0 ? amber : room==1 ? cyan : room==3 ? green : cyan;
            Hull(room,accent);
            Console(room,accent);
            if(room==1 || room==3) BuildReturnSign(room);
            BuildMap(room);
            BuildDebrief(room);
        }
        section=transform;
        BuildPod();
    }

    void Hull(int room,Color accent)
    {
        Part("Deck",new(0,-.08f,0),new(Spacing,.16f,6),dark);
        Part("Roof",new(0,3.22f,0),new(Spacing,.18f,6),steel);
        Part("Rear bulkhead",new(0,1.5f,-2),new(Spacing,3.4f,.2f),dark);
        Part("Sill",new(0,.54f,2.4f),new(Spacing,1.08f,.3f),steel);
        if(room==0)
        {
            PassageSign(-1,"O2 REFILL",cyan);
            PassageSign(1,"FOOD LAB",green);
        }
        if(room==1) PassageSign(1,"SUPPLY HUB",amber);
        if(room==3)
        {
            PassageSign(-1,"SUPPLY HUB",amber);
            PassageSign(1,"COMMS",cyan);
            communicationsDoor=Part("Comms hatch",new(HalfRoom,1.5f,0),new(.1f,3.2f,1.45f),steel);
        }
        for(int side=-1;side<=1;side+=2)
        {
            for(int j=-1;j<=1;j+=2)
            {
                Part("Bulkhead",new(side*2.7f,1.5f,j*1.57f),new(.1f,3.4f,1.7f),dark);
                Part("Edge",new(side*2.62f,1.5f,j*.74f),new(.04f,3,.03f),accent);
            }
            if(room==0)
                doors[side<0?0:1]=Part("Sliding door",new(side*2.7f,1.5f,0),new(.1f,3.2f,1.45f),steel);
            if((side<0 && room==1)||(side>0 && room==2))
                Part("End",new(side*2.7f,1.5f,0),new(.12f,3.2f,1.45f),steel);
            if(room==1)
            {
                float tankX=side*1.45f;
                Part("Tank",new(tankX,1.5f,1.78f),new(.38f,1,.38f),steel,PrimitiveType.Cylinder);
                for(int ring=0;ring<6;ring++)
                    Part("Tank ring",new(tankX,.72f+ring*.31f,1.78f),new(.4f,.026f,.4f),accent,PrimitiveType.Cylinder);
            }
            for(int i=0;i<4;i++)
            {
                float x = side*(1.48f+.055f*i);
                Part("Canopy rib",new(x,2,2.1f),new(.05f,3,.14f),i==1?accent:steel)
                    .localRotation = Quaternion.Euler(0,0,side*21);
            }
            for(int i=0;i<10;i++)
                Part("Floor track",new(side*1.1f,.01f,-1.9f+i*.39f),new(.04f,.02f,.32f),accent);
        }
        Part("Overhead",new(0,2.72f,2.1f),new(5,.32f,.22f),dark);
        Part("Cabin strip",new(0,2.56f,1.98f),new(2.55f,.014f,.02f),accent);

        Label("K E S T R E L     /     0"+(room+1)+"     "+rooms[room],0,2.65f,1.97f,.061f,accent);
    }

    void Console(int room,Color accent)
    {
        Part("Desk",new(0,.78f,1.34f),new(2.55f,.29f,.83f),dark);
        Part("Rail",new(0,.9f,.92f),new(2.42f,.014f,.02f),accent);
        Part("Flight computer",new(0,1.65f,1.6f),new(2.03f,.31f,.14f),steel);
        Part("Glass",new(0,1.65f,1.52f),new(2f,.27f,.02f),dark);
        titles[room]=Label("Signal Lost",0,1.70f,1.50f,.057f,accent);
        prompts[room]=Label("Objective",0,1.59f,1.50f,.05f,Color.white);
        Part("Command",new(0,1.91f,1.58f),new(.75f,.137f,.085f),dark);
        actions[room]=Label("Begin",0,1.91f,1.515f,.059f,green);
        Target("Go"+room,new(0,1.91f,1.53f),.75f,.14f);
        Part("Telemetry",new(0,2.11f,1.76f),new(1.53f,.133f,.061f),dark);
        stats[room]=Label("Vitals",0,2.11f,1.71f,.058f,Color.white);
        for(int i=-1;i<=1;i++)
        {
            float x = i*.72f;
            Part("Frame",new(x,1.19f,1.34f),new(.707f,.55f,.14f),steel);
            Part("Panel",new(x,1.19f,1.258f),new(.678f,.515f,.03f),dark);
            for(int j=-1;j<=1;j+=2)
                for(int k=-1;k<=1;k+=2)
                    Part("Bolt",new(x+j*.31f,1.19f+.23f*k,1.24f),Vector3.one*.021f,steel,PrimitiveType.Sphere);
        }
        if(room==0)
        {
            BuildDiagnostics();
            var root=section;
            section=engineeringDesk=Group("Power desk",Vector3.zero);
            Engineering();
            section=root;
            section=hubDesk=Group("Supply routes",Vector3.zero);
            BuildHub();
            section=root;
        }
        if(room==3) BuildFoodLab();
        if(room==1) LifeSupport();
        if(room==2) Radio();
    }

    void Engineering()
    {
        Label("01    /    AUX POWER",-.71f,1.394f,1.23f,.043f,cyan);
        Label("CELL",home.x,.98f,1.17f,.041f,amber);
        Label("IN",dock.x,.996f,1.205f,.041f,cyan);
        Part("Socket",dock+Vector3.forward*.068f,new(.192f,.32f,.045f),cyan);
        Part("Recess",dock+Vector3.forward*.04f,new(.16f,.286f,.022f),dark);
        cell = Group("Power cell",home);
        Part("Core",Vector3.zero,new(.135f,.22f,.12f),amber,PrimitiveType.Cube,cell);
        for(int i=-1;i<=1;i+=2)
            Part("Cap",new(0,i*.116f,0),new(.158f,.045f,.134f),steel,PrimitiveType.Cube,cell);
        for(int i=-1;i<=1;i++)
            Part("Charge",new(0,i*.045f,-.061f),new(.081f,.023f,.01f),Color.white,PrimitiveType.Cube,cell);
        Target("Cell",home,.22f,.33f);
        Target("Socket",dock,.245f,.34f);
        Label("02    /    ROUTE   A + C",0,1.394f,1.23f,.043f,cyan);
        for(int i=0;i<3;i++)
        {
            float x = (i-1)*.194f;
            string id = "ABC"[i].ToString();
            Label(id,x,.988f,1.19f,.053f,Color.white);
            Part("Slot",new(x,1.17f,1.21f),new(.106f,.219f,.05f),steel);
            switches[i] = Part("Relay "+id,new(x,1.12f,1.14f),new(.125f,.075f,.114f),Color.white);
            lamps[i] = Part("Indicator",new(x,1.316f,1.21f),new(.09f,.019f,.02f),steel).GetComponent<Renderer>();
            Target(id,new(x,1.18f,1.14f),.177f,.31f);
        }

        Label("PATCH    /    MATCH PAIRS",.72f,1.394f,1.23f,.038f,cyan);
        for(int i=0;i<2;i++)
        {
            float y=1.27f-.2f*i;
            Button("Wire"+i,.52f,y,i==0?"X":"O",i==0?amber:cyan);
            Button("Port"+i,.92f,y,i==0?"O":"X",i==0?cyan:amber);
            wires[i]=Part("Cable",new(.72f,1.17f,1.095f-i*.024f),new(.34f,.023f,.024f),i==0?amber:cyan);
            wires[i].localRotation=Quaternion.Euler(0,0,i==0?-26.56f:26.56f);
        }
    }

    Renderer Button(string id,float x,float y,string value,Color color)
    {
        var key=Part(id,new(x,y,1.18f),new(.139f,.099f,.066f),color);
        Label(value,x,y,1.138f,.062f,dark);
        Target(id,new(x,y,1.15f),.153f,.115f);
        return key.GetComponent<Renderer>();
    }

    void LifeSupport()
    {
        BuildOxygenSystem();
        for(int i=0;i<2;i++)
        {
            float x=(i-1)*.72f;
            valveLabels[i]=Label("",x,1.394f,1.23f,.043f,green);
            wheels[i]=Group("Valve",new(x,1.185f,1.15f));
            Part("Hub",Vector3.zero,new(.24f,.032f,.24f),steel,PrimitiveType.Cylinder,wheels[i]).localRotation=Quaternion.Euler(90,0,0);
            for(int j=0;j<3;j++)
                Part("Spoke",new(0,0,-.045f),new(.266f,.022f,.02f),green,PrimitiveType.Cube,wheels[i]).localRotation=Quaternion.Euler(0,0,j*60);
            Part("Mark",new(0,.103f,-.07f),Vector3.one*.04f,amber,PrimitiveType.Sphere,wheels[i]);
            readings[i]=Label("0",x,.998f,1.16f,.055f,Color.white);
            Target(i==0?"Intake":"Exhaust",new(x,1.18f,1.125f),.32f,.31f);
        }
        pumpLabel=Label("",.72f,1.394f,1.23f,.044f,green);
        for(int i=0;i<3;i++)
            pumps[i]=Button("Pump"+(i+1),.53f+.19f*i,1.18f,(i+1).ToString(),cyan);
    }

    void Radio()
    {
        Label("AZIMUTH   /   45 DEG",-.72f,1.394f,1.23f,.043f,cyan);
        dish=Group("Dish",new(-.72f,1.18f,1.15f));
        Part("Reflector",Vector3.zero,new(.258f,.065f,.105f),steel,PrimitiveType.Sphere,dish);
        Part("Feed",new(0,.062f,0),new(.012f,.114f,.02f),cyan,PrimitiveType.Cube,dish);
        Part("Receiver",new(0,.12f,0),Vector3.one*.035f,amber,PrimitiveType.Sphere,dish);
        Target("Azimuth",dish.localPosition,.36f,.32f);
        cipherLabel=Label("",0,1.396f,1.22f,.038f,cyan);
        code=Label("Locked",-.72f,1.006f,1.18f,.042f,Color.white);
        for(int i=0;i<9;i++) keys[i]=Button("Key"+(i+1),(i%3-1)*.182f,1.304f-(i/3)*.13f,(i+1).ToString(),cyan);
        Label("03    /    ANTENNA",.72f,1.394f,1.23f,.043f,cyan);
        for(int i=0;i<20;i++)
            meter[i] = Part("Bar",new(.49f+i*.024f,1.326f,1.206f),new(.017f,.033f,.02f),steel).GetComponent<Renderer>();
        dial = Group("Tuner",new(.715f,1.157f,1.16f));
        Part("Wheel",Vector3.zero,new(.217f,.055f,.217f),steel,PrimitiveType.Cylinder,dial)
            .localRotation = Quaternion.Euler(90,0,0);
        Part("Needle",new(0,.064f,-.06f),new(.013f,.08f,.012f),amber,PrimitiveType.Cube,dial);
        frequency = Label("Offline",.72f,.994f,1.21f,.042f,Color.white);
        Target("Dial",dial.localPosition,.35f,.285f);
    }


    void BuildPod()
    {
        pod=Group("Escape pod",new(Spacing*2,1.97f,3.6f));
        capsule=pod.gameObject.AddComponent<Rigidbody>();
        capsule.useGravity=false;
        capsule.isKinematic=true;
        for(int i=0;i<sparks.Length;i++)
            sparks[i]=Part("Exhaust spark",Vector3.zero,Vector3.one*.01f,i%2==0?amber:cyan,PrimitiveType.Sphere,pod);
        Part("Capsule",Vector3.zero,new(.43f,.4f,.89f),Color.white,PrimitiveType.Sphere,pod);
        Part("Window",new(0,.108f,.12f),new(.35f,.24f,.39f),dark,PrimitiveType.Sphere,pod);
        for(int side=-1;side<=1;side+=2)
            Part("Stabilizer",new(side*.21f,0,-.12f),new(.23f,.041f,.3f),amber,PrimitiveType.Cube,pod);
        exhaust=Part("Plume",new(0,0,-.516f),new(.142f,.142f,.61f),cyan,PrimitiveType.Sphere,pod);
    }
}
