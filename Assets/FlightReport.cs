using UnityEngine;
using UnityEngine.XR;
using Stage = Mission.Stage;

public partial class SignalLost
{
    readonly Renderer[] keys = new Renderer[9];
    readonly Transform[] reports = new Transform[4];
    readonly TextMesh[,] results = new TextMesh[4,4];
    readonly TextMesh[] records = new TextMesh[4];
    int litKey = -1;
    bool recorded, rehearsing;

    void HighlightKey()
    {
        int index = mission.Flash;
        if(index==litKey) return;
        if(litKey>=0) keys[litKey].sharedMaterial=Paint(cyan);
        litKey=index;
        if(index<0) return;
        keys[index].sharedMaterial=Paint(coral);
        Tone(330+index*55);
    }

    void BuildDebrief(int room)
    {
        Transform console=section;
        section=reports[room]=Group("Flight recorder",Vector3.zero);
        for(int i=0;i<4;i++)
        {
            float x=(i-1.5f)*.438f;
            Part("Report",new(x,1.214f,.904f),new(.431f,.42f,.036f),dark);
            Part("Trim",new(x,1.421f,.88f),new(.42f,.009f,.012f),i==0?amber:i==1?green:cyan);
            Label(rooms[i],x,1.346f,.875f,.039f,cyan);
            results[room,i]=Label("Results",x,1.165f,.875f,.06f,Color.white);
        }
        Part("Record",new(.746f,1.91f,1.58f),new(.67f,.137f,.085f),dark);
        records[room]=Label("Best",.746f,1.91f,1.515f,.05f,amber);
        section.gameObject.SetActive(false);
        section=console;
    }

    void ShowDebrief()
    {
        int room=mission.Room;
        for(int i=0;i<reports.Length;i++)
            reports[i].gameObject.SetActive(mission.Over && room==i);
        if(!mission.Over || recorded) return;
        recorded=true;
        if(!XRSettings.isDeviceActive) { yaw=0; pitch=6; }
        for(int i=0;i<4;i++)
        {
            results[room,i].text=!mission.Visited[i] ? "Not reached" :
                $"{Clock(mission.RoomSeconds[i])}\n{mission.RoomErrors[i]} errors";
        }
        string key=mission.Challenge?"Kestrel.Supplies.Challenge.Best":"Kestrel.Supplies.Guided.Best";
        int best=PlayerPrefs.GetInt(key,-1);
        if(mission.Step==Stage.Escaped && mission.Score>best && !rehearsing)
        {
            PlayerPrefs.SetInt(key,mission.Score);
            PlayerPrefs.Save();
            records[room].text="NEW BEST   "+mission.Score;
        }
        else records[room].text=best<0?"BEST   --":"BEST   "+best;
    }
}
