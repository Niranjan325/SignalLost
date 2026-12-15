using UnityEngine;
using UnityEngine.XR;
using Stage = Mission.Stage;

public partial class SignalLost
{
    Vector3 feet;
    Transform communicationsDoor;
    bool reachedComms;
    const float Speed = 2.65f;
    const float DoorClearance = .46f;
    const float WallMargin = .30f;
    const float HalfRoom = Spacing/2;
    bool CrossingToComms => mission.Room==2 && !reachedComms;
    bool WithinReach => Mathf.Abs(feet.x-Origin.x)<1.22f && feet.z> -1.15f;
    bool UseDesk => XRSettings.isDeviceActive || mission.Over || WithinReach;

    void FacePassage(int direction)
    {
        yaw=90*direction;
        pitch=3;
    }

    bool LookAtDestination(string id)
    {
        if(XRSettings.isDeviceActive || mission.Over) return false;
        if(mission.Step==Stage.Hub && (id=="Left" || id=="Right"))
        {
            FacePassage(id=="Left"?-1:1);
            return true;
        }
        bool finished=mission.Step==Stage.Packed || mission.OxygenReady;
        if(mission.CanReturn && (id=="Return" || (id=="Go" && finished)))
        {
            FacePassage(mission.Room==1?1:-1);
            return true;
        }
        return false;
    }

    void ReadWalkingInput(float dt)
    {
        if(mission.Over) return;
        if(Input.GetMouseButton(1))
        {
            yaw+=Input.GetAxis("Mouse X")*2;
            pitch=Mathf.Clamp(pitch-Input.GetAxis("Mouse Y")*2,-70,70);
        }
        if(Input.GetKeyDown(KeyCode.Q)) FacePassage(-1);
        if(Input.GetKeyDown(KeyCode.E)) FacePassage(1);
        if(Input.GetKeyDown(KeyCode.Space)) { yaw=0; pitch=6; }

        float forward=(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
        float strafe=(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
        Walk(new Vector3(strafe,0,forward),dt);
    }

    void Walk(Vector3 input,float dt)
    {
        if(input.sqrMagnitude==0) return;
        // Ignore pitch so looking up cannot lift the player off the deck.
        Vector3 delta=Quaternion.Euler(0,yaw,0)*input.normalized*(Speed*dt);
        int steps=Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/.08f));
        delta/=steps;
        for(int i=0;i<steps;i++)
        {
            // Axis separation lets the player slide along the edge of a doorway.
            Vector3 next=feet+Vector3.right*delta.x;
            if(CanStand(next)) feet=next;
            next=feet+Vector3.forward*delta.z;
            if(CanStand(next)) feet=next;
            CheckArrival();
        }
    }

    bool CanStand(Vector3 p)
    {
        // The four parallel desks face the same aisle. Leave clearance for
        // the front edge of each console, the rear wall and the door frames.
        if(p.z< -1.62f || p.z>.24f) return false;
        float limit=HalfRoom-WallMargin;
        if(mission.Step==Stage.Fault && Mathf.Abs(p.x)>1.22f) return false;
        if(CrossingToComms)
        {
            if(p.x< -limit || p.x>2*Spacing+limit) return false;
        }
        else if(mission.Step==Stage.Hub || mission.CanReturn)
        {
            if(Mathf.Abs(p.x)>Spacing+limit) return false;
        }
        else if(Mathf.Abs(p.x-Origin.x)>limit) return false;

        float localX=p.x-Mathf.Round(p.x/Spacing)*Spacing;
        return Mathf.Abs(localX)<=limit || Mathf.Abs(p.z)<=DoorClearance;
    }

    void CheckArrival()
    {
        if(CrossingToComms)
        {
            if(feet.x>Origin.x-1.15f) { reachedComms=true; UpdateDoors(); Tone(520); }
            return;
        }
        if(mission.Step==Stage.Hub)
        {
            if(feet.x< -Spacing+1.15f) mission.Press("Left");
            if(feet.x>Spacing-1.15f) mission.Press("Right");
        }
        else if(mission.CanReturn && Mathf.Abs(feet.x)<1.15f)
            mission.Press("Return");
    }

    void UpdateDoors()
    {
        bool open=mission.Step==Stage.Hub || mission.CanReturn;
        doors[0].localPosition=new(-HalfRoom,open?5:1.5f,0);
        doors[1].localPosition=new(HalfRoom,open || CrossingToComms?5:1.5f,0);
        communicationsDoor.localPosition=new(HalfRoom,CrossingToComms?5:1.5f,0);
    }

    void PassageSign(int direction, string name,Color color)
    {
        Transform parent=section;
        section=Group(name+" gate",new(direction*2.6f,2.31f,0));
        section.localRotation=Quaternion.Euler(0,direction*90,0);
        Part("Lintel",Vector3.zero,new(1.54f,.36f,.085f),dark);
        Part("Light",new(0,-.161f,-.052f),new(1.49f,.029f,.012f),color);
        Label(name,0,0,-.055f,.117f,color);
        section=parent;
    }

    void OnGUI()
    {
        if(XRSettings.isDeviceActive || mission.Over) return;
        string hint="WASD   Walk       Right drag   Look       Q / E   Turn       Space   Face panels";
        if(CrossingToComms)
            hint="COMMS    /    Walk east past Food Lab     "+Mathf.Abs(Origin.x-feet.x).ToString("0.0")+" m";
        else if(!WithinReach)
            hint=mission.Step==Stage.Leak?"Leak!   Return to the O2 console and hold Seal":
                "Walk through the lit doorway     /     Space to face the panels";
        else if(Mathf.Abs(Mathf.DeltaAngle(yaw,0))>55 && mission.Step!=Stage.Fault)
            hint=rooms[mission.Room]+"     /     Space to face the panels";
        var style=new GUIStyle(GUI.skin.box);
        style.fontSize=Mathf.Clamp(Screen.height/43,12,32);
        style.alignment=TextAnchor.MiddleCenter;
        style.normal.textColor=Color.white;
        GUI.Box(new Rect(0,Screen.height-2*style.fontSize,Screen.width,2*style.fontSize),hint,style);
    }
}