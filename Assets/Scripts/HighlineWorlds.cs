using System.Collections.Generic;
using UnityEngine;

public sealed partial class HighlineGame
{
    private enum Course { City, Canyon, Orbit }
    private Course course;
    private bool InOrbit => course == Course.Orbit;
    private string RecordKey => course == Course.City ? "HIGHLINE_BestMeters" : "HIGHLINE_BestMeters_" + course;
    private static readonly string[] CourseNames = { "도시 · 마지막 전철", "자연 · 운해 협곡", "우주 · 지구의 가장자리" };
    private static readonly string[] Walkers = { "옥상 곡예사", "산악 곡예사", "궤도 정비사" };
    private Transform skyline, helmet, oxygenPack, trailPack;
    private Material stone, pine, snow, solar, porcelain, vapor;
    private Mesh pineMesh;
    private AudioClip orbitHum, streamAmbience;
    private AudioSource courseAudio;
    private AudioSource music, fadingMusic;
    private bool musicEnabled;
    private AudioClip railAmbience, railSignal, ventRelease, suitTelemetry;
    private readonly AudioClip[] scores = new AudioClip[3];

    private AudioSource NewMusicSource()
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 0f;
        return source;
    }

    private void SelectScore()
    {
        var previous = music;
        music = fadingMusic;
        fadingMusic = previous;
        music.Stop();
        music.clip = scores[(int)course];
        music.volume = 0f;
        music.Play();
    }

    private void MixScore()
    {
        if (music == null) return;
        float gain = state == RunState.Paused ? .20f : .48f;
        if (state == RunState.Playing && Time.time < alertUntil) gain = .29f;
        float step = Time.unscaledDeltaTime * .72f;
        music.volume = musicEnabled ? Mathf.MoveTowards(music.volume, gain, step) : 0f;
        fadingMusic.volume = musicEnabled ? Mathf.MoveTowards(fadingMusic.volume, 0f, step) : 0f;
        if (fadingMusic.volume == 0f && fadingMusic.isPlaying) fadingMusic.Stop();
    }


    private void SetupCourseAudio()
    {
        const int rate=22050;
        var samples=new float[rate*2];
        for(int i=0;i<samples.Length;i++)
        {
            float t=i/(float)rate;
            float breathing = .5f+.5f*Mathf.Cos(Mathf.PI*t);
            float breath = Mathf.PerlinNoise(t*230f, 9.1f)-.5f;
            samples[i]=.12f*breathing*breath*Mathf.Sin(Mathf.PI*t*.5f)+.095f*Mathf.Sin(2*Mathf.PI*57f*t)+.042f*Mathf.Sin(2*Mathf.PI*86f*t)
                +.018f*Mathf.Sin(2*Mathf.PI*171f*t)*(1f+.4f*Mathf.Sin(Mathf.PI*t));
        }
        contactThump=MakeToneClip("Conducted impact",82f,.16f);
        orbitHum=AudioClip.Create("Orbital life support",samples.Length,1,rate,false);
        orbitHum.SetData(samples,0);
        for (int i=0;i<samples.Length;i++)
        {
            float t=i/(float)rate;
            float seam=Mathf.Repeat(t*4f,1f);
            float clack=Mathf.Exp(-seam*21f)*Mathf.Min(1f,seam*95f);
            samples[i]=.065f*Mathf.Sin(2*Mathf.PI*95*t)+.033f*Mathf.Sin(2*Mathf.PI*143*t)
                +.17f*clack*Mathf.Sin(2*Mathf.PI*431*t);
        }
        railAmbience=AudioClip.Create("Viaduct rail joints",samples.Length,1,rate,false);
        railAmbience.SetData(samples,0);
        scores[0]=Resources.Load<AudioClip>("HighlineAudio/LastTrain");
        scores[1]=Resources.Load<AudioClip>("HighlineAudio/CloudRavine");
        scores[2]=Resources.Load<AudioClip>("HighlineAudio/EarthLimb");
        railSignal=Resources.Load<AudioClip>("HighlineAudio/RailSignal");
        ventRelease=Resources.Load<AudioClip>("HighlineAudio/VentRelease");
        suitTelemetry=Resources.Load<AudioClip>("HighlineAudio/SuitTelemetry");
        musicEnabled=PlayerPrefs.GetInt("HIGHLINE_Music",ambienceEnabled?1:0)!=0;
        music=NewMusicSource();
        fadingMusic=NewMusicSource();
        streamAmbience=MakeNoiseClip("Ravine whitewater",2f,1250f,480f,.16f);
        courseAudio=gameObject.AddComponent<AudioSource>();
        courseAudio.loop=true;
    }

    private readonly List<Transform> courseSignals = new List<Transform>();

    private Transform Group(string name, Transform parent, Vector3 position)
    {
        var root = new GameObject(name).transform;
        root.SetParent(parent, false);
        root.localPosition = position;
        return root;
    }

    private void SetupCourses()
    {
        stone = MakeMaterial("Slate cliffs", new Color(.24f,.30f,.32f), .04f);
        pine = MakeMaterial("Spruce needles", new Color(.065f,.23f,.18f), 0f);
        snow = MakeMaterial("Alpine limestone", new Color(.75f,.83f,.80f), .04f);
        porcelain = MakeMaterial("Orbital ceramic", new Color(.78f,.83f,.86f), .38f);
        solar = MakeMaterial("Indigo photovoltaic cells", new Color(.065f,.13f,.37f), .62f);
        vapor = new Material(Resources.Load<Shader>("HighlineArt/HighlineMist"));
        var verts = new List<Vector3>();
        for (int tier=0; tier<3; tier++)
        for (int i=0; i<8; i++)
        {
            float radius = 1.4f - tier*.31f;
            float y = tier*1.1f;
            Vector3 edge = Quaternion.Euler(0,i*45,0)*Vector3.forward*radius;
            Vector3 next = Quaternion.Euler(0,(i+1)*45,0)*Vector3.forward*radius;
            verts.Add(edge+Vector3.up*y); verts.Add(next+Vector3.up*y); verts.Add(Vector3.up*(y+2.9f));
        }
        pineMesh = TriangleMesh("Layered spruce", verts);
        helmet = Group("Pressure helmet", head, Vector3.up*.10f);
        CreateLocalPrimitive(PrimitiveType.Sphere,"Ceramic helmet shell",Vector3.zero,new Vector3(.365f,.40f,.37f),porcelain,helmet);
        CreateLocalPrimitive(PrimitiveType.Sphere,"Amber visor",Vector3.forward*.046f,new Vector3(.37f,.265f,.34f),safetyTapeMaterial,helmet);
        oxygenPack = Group("Life support", acrobatVisual, new Vector3(0,1.01f,-.19f));
        CreateLocalPrimitive(PrimitiveType.Cube,"Telemetry pack",Vector3.zero,new Vector3(.34f,.45f,.19f),porcelain,oxygenPack);
        CreateLocalPrimitive(PrimitiveType.Cube,"Telemetry strip",Vector3.back*.101f,new Vector3(.24f,.032f,.016f),highBirdWingMaterial,oxygenPack);
        trailPack = Group("Alpine gear", acrobatVisual,new Vector3(0,1.04f,-.185f));
        CreateLocalPrimitive(PrimitiveType.Capsule,"Canvas rucksack",Vector3.zero,new Vector3(.31f,.20f,.19f),pine,trailPack);
        CreateLocalPrimitive(PrimitiveType.Cylinder,"Rolled blanket",Vector3.up*.16f,new Vector3(.105f,.205f,.105f),snow,trailPack).localRotation=Quaternion.Euler(0,0,90);
        SetupCourseAudio();
        ApplyCourse();
    }

    private void ApplyCourse()
    {
        bestMeters=PlayerPrefs.GetFloat(RecordKey,0f);
        skyline.gameObject.SetActive(course==Course.City);
        helmet.gameObject.SetActive(InOrbit);
        oxygenPack.gameObject.SetActive(InOrbit);
        trailPack.gameObject.SetActive(course==Course.Canyon);
        scarfTail.gameObject.SetActive(!InOrbit);
        suitMaterial.color = InOrbit ? new Color(.85f,.90f,.92f) : course==Course.Canyon ? new Color(.12f,.47f,.44f) : new Color(.17f,.23f,.31f);
        trouserMaterial.color = InOrbit ? new Color(.54f,.61f,.67f) : new Color(.12f,.17f,.22f);
        SelectScore();
        courseAudio.Stop();
        courseAudio.clip=InOrbit ? orbitHum : course==Course.Canyon ? streamAmbience : railAmbience;
        courseAudio.volume=ambienceEnabled?.48f:0f;
        if(courseAudio.clip!=null) courseAudio.Play();
        windAudio.pitch = InOrbit ? .43f : course==Course.Canyon ? 1.18f : 1f;
        if(citySky!=null) citySky.SetFloat("_Orbit",InOrbit ? 1f:0f);
    }

    private void ChangeCourse(int offset)
    {
        course=(Course)(((int)course+offset+3)%3);
        PlayerPrefs.SetInt("HIGHLINE_Course",(int)course);
        PlayerPrefs.Save();
        foreach(var chunk in cityChunks) RemoveChunk(chunk);
        cityChunks.Clear();
        ApplyCourse();
        ResetRun(false);
        UpdateWorldPresentation();
        UpdateCourseSignals(0f);
    }

    private static Mesh TriangleMesh(string name,List<Vector3> vertices)
    {
        var mesh=new Mesh {name=name};
        mesh.SetVertices(vertices);
        var indices=new int[vertices.Count];
        for(int i=0;i<indices.Length;i++) indices[i]=i;
        mesh.triangles=indices;
        mesh.RecalculateNormals();
        return mesh;
    }

    private static void MountMesh(Transform node, Mesh mesh, Material material)
    {
        node.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        node.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
    }

    private void RemoveChunk(Transform chunk)
    {
        if(chunk==null) return;
        // Each canyon block owns its continuous terrain mesh. Pines share one mesh.
        var terrain=chunk.GetComponent<MeshFilter>();
        if(terrain!=null) Destroy(terrain.sharedMesh);
        chunk.gameObject.SetActive(false);
        Destroy(chunk.gameObject);
    }

    private Vector3 CliffPoint(int side,int row,float worldZ)
    {
        float n=Mathf.PerlinNoise(3.7f+side,worldZ*.021f+30f);
        float ridge=Mathf.PerlinNoise(7f+side*2f,worldZ*.009f+13f);
        float x=7f+n*8f;
        float h=-39f;
        switch(row)
        {
            case 1: x+=5f; h=-18f+7f*n; break;
            case 2: x+=10f; h=-3f+16f*n; break;
            case 3: x+=17f; h=8f+22f*ridge; break;
            case 4: x+=37f; h=12f+19f*n; break;
            case 5: x+=66f; h=28f+64f*ridge; break;
            case 6: x+=99f; h=15f+32f*n; break;
        }
        return new Vector3(side*x,h,worldZ);
    }

    private void BuildCanyon(Transform chunk,int index)
    {
        var vertices=new List<Vector3>(576);
        float start=index*CityChunkMeters;
        for(int side=-1;side<=1;side+=2)
        for(int z=0;z<8;z++)
        for(int row=0;row<6;row++)
        {
            float z0=start+z*CityChunkMeters/8f, z1=start+(z+1)*CityChunkMeters/8f;
            Vector3 a=CliffPoint(side,row,z0)-chunk.position,b=CliffPoint(side,row,z1)-chunk.position;
            Vector3 c=CliffPoint(side,row+1,z0)-chunk.position,d=CliffPoint(side,row+1,z1)-chunk.position;
            if(side>0){vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(c);vertices.Add(b);vertices.Add(d);}
            else{vertices.Add(a);vertices.Add(c);vertices.Add(b);vertices.Add(c);vertices.Add(d);vertices.Add(b);}
        }
        Mesh ridgeMesh=TriangleMesh("Ravine strata",vertices);
        var cliffFaces=new List<int>();
        var summitFaces=new List<int>();
        for(int i=0;i<vertices.Count;i+=3)
        {
            float altitude=(vertices[i].y+vertices[i+1].y+vertices[i+2].y)/3f;
            var faces=altitude>45f ? summitFaces : cliffFaces;
            faces.Add(i); faces.Add(i+1); faces.Add(i+2);
        }
        ridgeMesh.subMeshCount=2;
        ridgeMesh.SetTriangles(cliffFaces,0);
        ridgeMesh.SetTriangles(summitFaces,1);
        MountMesh(chunk,ridgeMesh,stone);
        chunk.GetComponent<MeshRenderer>().sharedMaterials=new[]{stone,snow};
        CreateLocalPrimitive(PrimitiveType.Cube,"Glacial river",Vector3.down*38f,new Vector3(38f,.22f,CityChunkMeters+.1f),riverMaterial,chunk);
        var random=new System.Random(unchecked(index*371+713));
        for(int i=0;i<28;i++)
        {
            int side=i%2==0?1:-1;
            float z=start+(float)random.NextDouble()*CityChunkMeters;
            var point=Vector3.Lerp(CliffPoint(side,2,z),CliffPoint(side,3,z),(float)random.NextDouble());
            var tree=Group("Spruce",chunk,point-chunk.position-Vector3.up*.4f);
            tree.localScale=Vector3.one*(.8f+(float)random.NextDouble()*.95f);
            MountMesh(tree,pineMesh,pine);
            if(i%4==0) courseSignals.Add(tree);
        }
        float fogZ=(float)random.NextDouble()*28f-14f;
        float bankSide=(index&1)==0 ? 1f : -1f;
        Mist(chunk,new Vector3(bankSide*16f,-10f+5f*Mathf.Sin(index*1.9f),fogZ),
            new Vector3(30f+8f*Mathf.Cos(index),11f,1f));
        if(index==0) BuildDeparture(chunk,"Timber overlook",stone);
    }

    private void Mist(Transform chunk,Vector3 position,Vector3 scale)
    {
        CreateLocalPrimitive(PrimitiveType.Quad,"Drifting mist",position,scale,vapor,chunk);
    }

    private void BuildDeparture(Transform chunk,string name,Material material)
    {
        var deck=Group(name,chunk,new Vector3(0,WireHeight-.28f,-chunk.position.z));
        CreateLocalPrimitive(PrimitiveType.Cube,"Launch deck",Vector3.back*4f,new Vector3(7f,.48f,14f),material,deck);
        if(InOrbit)
        {
            for(int i=0;i<6;i++)
            {
                float z=1.8f-i*2.1f;
                CreateLocalPrimitive(PrimitiveType.Cube,"Hatch joint",new Vector3(0,.246f,z),new Vector3(6.8f,.012f,.042f),trimMaterial,deck);
                for(int side=-1;side<=1;side+=2)
                    CreateLocalPrimitive(PrimitiveType.Cube,"Deck guidance strip",new Vector3(side*2.8f,.255f,z-.65f),new Vector3(.12f,.018f,1.14f),highBirdWingMaterial,deck);
            }
            BuildCityBeam(deck,"Docking arm",new Vector3(3,-.5f,-5),new Vector3(19,-1f,18),1.1f,porcelain);
        }
        else
        {
            for(int i=0;i<26;i++)
            {
                float z=2.75f-i*.53f;
                CreateLocalPrimitive(PrimitiveType.Cube,"Timber tread",new Vector3(0,.26f,z),
                    new Vector3(6.7f,.067f,.48f),bootUpperMaterial,deck);
            }
            BuildCityBeam(deck,"Overlook anchor",new Vector3(-25,-2,-10),new Vector3(2,-.6f,-7),1.1f,stone);
            BuildCityBeam(deck,"Lower timber brace",new Vector3(-19,-11,-7),new Vector3(-1,-.6f,-7),.59f,bootUpperMaterial);
        }
        for(int side=-1;side<=1;side+=2)
        {
            BuildCityBeam(deck,"Edge rail",new Vector3(side*3.3f,1f,-10f),new Vector3(side*3.3f,1f,2.8f),.12f,material);
            for(int z=-9;z<=3;z+=4) BuildCityBeam(deck,"Stanchion",new Vector3(side*3.3f,0,z),new Vector3(side*3.3f,1f,z),.1f,material);
        }
    }

    private void BuildOrbit(Transform chunk,int index)
    {
        int side=(index&1)==0?1:-1;
        Vector3 hub=new Vector3(side*20f,WireHeight-1.4f,0);
        var module=Group("Orbital service module",chunk,hub);
        CreateLocalPrimitive(PrimitiveType.Capsule,"Pressure hull",Vector3.zero,new Vector3(5,9,5),porcelain,module).localRotation=Quaternion.Euler(90,0,0);
        for(int z=-6;z<=6;z+=3)
            CreateLocalPrimitive(PrimitiveType.Cylinder,"Hull band",Vector3.forward*z,new Vector3(5.12f,.22f,5.12f),trimMaterial,module).localRotation=Quaternion.Euler(90,0,0);
        for(int wing=-1;wing<=1;wing+=2)
        {
            var array=Group("Solar wing",module,new Vector3(wing*6,1,0));
            array.localRotation=Quaternion.Euler(0,0,wing*17);
            for(int j=0;j<3;j++)
            {
                var panel=new Vector3(wing*(1+j*3.8f),0,0);
                CreateLocalPrimitive(PrimitiveType.Cube,"Photovoltaic panel",panel,new Vector3(3.55f,.17f,10),solar,array);
                for(int k=-4;k<=4;k+=2) CreateLocalPrimitive(PrimitiveType.Cube,"Cell busbar",panel+new Vector3(0,.10f,k),new Vector3(3.54f,.02f,.055f),porcelain,array);
            }
        }
        var emitter=Group("Attitude thruster",module,new Vector3(-side*2.4f,2.5f,-5));
        CreateLocalPrimitive(PrimitiveType.Cylinder,"Jet nozzle",Vector3.zero,new Vector3(1.2f,.7f,1.2f),trimMaterial,emitter);
        CreateLocalPrimitive(PrimitiveType.Sphere,"Pulse beacon",Vector3.up*.78f,new Vector3(1.1f,.5f,1.1f),highBirdWingMaterial,emitter);
        courseSignals.Add(emitter);
        if(index==0) BuildDeparture(chunk,"Airlock gantry",porcelain);
    }

    private void DressCityCourse(Transform chunk,int index)
    {
        CreateLocalPrimitive(PrimitiveType.Cube,"Elevated rail bed",new Vector3(4,1,0),new Vector3(3.9f,.75f,CityChunkMeters+.03f),trimMaterial,chunk);
        for(int side=-1;side<=1;side+=2)
            CreateLocalPrimitive(PrimitiveType.Cube,"Rail",new Vector3(4+side*.85f,1.45f,0),new Vector3(.12f,.20f,CityChunkMeters),wireMaterial,chunk);
        CreateLocalPrimitive(PrimitiveType.Cube,"Viaduct pier",new Vector3(4,-15,0),new Vector3(1.65f,32f,2.3f),buildingMaterial,chunk);
        if(index==2) BuildCrane(chunk,new Vector3(-10f,StreetHeight,0),67f,-1);
        var vent=Group("Steam outlet",chunk,new Vector3(-7.8f,WireHeight-1.2f,2f));
        CreateLocalPrimitive(PrimitiveType.Cylinder,"Vent collar",Vector3.zero,new Vector3(1,.6f,1),trimMaterial,vent);
        var plume=Group("Steam direction",vent,Vector3.up*.4f);
        Mist(plume,Vector3.up*2.3f,new Vector3(2.2f,5.3f,1));
        courseSignals.Add(plume);
    }

    private void AnimateCourseSignals(float dt)
    {
        float proximity=Mathf.InverseLerp(10f,0f,nextWindDistance-distanceMeters);
        float strength=gustActive?1f:gustWarningTimer>0f?.70f:.11f;
        for(int i=courseSignals.Count-1;i>=0;i--)
        {
            var node=courseSignals[i];
            if(node==null){courseSignals.RemoveAt(i);continue;}
            bool preview = state==RunState.Playing && !gustActive && gustWarningTimer<=0 && proximity>0f;
            int direction = preview ? upcomingWindDirection : windDirection;
            float localStrength = preview ? Mathf.Lerp(strength,.65f,proximity) : strength;
            if (course == Course.Canyon && preview)
                localStrength *= Mathf.SmoothStep(0f,1f,proximity*1.6f + Mathf.Clamp((node.position.z-distanceMeters)/50f,0f,1f)-.6f);
            if(course!=Course.Canyon)
            {
                bool nearby=crossingRig!=null && Mathf.Abs(node.position.z-contactDistance)<29f;
                localStrength=nearby && (crossing==Crossing.Exhaust || crossing==Crossing.Roll) ? Mathf.InverseLerp(17f,0f,contactDistance-distanceMeters):.10f;
                direction=crossingSide;
                proximity=localStrength;
            }
            float phase=Time.time*2f+node.position.z*.12f;
            if(InOrbit)
            {
                float pulse=(gustActive||gustWarningTimer>0f||proximity>.2f)?1f+.8f*Mathf.Abs(Mathf.Sin(Time.time*8f)):1f;
                node.localScale=new Vector3(1,pulse,1);
                node.localRotation=Quaternion.Euler(0,0,-direction*localStrength*32f);
            }
            else
            {
                float angle=course==Course.City?40f:10f;
                node.localRotation=Quaternion.Slerp(node.localRotation,Quaternion.Euler(0,0,-direction*localStrength*angle+Mathf.Sin(phase)*2f),1f-Mathf.Exp(-dt*6f));
            }
        }
    }

    private enum Crossing { Exhaust, Cargo, AnchorPulse, DockPulse, Roll, Drone, Rockfall }
    private Crossing crossing;
    private int crossingNumber, crossingSide;
    private float contactDistance, orbitRoll;
    private bool crossingResolved, lowDrone;
    private Transform crossingRig, movingPart, warningLamp, exhaustPlume;
    private AudioClip contactThump;

    private void ClearCrossing()
    {
        if (crossingRig != null)
        {
            crossingRig.gameObject.SetActive(false);
            Destroy(crossingRig.gameObject);
        }
        crossingRig = movingPart = warningLamp = exhaustPlume = null;
    }

    private void ResetCrossings()
    {
        ClearCrossing();
        crossingNumber = 0;
        contactDistance = course == Course.Canyon ? 155f : InOrbit ? 26f : 25f;
        orbitRoll = 0f;
        crossingResolved = false;
    }

    private bool HasWave => crossingRig != null &&
        (crossing == Crossing.DockPulse || crossing == Crossing.AnchorPulse);

    private float CableWave(float z)
    {
        if (!HasWave) return 0f;
        float center = contactDistance + (contactDistance - distanceMeters) * .85f;
        float t = z - center;
        return .42f * Mathf.Exp(-t*t/.85f) - .11f * Mathf.Exp(-(t-1.25f)*(t-1.25f));
    }

    private void SpawnCrossing()
    {
        int slot = crossingNumber % 3;
        crossing = course == Course.Canyon ? Crossing.Rockfall : InOrbit ? (slot == 0 ? Crossing.DockPulse : slot == 1 ? Crossing.Roll : Crossing.Drone)
            : (slot == 0 ? Crossing.Exhaust : slot == 1 ? Crossing.Cargo : Crossing.AnchorPulse);
        crossingSide = ((patternSeed + crossingNumber) & 1) == 0 ? 1 : -1;
        lowDrone = ((crossingNumber / 3 + patternSeed) & 1) == 0;
        crossingResolved = false;
        crossingRig = Group(crossing.ToString(), transform, new Vector3(0, WireHeight, contactDistance));
        string warning;
        if (crossing == Crossing.Cargo)
        {
            movingPart = Group("Suspended girder", crossingRig, Vector3.zero);
            CreateLocalPrimitive(PrimitiveType.Cube,"Steel web",Vector3.zero,new Vector3(2.6f,.28f,.20f),flagMaterial,movingPart);
            for (int side=-1;side<=1;side+=2)
            {
                CreateLocalPrimitive(PrimitiveType.Cube,"Girder flange",Vector3.up*(side*.16f),new Vector3(2.7f,.07f,.48f),safetyTapeMaterial,movingPart);
                BuildCityBeam(movingPart,"Lifting sling",new Vector3(side,.18f,0),Vector3.up*3.4f,.045f,wireMaterial);
            }
            BuildCityBeam(movingPart,"Hoist line",Vector3.up*3.4f,Vector3.up*16f,.04f,wireMaterial);
            warning = "크레인 경광등 · 자재 아래로 Ctrl 숙이기";
        }
        else if (crossing == Crossing.Drone)
        {
            movingPart = Group("Inspection sled", crossingRig, Vector3.zero);
            CreateLocalPrimitive(PrimitiveType.Capsule,"Instrument housing",Vector3.zero,new Vector3(.68f,.25f,.46f),porcelain,movingPart);
            for (int side=-1;side<=1;side+=2)
                CreateLocalPrimitive(PrimitiveType.Cube,"Scanning array",Vector3.right*(side*.48f),new Vector3(.42f,.055f,.28f),solar,movingPart);
            CreateLocalPrimitive(PrimitiveType.Sphere,"Scan lens",Vector3.back*.23f,new Vector3(.20f,.14f,.10f),lowDrone?lowBirdWingMaterial:highBirdWingMaterial,movingPart);
            warning = lowDrone ? "낮은 탐색등 · 드론 위로 Space 점프" : "높은 탐색등 · 드론 아래로 Ctrl 숙이기";
        }
        else if (crossing == Crossing.Rockfall)
        {
            movingPart = Group("Falling boulder", crossingRig, Vector3.zero);
            var rock = CreateLocalPrimitive(PrimitiveType.Sphere, "Slate boulder", Vector3.zero,
                new Vector3(.94f,.67f,.81f), stone, movingPart);
            rock.localRotation = Quaternion.Euler(21f,24f,32f);
            CreateLocalPrimitive(PrimitiveType.Sphere, "Broken rock face", new Vector3(.19f,.05f,-.21f),
                new Vector3(.57f,.41f,.46f), snow, movingPart).localRotation = Quaternion.Euler(12f,41f,65f);
            warning = "낙석 · 바위가 줄에 닿기 직전 Space";
        }
        else if (crossing == Crossing.Exhaust)
        {
            var vent = Group("Pressure duct",crossingRig,new Vector3(-crossingSide*3.6f,-.45f,0));
            CreateLocalPrimitive(PrimitiveType.Cube,"Vent housing",Vector3.down*.3f,new Vector3(1.25f,.75f,1.3f),trimMaterial,vent);
            movingPart=Group("Louver hinge",vent,new Vector3(-crossingSide*.54f,.11f,0));
            CreateLocalPrimitive(PrimitiveType.Cube,"Hinged lid",Vector3.right*crossingSide*.54f,new Vector3(1.12f,.10f,1.24f),wireMaterial,movingPart);
            exhaustPlume=Group("Exhaust jet",vent,Vector3.up*.2f);
            exhaustPlume.localRotation=Quaternion.Euler(0,0,-crossingSide*70f);
            Mist(exhaustPlume,Vector3.up*2f,new Vector3(1.8f,5.6f,1f));
            exhaustPlume.gameObject.SetActive(false);
            warning = crossingSide>0 ? "배기구 개방 · 오른쪽으로 밀림" : "배기구 개방 · 왼쪽으로 밀림";
        }
        else if (crossing == Crossing.Roll)
            warning = crossingSide>0 ? "자세 제어 분사 · 오른쪽 회전 예고" : "자세 제어 분사 · 왼쪽 회전 예고";
        else
            warning = InOrbit ? "도킹등 점멸 · 파동이 발에 닿기 직전 Space" : "고정부 진동 · 솟아오는 줄을 Space로 넘기";
        var mount = movingPart != null && crossing != Crossing.Exhaust ? movingPart : crossingRig;
        Vector3 light = mount == crossingRig ? new Vector3(-crossingSide*3.5f,.6f,0) : Vector3.up*.3f;
        warningLamp=CreateLocalPrimitive(PrimitiveType.Sphere,"Approach beacon",light,Vector3.one*.34f,InOrbit?highBirdWingMaterial:lowBirdWingMaterial,mount);
        if (HasWave)
        {
            // Place the beacon at the point where the cable disturbance originates.
            warningLamp.localPosition = new Vector3(.46f,.2f,(contactDistance-distanceMeters)*.85f);
            CreateLocalPrimitive(PrimitiveType.Cylinder,"Cable coupling",warningLamp.localPosition-Vector3.right*.46f, new Vector3(.28f,.22f,.28f),wireMaterial,crossingRig).localRotation=Quaternion.Euler(90,0,0);
        }
        if (course == Course.City && crossing != Crossing.Exhaust) PlayEffect(railSignal);
        if (InOrbit && crossing != Crossing.DockPulse) PlayEffect(suitTelemetry);
        if (crossing == Crossing.Rockfall) PlayEffect(warningClip);
        alertText = warning;
        alertUntil = Time.time + 3.2f;
    }

    private void UpdateCrossing(float difficulty, bool crouching)
    {
        float ahead = contactDistance - distanceMeters;
        if (course != Course.Canyon) gustRate = 0f;
        if (crossingRig == null && ahead > 17f) return;
        if (crossingRig == null) SpawnCrossing();
        warningLamp.localScale = Vector3.one * (.27f + .22f*Mathf.Abs(Mathf.Sin(balanceTime*9f)));
        if (crossing == Crossing.Exhaust)
            movingPart.localRotation = Quaternion.Euler(0,0,crossingSide*75f*Mathf.SmoothStep(0,1,(17f-ahead)/13f));
        if (exhaustPlume != null) exhaustPlume.gameObject.SetActive(ahead < .8f && ahead > -5f);
        if (crossing == Crossing.Drone || crossing == Crossing.Cargo)
        {
            float y = crossing == Crossing.Cargo ? 1.57f : lowDrone ? .28f : 1.55f;
            movingPart.localPosition = new Vector3(crossingSide*Mathf.Clamp(ahead*.55f,-8f,8f),y,0);
        }
        if (crossing == Crossing.Rockfall)
        {
            float x = crossingSide * Mathf.Clamp(ahead*.63f,-7f,9f);
            float height = ahead > 0f ? .27f + ahead*.26f : .27f + ahead*.55f;
            movingPart.localPosition = new Vector3(x,height,0);
            movingPart.localRotation = Quaternion.Euler(ahead*32f,0f,ahead*20f);
        }
        if (ahead <= 0f && !crossingResolved)
        {
            crossingResolved = true;
            bool airborne = jumpTimer > .06f && jumpTimer < JumpDuration-.045f;
            if (crossing == Crossing.Roll)
            {
                orbitRoll = crossingSide*Mathf.Lerp(19f,27f,difficulty);
                alertText = "관성 회전 · 반대 키로 회전을 멈추세요";
            }
            else if (crossing == Crossing.Exhaust)
            {
                leanVelocity += crossingSide*Mathf.Lerp(24f,35f,difficulty);
                alertText = "배기 분출 · 짧게 반대 보정";
                PlayEffect(ventRelease);
            }
            else
            {
                float jumpProgress = Mathf.Clamp01(1f - jumpTimer / JumpDuration);
                bool cleared = crossing == Crossing.Rockfall ? 4.4f * jumpProgress * (1f - jumpProgress) > .63f :
                    HasWave || (crossing == Crossing.Drone && lowDrone) ? airborne : crouching && jumpTimer <= 0f;
                if (!cleared)
                {
                    string impact = crossing == Crossing.Cargo ? "철골 충돌" :
                        crossing == Crossing.Rockfall ? "낙석 충돌" : crossing == Crossing.Drone ? "드론 충돌" : null;
                    if (impact != null)
                    {
                        leanAngle = crossingSide * BalanceLimit;
                        PlayEffect(contactThump);
                        Fall(impact);
                        return;
                    }
                    leanAngle += crossingSide*Mathf.Lerp(8f,12f,difficulty);
                    leanVelocity += crossingSide*14f;
                    PlayEffect(contactThump);
                }
                alertText = cleared ? "통과" : "충격 · 반대쪽으로 균형 회복";
            }
            alertUntil=Time.time+1.25f;
        }
        if (crossing==Crossing.Exhaust && ahead<=0f && ahead>-4f)
            gustRate=crossingSide*31f*Mathf.Clamp01(1f+ahead/4f);
        if (ahead < -9f)
        {
            ClearCrossing();
            crossingNumber++;
            contactDistance += course == Course.Canyon ? 200f : Mathf.Lerp(43f,32f,difficulty)+UnityEngine.Random.Range(-3f,3f);
        }
    }

    private void DisposeWorlds()
    {
        foreach(var chunk in cityChunks) if(chunk!=null && chunk.GetComponent<MeshFilter>()!=null) Destroy(chunk.GetComponent<MeshFilter>().sharedMesh);
        foreach(var mat in new[]{stone,pine,snow,solar,porcelain,vapor}) if(mat!=null) Destroy(mat);
        if(contactThump!=null) Destroy(contactThump);
        if(railAmbience!=null) Destroy(railAmbience);
        if(orbitHum!=null) Destroy(orbitHum);
        if(streamAmbience!=null) Destroy(streamAmbience);
        if(pineMesh!=null) Destroy(pineMesh);
    }
}
