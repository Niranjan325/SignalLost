using UnityEngine;
using UnityEngine.XR;
using System.Collections.Generic;

using Stage = Mission.Stage;

public partial class SignalLost : MonoBehaviour
{
    readonly Color cyan = new Color(.27f,.91f,1);
    readonly Color amber = new Color(1,.57f,.17f);
    readonly Color green = new Color(.32f,1,.64f);
    readonly Color steel = new Color(.23f,.32f,.43f);
    readonly Color dark = new Color(.055f,.092f,.15f);
    readonly Dictionary<Color,Material> paints = new();
    readonly Dictionary<string,Transform> controls = new();
    readonly Transform[] switches = new Transform[3];
    readonly Renderer[] lamps = new Renderer[3];
    readonly Renderer[] meter = new Renderer[20];
    Transform cell, dial, cursor;
    Camera view;
    AudioSource beacon, speaker;
    TextMesh frequency;
    Light lightStrip;
    Vector3 home = new(-.84f,1.18f,1.14f);
    Vector3 dock = new(-.46f,1.18f,1.14f);
    readonly TextMesh[] prompts = new TextMesh[4], titles = new TextMesh[4], actions = new TextMesh[4], stats = new TextMesh[4];
    readonly Transform[] doors = new Transform[2], wires = new Transform[2], wheels = new Transform[2];
    readonly TextMesh[] readings = new TextMesh[2];
    readonly Renderer[] pumps = new Renderer[3];
    Rigidbody capsule;
    readonly Transform[] sparks = new Transform[20];
    Transform section, dish, pod, exhaust;
    TextMesh code;
    Mission mission;
    bool previous, turning;
    float nextPing, yaw, pitch, launch;
    int currentRoom;
    Vector3 lastPoint;
    const float Spacing = 5.4f;
    Vector3 Origin => RoomOrigin(mission.Room);

    Material Paint(Color color)
    {
        if (!paints.TryGetValue(color,out var paint))
        {
            paint = new Material(Shader.Find("Standard"));
            paint.color = color;
            paint.SetFloat("_Glossiness",.42f);
            paint.EnableKeyword("_EMISSION");
            paint.SetColor("_EmissionColor",color * (color.maxColorComponent > .85f ? .72f : .16f));
            paints.Add(color,paint);
        }
        return paint;
    }

    Transform Part(string name, Vector3 pos, Vector3 size, Color tint,
        PrimitiveType shape = PrimitiveType.Cube, Transform parent = null)
    {
        var obj = GameObject.CreatePrimitive(shape);
        obj.name = name;
        obj.GetComponent<Collider>().enabled = false;
        obj.GetComponent<Renderer>().sharedMaterial = Paint(tint);
        var t = obj.transform;
        t.SetParent(parent ? parent : section,false);
        t.localPosition = pos;
        t.localScale = size;
        return t;
    }

    Transform Group(string name,Vector3 pos)
    {
        var t = new GameObject(name).transform;
        t.SetParent(section,false);
        t.localPosition = pos;
        return t;
    }

    TextMesh Label(string value,float x,float y,float z,float height,Color color)
    {
        var text = Group(value,new(x,y,z)).gameObject.AddComponent<TextMesh>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.GetComponent<Renderer>().sharedMaterial = text.font.material;
        text.fontSize = 80;
        text.characterSize = height/8;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = color;
        text.text = value;
        return text;
    }

    void Target(string name, Vector3 pos, float width, float height)
    {
        var target = Group(name,pos);
        target.gameObject.AddComponent<BoxCollider>().size = new(width,height,.08f);
        controls.Add(name,target);
    }

    void Start()
    {
        section = transform;
        view = Group("Pilot",new(0,1.57f,0)).gameObject.AddComponent<Camera>();
        view.tag = "MainCamera";
        view.gameObject.AddComponent<AudioListener>();
        view.clearFlags = CameraClearFlags.SolidColor;
        view.backgroundColor = new(.014f,.024f,.065f);
        view.nearClipPlane = .025f;
        view.fieldOfView = 63;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new(.48f,.54f,.67f);
        var sun = Group("Sun",Vector3.zero).gameObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.transform.rotation = Quaternion.Euler(34,40,0);
        sun.intensity = .94f;
        lightStrip = Group("Emergency",new(0,1.7f,.43f)).gameObject.AddComponent<Light>();
        lightStrip.range = 3;
        lightStrip.intensity = 1.6f;
        speaker = gameObject.AddComponent<AudioSource>();
        beacon = Group("Locator",home).gameObject.AddComponent<AudioSource>();
        beacon.spatialBlend = 1;
        beacon.minDistance = 1.3f;
        BuildStation();
        section = transform;
        cursor = Part("Pointer",Vector3.zero,Vector3.one*.014f,cyan,PrimitiveType.Sphere);
        ResetMission();
#if UNITY_EDITOR
        if(System.IO.File.Exists("Rehearse"))
        {
            System.IO.File.Delete("Rehearse");
            Rehearse();
        }
#endif
    }

    readonly Dictionary<int,AudioClip> tones = new();
    void Tone(int hz, AudioSource source = null)
    {
        if (!tones.TryGetValue(hz,out var clip))
        {
            var samples = new float[7200];
            for(int i=0;i<samples.Length;i++)
                samples[i] = Mathf.Sin(2*Mathf.PI*hz*i/24000)*Mathf.Exp(-i/1900f)*.23f;
            clip = AudioClip.Create("Tone "+hz,samples.Length,1,24000,false);
            clip.SetData(samples,0);
            tones.Add(hz,clip);
        }
        (source ? source : speaker).PlayOneShot(clip);
    }


    void ResetMission()
    {
        capsule.isKinematic=true;
        ResetLeak();
        recorded=false;
        mission=new Mission();
        mission.Changed+=Refresh;
        currentRoom=0;
        turning=false;
        nextPing=yaw=launch=0;
        feet=new Vector3(0,0,-.42f);
        reachedComms=false;
        pitch=6;
        view.transform.position=new(0,1.57f,0);
        Refresh();
        UpdateVitals();
    }

    void Refresh()
    {
        var m=mission;
        UpdateDoors();
        if(m.Over) feet=Origin;
        UpdateDiagnostics();
        ShowDebrief();
        int room=m.Room;
        if(currentRoom!=room)
        {
            currentRoom=room;
            if(room==2)
            {
                reachedComms=XRSettings.isDeviceActive;
                if(!reachedComms) FacePassage(1);
            }
            Tone(330);
        }
        for(int i=0;i<2;i++)
        {

            wires[i].gameObject.SetActive((m.Connected & (1<<i))!=0);
            int value=i==0?m.Intake:m.Exhaust;
            wheels[i].localRotation=Quaternion.Euler(0,0,-value*72);
            readings[i].text=value+" / 4";
        }
        for(int i=0;i<3;i++)
        {
            bool active=(m.Switches & (1<<i))!=0;
            switches[i].localPosition=new((i-1)*.194f,active?1.225f:1.115f,1.14f);
            lamps[i].sharedMaterial=Paint(active?(i==1?coral:green):steel);
            pumps[i].sharedMaterial=Paint(m.PumpOrder.IndexOf((char)('1'+i))<m.Coolant?green:cyan);
        }
        if(!m.Carrying) cell.localPosition=(int)m.Step>=(int)Stage.Cables?dock:home;
        dish.localRotation=Quaternion.Euler(0,0,-m.Dish);
        code.text=(int)m.Step>=(int)Stage.Decode?"PIN   "+m.Entry.PadRight(3,'_'):m.Dish+" DEG";
        dial.localRotation=Quaternion.Euler(0,0,120-(m.Frequency-90)*10);
        frequency.text=(int)m.Step>=(int)Stage.Radio?$"{m.Frequency:0.0} MHz":"OFFLINE";
        float strength=1-Mathf.Abs(m.Frequency-m.TargetMHz)/18;
        for(int i=0;i<20;i++)
            meter[i].sharedMaterial=Paint(i<Mathf.RoundToInt(20*strength)?((int)m.Step>=(int)Stage.Decode?green:cyan):steel);
        pod.gameObject.SetActive(m.Step==Stage.Escaped && launch<5);
        lightStrip.transform.position=Origin+new Vector3(0,1.7f,.43f);
        lightStrip.color=m.Over?(m.Step==Stage.Lost?coral:green):room==0?amber:room==1?green:cyan;
        titles[room].text=m.Step==Stage.Standby?"SIGNAL LOST    /    KESTREL 07":
            m.Step==Stage.Lost?m.Note:m.Step==Stage.Escaped?"POD AWAY    /    CREW SAFE":rooms[room];
        prompts[room].text=m.Step switch
        {
            Stage.Standby=>"Select a mode to collect oxygen and food",
            Stage.Hub=>m.Supplied?"Supplies ready. Select POWER to restore the link.":"Q or E to turn, then hold W to walk",
            Stage.Water=>"Water all three trays by clicking each plant",
            Stage.Light=>$"Select grow light {m.Spectrum} above the trays",
            Stage.Harvest=>"Pick each ripe fruit to pack your supplies",
            Stage.Packed=>"Three food packs collected. Return to the hub.",
            Stage.Fault=>XRSettings.isDeviceActive?"Follow the beep. Hold trigger on flashing relay.":"Q / E to look. Hold click on the beeping relay.",
            Stage.Power=>m.Carrying?"Place the cell in the cyan socket":"Select the orange cell on the left",
            Stage.Cables=>m.Selected<0?"Patch both cables. Select a left plug.":"Select the matching right port: "+(m.Selected==0?"X":"O"),
            Stage.Circuit=>"Set A + C only, then enter communications",
            Stage.Leak=>"Hold SEAL for two seconds to isolate the leak",
            Stage.Pressure=>$"Click the valves. Intake {m.IntakeGoal} and vent {m.VentGoal}.",
            Stage.Cooling=>m.Coolant==3?"Refill active. Return to the supply hub.":$"Press pumps in order {m.PumpOrder[0]}, {m.PumpOrder[1]}, {m.PumpOrder[2]}",
            Stage.Dish=>"Click the antenna until it points to 45 degrees",
            Stage.Memory=>m.Playing?"Watch the keypad. Remember four flashes.":$"Repeat the four flashes   /   {m.Matched} of 4",
            Stage.Radio=>XRSettings.isDeviceActive?$"Use the right stick to hold {m.TargetMHz} MHz":$"Drag dial or use arrow keys to hold {m.TargetMHz} MHz",
            Stage.Decode=>"Enter the decoded PIN on the number pad",
            Stage.Launch=>"Earth link established. Launch the escape pod.",
            _=>$"Time {Clock(600-m.Seconds)}     Errors {m.Mistakes}     Score {m.Score} / 1000"
        };
        if(m.Step==Stage.Leak) titles[room].text="WARNING    /    OXYGEN LEAK";
        if(m.Note!="" && !m.Over) prompts[room].text=m.Note;
        actions[room].text=m.Step switch
        {
            Stage.Standby=>"[  GUIDED  ]",
            Stage.Hub when m.Supplied=>"POWER  >",
            Stage.Packed=>"<   HUB",
            Stage.Circuit=>"COMMS  >",
            Stage.Leak=>"HOLD TO SEAL",
            Stage.Cooling when m.Coolant==3=>"HUB  >",
            Stage.Memory=>m.Playing?"RECEIVING":"SHOW AGAIN",
            Stage.Launch=>"[  LAUNCH  ]",
            Stage.Lost or Stage.Escaped=>"[  REPLAY  ]",
            _=>"LOCKED"
        };
        RefreshHub();
        UpdateVitals();
        actions[room].color=actions[room].text=="LOCKED"?steel:green;
    }

    string Clock(float seconds)
    {
        int t=Mathf.CeilToInt(seconds);
        return $"{t/60:00}:{t%60:00}";
    }

    void UpdateVitals()
    {
        var m=mission;
        var display=stats[m.Room];
        string time=m.Over?"LEFT":"TIME";
        display.text=$"{time}   {Clock(m.Seconds)}    O2   {Mathf.CeilToInt(m.Oxygen)}%    FOOD   {m.Food}/3    ERR   {m.Mistakes}";
        display.color=m.Oxygen<20 || m.Seconds<60 ? coral : Color.white;
    }

    void Select(string id)
    {
        if(id=="Back"+mission.Room) id="Return";
        if(id=="Go"+mission.Room) id="Go";
        if(mission.Over)
        {
            if(id=="Go") ResetMission();
            return;
        }
        if(LookAtDestination(id)) return;
        if(id=="Dial") turning=true;
        int mistakes=mission.Mistakes;
        var before=mission.Step;
        if(id=="Challenge") mission.StartChallenge(scenarioRandom);
        else mission.Press(id);
        Tone(mission.Mistakes>mistakes?130:before!=mission.Step?720:390);
        if(mission.Step==Stage.Escaped)
        {
            capsule.position=Origin+new Vector3(0,2.32f,3.6f);
            capsule.isKinematic=false;
            capsule.linearVelocity=new Vector3(.48f,.55f,1.8f);
            Tone(523);
            Tone(784);
        }
    }

    void FixedUpdate()
    {
        if(mission.Step==Stage.Escaped && launch<5)
            capsule.AddForce(new Vector3(0,1.65f,5),ForceMode.Acceleration);
    }

    void Update()
    {
        float dt=Time.deltaTime;
        if(mission.Step==Stage.Escaped)
        {
            launch+=dt;
            if(launch>5) pod.gameObject.SetActive(false);
            for(int i=0;i<sparks.Length;i++)
            {
                float phase=Mathf.Repeat(launch*2+i*.079f,1);
                sparks[i].localPosition=new Vector3(Mathf.Sin(i*5)*phase*.16f,Mathf.Cos(i*5)*phase*.16f,-.44f-phase);
                sparks[i].localScale=Vector3.one*(1-phase)*.055f;
            }
            exhaust.localScale=new(.14f,.14f,.65f+.22f*Mathf.Sin(launch*42));
        }
        AnimateSupplies(dt);
        Ray ray;
        bool down;
        float change = 0;
        if(XRSettings.isDeviceActive)
        {
            var head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            head.TryGetFeatureValue(CommonUsages.centerEyePosition,out var eye);
            head.TryGetFeatureValue(CommonUsages.centerEyeRotation,out var orientation);
            view.transform.SetPositionAndRotation(Origin+eye,orientation);
            var hand = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            hand.TryGetFeatureValue(CommonUsages.devicePosition,out var origin);
            hand.TryGetFeatureValue(CommonUsages.deviceRotation,out var rotation);
            hand.TryGetFeatureValue(CommonUsages.triggerButton,out down);
            hand.TryGetFeatureValue(CommonUsages.primary2DAxis,out var stick);
            ray = new Ray(Origin+origin,rotation*Vector3.forward);
            change = stick.x*85*Time.deltaTime;
        }
        else
        {
            if(Input.GetKeyDown(KeyCode.R)) { ResetMission(); return; }
            ReadWalkingInput(dt);
            view.transform.position=feet+Vector3.up*1.57f;
            view.transform.rotation=Quaternion.Euler(pitch,yaw,0);
            view.fieldOfView = Mathf.Max(68,2*Mathf.Rad2Deg*Mathf.Atan(1.04f/view.aspect));
            ray = view.ScreenPointToRay(Input.mousePosition);
            down = Input.GetMouseButton(0);
            change = Input.mouseScrollDelta.y*3;
            if(Input.GetKey(KeyCode.RightArrow)) change += 75*Time.deltaTime;
            if(Input.GetKey(KeyCode.LeftArrow)) change -= 75*Time.deltaTime;
        }

        bool hit=Physics.Raycast(ray,out var info,4) && UseDesk;
        Vector3 point=ray.GetPoint(1);
        if(new Plane(Vector3.back,new Vector3(0,0,1.07f)).Raycast(ray,out var distance))
            point=ray.GetPoint(Mathf.Min(distance,3));
        cursor.position=hit?info.point-ray.direction*.105f:point;
        cursor.localScale=Vector3.one*(hit?.014f:.006f);
        if(UseDesk)
        {
            if(down && !previous && hit) Select(info.collider.name);
            else if(down && turning) change+=(point.x-lastPoint.x)*540;
            if(!down && previous && mission.Carrying && hit && info.collider.name=="Socket") Select("Socket");
        }
        if(!down) turning=false;
        if(mission.Carrying) cell.position=cursor.position-ray.direction*.10f;
        previous=down;
        lastPoint=point;
        ServiceRelay(down && hit ? info.collider.name : null,dt);
        mission.Tick(dt,change*.1f);
        AnimateOxygen(dt,down && hit && info.collider.name=="Go1");
        HighlightKey();
        if(Time.frameCount%6==0) UpdateVitals();
        if(Time.time>=nextPing && mission.Running)
        {
            if(mission.Step==Stage.Fault) Tone(610,alarm);
            else if(mission.Oxygen<20 || mission.Seconds<60) Tone(210);
            else if(mission.Step==Stage.Power && !mission.Carrying) Tone(880,beacon);
            else if(mission.Step==Stage.Radio) Tone(400+(int)(mission.Frequency-90)*12);
            nextPing=Time.time+(mission.Step switch
            {
                Stage.Fault => .64f,
                Stage.Radio => .25f+Mathf.Abs(mission.TargetMHz-mission.Frequency)*.05f,
                _ => 1.6f
            });
        }
    }

#if UNITY_EDITOR
    void Rehearse()
    {
        rehearsing=true;
        Physics.SyncTransforms();
        void ClickThrough(string ids)
        {
            foreach(string id in ids.Split(' '))
            {
                Physics.SyncTransforms();
                view.transform.position=feet+Vector3.up*1.57f;
                view.transform.rotation=Quaternion.Euler(6,0,0);
                view.fieldOfView=Mathf.Max(68,2*Mathf.Rad2Deg*Mathf.Atan(1.04f/view.aspect));
                Vector3 screen=view.WorldToViewportPoint(controls[id].position);
                if(screen.x<0 || screen.x>1 || screen.y<0 || screen.y>1 ||
                   !Physics.Raycast(view.ViewportPointToRay(screen),out var hit,4) || hit.collider.name!=id)
                    throw new System.Exception("Unreachable station control "+id);
                Select(id);
            }
        }
        void WalkTo(int room)
        {
            float distance=RoomOrigin(room).x-feet.x;
            FacePassage(distance<0?-1:1);
            float start=feet.x;
            Walk(Vector3.forward,Mathf.Abs(distance)/(Speed*2));
            float midway=feet.x;
            Walk(Vector3.zero,.5f);
            if(Mathf.Abs(feet.x-midway)>.001f || Mathf.Abs(midway-start)<1)
                throw new System.Exception("Walk or release failed");
            Walk(Vector3.forward,Mathf.Abs(distance)/(Speed*2));
            if(mission.Room!=room || !WithinReach || CrossingToComms)
                throw new System.Exception("Could not walk to "+room);
            yaw=0;
        }
        void TestLeak()
        {

            ClickThrough("Go1");
            mission.Tick(2,0);
            AnimateOxygen(.1f,false);
            if(mission.Step!=Stage.Leak || mission.Oxygen!=72 || !mist.activeSelf)
                throw new System.Exception("Leak did not start");
            AnimateOxygen(1,true);
            AnimateOxygen(1,true);
            AnimateOxygen(1,false);
            if(mission.Step!=Stage.Pressure || mission.OxygenRate!=0 || mist.activeSelf)
                throw new System.Exception("Seal did not close");
        }
        try
        {
            Walk(Vector3.forward,2);
            if(feet.z>.24f || feet.z<0) throw new System.Exception("Desk collision failed");
            Walk(Vector3.back,2);
            Walk(Vector3.left,2);
            if(feet.z< -1.62f || feet.x< -2.41f) throw new System.Exception("Wall collision failed");
            ResetMission();
            Walk(Vector3.forward,.42f/Speed);
            ClickThrough("Go0 Left");
            WalkTo(1);
            TestLeak();
            ClickThrough("Intake Intake Intake Exhaust Pump2 Pump3 Pump1 Go1");
            WalkTo(0);
            ClickThrough("Right");
            WalkTo(3);
            ClickThrough("Crop0 Crop1 Crop2 Lamp2 Crop0 Crop1 Crop2 Go3");
            WalkTo(0);
            if(!mission.Supplied) throw new System.Exception("Supply collection failed");
            ClickThrough("Go0 Cell Socket Wire0 Port1 Wire1 Port0 A C Go0");
            WalkTo(2);
            ClickThrough("Azimuth Azimuth Azimuth Dial");
            mission.Tick(.8f,18);
            ClickThrough("Key7 Key4 Key2 Go2");
            if(mission.Step!=Stage.Escaped) throw new System.Exception("Launch failed");
            ClickThrough("Go2");
            if(mission.Step!=Stage.Standby || mission.Room!=0) throw new System.Exception("Replay failed");
            Walk(Vector3.forward,.42f/Speed);
            ClickThrough("Challenge Right");
            WalkTo(3);
            ClickThrough("Crop0 Back3");
            WalkTo(0);
            WalkTo(3);
            ClickThrough("Crop1 Crop2");
            ClickThrough("Lamp"+mission.Spectrum);
            ClickThrough("Crop0 Crop1 Crop2 Go3");
            WalkTo(0);
            WalkTo(1);
            TestLeak();
            for(int i=0;i<mission.IntakeGoal;i++) ClickThrough("Intake");
            for(int i=0;i<mission.VentGoal;i++) ClickThrough("Exhaust");
            foreach(char number in mission.PumpOrder) ClickThrough("Pump"+number);
            ClickThrough("Go1");
            WalkTo(0);
            ClickThrough("Go0");
            Physics.SyncTransforms();
            if(mission.Step!=Stage.Fault) throw new System.Exception("Missing fault");
            for(int i=0;i<2;i++)
            {
                view.transform.rotation=Quaternion.Euler(2,i==0?-78:78,0);
                if(!Physics.Raycast(view.ViewportPointToRay(new Vector3(.5f,.5f,0)),out var hit,4)
                    || hit.collider.name!=bays[i]) throw new System.Exception("Missing relay "+i);
            }
            ServiceRelay(mission.FaultPanel,1.3f);
            if(mission.Step!=Stage.Power) throw new System.Exception("Repair failed");
            ClickThrough("Cell Socket Wire0 Port1 Wire1 Port0 A C Go0");
            WalkTo(2);
            ClickThrough("Azimuth Azimuth Azimuth Dial");
            if(mission.Step!=Stage.Memory) throw new System.Exception("Missing memory test");
            mission.Tick(5,0);
            foreach(char number in mission.Sequence) ClickThrough("Key"+number);
            mission.Tick(.8f,mission.TargetMHz-90);
            foreach(char number in mission.Pin) ClickThrough("Key"+number);
            ClickThrough("Go2");
            if(mission.Step!=Stage.Escaped) throw new System.Exception("Challenge launch failed");
            Debug.Log("WALK VERIFIED: stop, walls, both supply routes, comms, launch and replay");
        }
        finally { rehearsing=false; ResetMission(); }
    }
#endif
}
