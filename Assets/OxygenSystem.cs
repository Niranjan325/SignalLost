using UnityEngine;
using Stage = Mission.Stage;

public partial class SignalLost
{
    const int PuffCount = 48;
    readonly SpriteRenderer[] plumes = new SpriteRenderer[PuffCount];
    readonly Renderer[] reserve = new Renderer[20];
    readonly Renderer[] emergencyStrips = new Renderer[2];
    GameObject mist;
    Transform wheel, collar;
    TextMesh oxygenStatus;
    AudioSource leakSound;
    Texture2D vaporTexture;
    Sprite vaporSprite;
    float vapor, leakClock;

    void BuildOxygenSystem()
    {
        // The nozzle projects from the left tank, just above the instruments.
        Vector3 nozzle = new(-1.21f,1.95f,1.485f);
        Part("Supply pipe",new(-1.345f,1.95f,1.62f),new(.18f,.18f,.39f),steel)
            .localRotation=Quaternion.Euler(0,-45,0);
        wheel=Group("Isolation wheel",nozzle);
        Part("Housing",Vector3.zero,new(.32f,.064f,.32f),dark,PrimitiveType.Cylinder,wheel)
            .localRotation=Quaternion.Euler(90,0,0);
        for(int i=0;i<4;i++)
            Part("Spoke",new(0,0,-.074f),new(.293f,.025f,.018f),amber,PrimitiveType.Cube,wheel)
                .localRotation=Quaternion.Euler(0,0,i*45);
        Part("Wheel index",new(0,.117f,-.096f),Vector3.one*.048f,Color.white,PrimitiveType.Sphere,wheel);
        collar=Part("Seal",new(0,0,-.093f),new(.114f,.043f,.114f),cyan,PrimitiveType.Cylinder,wheel);
        collar.localRotation=Quaternion.Euler(90,0,0);
        for(int i=0;i<2;i++)
        {
            float side=i==0?-1:1;
            emergencyStrips[i]=Part("Emergency strip",new(side*1.01f,1.65f,1.487f),
                new(.025f,.305f,.022f),green).GetComponent<Renderer>();
        }
        Part("Reserve meter",new(.747f,1.91f,1.58f),new(.684f,.171f,.08f),dark);
        oxygenStatus=Label("O2",.747f,1.946f,1.513f,.051f,Color.white);
        for(int i=0;i<reserve.Length;i++)
            reserve[i]=Part("Reserve segment",new(.462f+i*.03f,1.881f,1.515f),
                new(.023f,.043f,.017f),green).GetComponent<Renderer>();

        mist=Group("Oxygen jet",nozzle+new Vector3(.055f,.037f,-.136f)).gameObject;
        vaporTexture=new Texture2D(64,64,TextureFormat.RGBA32,false);
        vaporTexture.wrapMode=TextureWrapMode.Clamp;
        for(int y=0;y<64;y++)
        for(int x=0;x<64;x++)
        {
            float dx=(x-31.5f)/32, dy=(y-31.5f)/32;
            float edge=Mathf.Clamp01(1-dx*dx-dy*dy);
            float density=.25f+.75f*Mathf.PerlinNoise(x*.085f,y*.085f);
            vaporTexture.SetPixel(x,y,new Color(1,1,1,edge*edge*density));
        }
        vaporTexture.Apply();
        vaporSprite=Sprite.Create(vaporTexture,new Rect(0,0,64,64),new Vector2(.5f,.5f),64,0,SpriteMeshType.FullRect);
        for(int i=0;i<PuffCount;i++)
        {
            var puff=Group("Vapor",Vector3.zero);
            puff.SetParent(mist.transform,false);
            plumes[i]=puff.gameObject.AddComponent<SpriteRenderer>();
            plumes[i].sprite=vaporSprite;
        }

        leakSound=wheel.gameObject.AddComponent<AudioSource>();
        leakSound.spatialBlend=1;
        leakSound.minDistance=1.8f;
        leakSound.loop=true;
        float[] samples=new float[24000];
        var noise=new System.Random(17);
        float smooth=0;
        for(int i=0;i<samples.Length;i++)
        {
            smooth=.76f*smooth+.24f*((float)noise.NextDouble()*2-1);
            samples[i]=smooth*(.85f+.15f*Mathf.Sin(6*Mathf.PI*i/samples.Length));
        }
        leakSound.clip=AudioClip.Create("Pressure release",samples.Length,1,24000,false);
        leakSound.clip.SetData(samples,0);
    }

    void ResetLeak()
    {
        leakClock=vapor=0;
        mist.SetActive(false);
        leakSound.Stop();
        lightStrip.intensity=1.6f;
        wheel.localRotation=Quaternion.identity;
        collar.localPosition=new(0,0,-.093f);
    }

    void AnimateOxygen(float dt,bool holding)
    {
        if(mission.Room!=1 || mission.Over)
        {
            if(vapor>0) ResetLeak();
            return;
        }
        bool leaking=mission.Step==Stage.Leak;
        if(leaking)
        {
            mission.Seal(holding,dt);
            leaking=mission.Step==Stage.Leak;
            if(!leaking) { Tone(494); Tone(740); }
        }
        float seal=mission.SealProgress;
        wheel.localRotation=Quaternion.Euler(0,0,-245*seal);
        collar.localPosition=new(0,0,-.093f+.043f*seal);
        leakClock+=dt;
        float pulse=.5f+.5f*Mathf.Sin(leakClock*5);
        float flow=leaking?1-.8f*seal:0;
        vapor=Mathf.MoveTowards(vapor,flow,dt*1.75f);
        lightStrip.color=Color.Lerp(green,coral,vapor);
        lightStrip.intensity=1.6f+vapor*(1+3*pulse);
        Color status=leaking?coral:mission.Coolant==3?green:cyan;
        foreach(var strip in emergencyStrips)
            strip.sharedMaterial=Paint(leaking && pulse<.35f?amber:status);
        if(leaking)
        {
            actions[1].text=seal>0?$"SEALING   {(int)(seal*100)}%":"HOLD TO SEAL";
            actions[1].color=amber;
        }
        oxygenStatus.text=leaking?"O2   /   LEAK":mission.Coolant<3?"O2   /   SEALED":
            mission.Oxygen<100?"O2   /   REFILL":"O2   /   FULL";
        oxygenStatus.color=status;
        for(int i=0;i<reserve.Length;i++)
            reserve[i].sharedMaterial=Paint(i*5<mission.Oxygen?status:steel);

        mist.SetActive(vapor>0);
        if(vapor<=0)
        {
            if(leakSound.isPlaying) leakSound.Stop();
            return;
        }
        if(!leakSound.isPlaying && !rehearsing) leakSound.Play();
        leakSound.volume=.54f*vapor;
        leakSound.pitch=.75f+.4f*vapor;
        for(int i=0;i<PuffCount;i++)
        {
            float age=Mathf.Repeat(leakClock*(1.1f+.09f*(i%6))+i*.618034f,1);
            float spread=age*age;
            float angle=i*2.4f+age*2;
            var puff=plumes[i];
            float reach=age*(.67f+.25f*vapor);
            puff.transform.localPosition=new(reach*.58f+.19f*spread*Mathf.Sin(angle),
                reach*.36f+.21f*spread*Mathf.Cos(angle),-.13f*age+.08f*spread*Mathf.Sin(i));
            puff.transform.rotation=view.transform.rotation*Quaternion.Euler(0,0,angle*57.3f);
            puff.transform.localScale=Vector3.one*(.065f+.47f*age);
            puff.color=new Color(.62f+.38f*age,.91f,1,.85f*vapor*(1-age));
        }
    }

    void OnDestroy()
    {
        if(leakSound && leakSound.clip) Destroy(leakSound.clip);
        if(vaporSprite) Destroy(vaporSprite);
        if(vaporTexture) Destroy(vaporTexture);
        foreach(var clip in tones.Values) Destroy(clip);
        foreach(var paint in paints.Values) Destroy(paint);
    }
}