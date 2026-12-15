using UnityEngine;
using UnityEngine.XR;
using Stage = Mission.Stage;

public partial class SignalLost
{
    Transform engineeringDesk, hubDesk, canisterFill;
    readonly Transform[] plants = new Transform[3], fruit = new Transform[3], packs = new Transform[3];
    readonly TextMesh[] cropState = new TextMesh[3];
    readonly Renderer[] growLights = new Renderer[3];
    readonly Transform[] backSigns = new Transform[4];
    TextMesh airReadout, foodReadout, hubState;

    Vector3 RoomOrigin(int room)
    {
        float bay = room switch { 1 => -1, 3 => 1, 2 => 2, _ => 0 };
        return Vector3.right * (Spacing*bay);
    }

    void BuildHub()
    {
        Label("<   Q    /    O2 REFILL",-.72f,1.393f,1.227f,.046f,cyan);
        Label("SUPPLY BAY",0,1.393f,1.227f,.045f,Color.white);
        Label("FOOD LAB    /    E   >",.72f,1.393f,1.227f,.046f,green);
        Target("Left",new(-.72f,1.19f,1.135f),.63f,.47f);
        Target("Right",new(.72f,1.19f,1.135f),.63f,.47f);

        Part("Oxygen bottle",new(-.72f,1.183f,1.154f),new(.164f,.127f,.164f),steel,PrimitiveType.Cylinder);
        for(int i=-1;i<=1;i+=2)
            Part("Bottle rim",new(-.72f,1.18f+i*.119f,1.154f),new(.177f,.012f,.177f),cyan,PrimitiveType.Cylinder);
        Part("Valve",new(-.72f,1.33f,1.154f),new(.058f,.04f,.058f),amber);
        canisterFill=Part("Fill level",new(-.72f,1.18f,1.07f),new(.074f,.19f,.008f),cyan);
        airReadout=Label("O2",-.72f,.993f,1.174f,.045f,cyan);
        foodReadout=Label("Food",.72f,.993f,1.174f,.045f,green);
        hubState=Label("Inventory",0,1.035f,1.18f,.043f,Color.white);
        for(int i=0;i<3;i++)
        {
            float x=(i-1)*.15f;
            Part("Locker",new(x,1.215f,1.215f),new(.135f,.209f,.024f),steel);
            packs[i]=Group("Food pack",new(x,1.215f,1.15f));
            Part("Foil",Vector3.zero,new(.123f,.187f,.064f),green,PrimitiveType.Cube,packs[i]);
            Part("Stripe",new(0,.027f,-.034f),new(.12f,.034f,.008f),dark,PrimitiveType.Cube,packs[i]);
            Part("Tab",new(0,.098f,0),new(.1f,.016f,.042f),Color.white,PrimitiveType.Cube,packs[i]);
            Part("Fruit",new(.72f+x,1.17f,1.145f),Vector3.one*.14f,i==1?amber:coral,PrimitiveType.Sphere);
            Part("Leaf",new(.72f+x,1.255f,1.145f),new(.097f,.042f,.058f),green,PrimitiveType.Sphere)
                .localRotation=Quaternion.Euler(0,0,32);
        }
        for(int side=-1;side<=1;side+=2)
        {
            Color tint=side<0?cyan:green;
            for(int j=0;j<5;j++)
            {
                float x=side*(1.36f+j*.27f);
                Part("Route marker",new(x,.015f,-.42f),new(.19f,.01f,.056f),tint);
                Part("Route marker",new(x,.015f,.42f),new(.19f,.01f,.056f),tint);
            }
        }
    }

    void BuildReturnSign(int room)
    {
        var parent=section;
        section=backSigns[room]=Group("Hub access",Vector3.zero);
        Part("Return pad",new(-.747f,1.91f,1.58f),new(.59f,.133f,.085f),dark);
        Label(room==1?"HUB   [E]  >":"<  [Q]   HUB",-.747f,1.91f,1.515f,.052f,Color.white);
        Target("Back"+room,new(-.747f,1.91f,1.53f),.59f,.14f);
        section=parent;
    }

    void BuildFoodLab()
    {
        Color leaf=new(.19f,.72f,.28f);
        for(int i=0;i<3;i++)
        {
            float x=(i-1)*.72f;
            Label("TRAY   0"+(i+1),x,1.397f,1.226f,.045f,green);
            growLights[i]=Part("Grow light",new(x,1.345f,1.188f),new(.45f,.014f,.09f),steel).GetComponent<Renderer>();
            Part("Grow bed",new(x,1.082f,1.16f),new(.36f,.083f,.148f),steel);
            plants[i]=Group("Seedling",new(x,1.12f,1.155f));
            Part("Stem",new(0,.075f,0),new(.014f,.15f,.016f),green,PrimitiveType.Cube,plants[i]);
            for(int j=-1;j<=1;j+=2)
                Part("Leaf",new(j*.081f,.092f,0),new(.196f,.061f,.076f),leaf,PrimitiveType.Sphere,plants[i])
                    .localRotation=Quaternion.Euler(0,0,26*j);
            fruit[i]=Part("Ripe crop",new(0,.134f,-.051f),Vector3.one*.12f,i==1?amber:coral,PrimitiveType.Sphere,plants[i]);
            cropState[i]=Label("Water",x,.992f,1.19f,.043f,cyan);
            Target("Crop"+i,new(x,1.16f,1.108f),.52f,.36f);
            float lampX=.55f+i*.18f;
            Part("Lamp selector",new(lampX,1.91f,1.57f),new(.156f,.125f,.076f),i==0?cyan:i==1?amber:coral);
            Label((i+1).ToString(),lampX,1.91f,1.52f,.072f,dark);
            Target("Lamp"+(i+1),new(lampX,1.91f,1.53f),.155f,.14f);
        }
        for(int side=-1;side<=1;side+=2)
        {
            for(int row=0;row<4;row++)
            {
                float y=.92f+row*.39f;
                Part("Hydroponic rack",new(side*1.59f,y,1.84f),new(.86f,.069f,.35f),steel);
                Part("Grow strip",new(side*1.59f,y-.044f,1.685f),new(.8f,.022f,.038f),green);
                for(int j=0;j<5;j++)
                    Part("Greens",new(side*1.59f+(j-2)*.15f,y+.126f,1.796f),new(.137f,.22f,.107f),leaf,PrimitiveType.Sphere)
                        .localRotation=Quaternion.Euler(0,0,15*(j%2==0?-1:1));
            }
        }
    }

    void RefreshHub()
    {
        var m=mission;
        bool hub=m.AtHub || m.Room==1 || m.Room==3;
        hubDesk.gameObject.SetActive(hub);
        engineeringDesk.gameObject.SetActive(!hub);
        foreach(string bay in bays)
            controls[bay].parent.gameObject.SetActive(m.Step==Stage.Fault);
        foreach(int room in new[]{1,3}) backSigns[room].gameObject.SetActive(room==m.Room && m.CanReturn);
        hubState.text=m.Supplied?"READY FOR POWER":$"PACKS    {m.Food} / 3";
        foodReadout.text=m.FoodReady?"PACKED":"GROW FOOD";
        for(int i=0;i<3;i++)
        {
            bool watered=(m.Watered & (1<<i))!=0;
            bool picked=(m.Harvested & (1<<i))!=0;
            packs[i].gameObject.SetActive(picked);
            fruit[i].gameObject.SetActive(m.Step==Stage.Harvest && !picked);
            growLights[i].sharedMaterial=Paint(picked?green:watered?cyan:steel);
            cropState[i].text=picked?"PACKED":m.Step==Stage.Harvest?"HARVEST":watered?"WATERED":"WATER";
        }
        if(m.AtHub) titles[0].text="KESTREL 07    /    SUPPLY HUB";
    }

    void AnimateSupplies(float dt)
    {
        if(mission.Room==0 && mission.AtHub)
        {
            float height=.19f*mission.Oxygen/100;
            canisterFill.localScale=new(.074f,height,.008f);
            canisterFill.localPosition=new(-.72f,1.085f+height*.5f,1.07f);
            airReadout.text=mission.OxygenReady?"REFILL ONLINE":$"O2   {Mathf.CeilToInt(mission.Oxygen)}%";
        }
        if(mission.Room!=3) return;
        for(int i=0;i<3;i++)
        {
            float size=(mission.Watered & (1<<i))==0?.29f:mission.Step==Stage.Water?.66f:1;
            plants[i].localScale=Vector3.MoveTowards(plants[i].localScale,Vector3.one*size,dt*3);
            plants[i].localRotation=Quaternion.Euler(0,0,Mathf.Sin(Time.time*2+i)*4);
        }
    }
}