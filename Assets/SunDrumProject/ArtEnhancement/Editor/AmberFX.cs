// Adapt the supplied POLYGON effects as independent, editable URP prefabs.
// Existing scene overrides and assets are left in place when completing a partial build.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using PS = UnityEngine.ParticleSystem;
using Object = UnityEngine.Object;
using V = UnityEngine.Vector3;

public static class AmberFX
{
    const string Src = "Assets/PolygonNatureBiomes/PNB_Enchanted_Forest/FX/";
    const string Out = "Assets/SunDrumProject/ArtEnhancement/EnvironmentFX/";
    const float Water = -.262f;
    static readonly string[] Areas = { "02_Area_A_Opening", "03_Area_B_Goddess", "04_Area_C1_Culture", "05_Area_C2_DrumWorkshop", "06_Area_D_RitualPlaza" };

    static T Load<T>(string path) where T:Object {
        var a = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!a) throw new InvalidOperationException("Missing particle asset " + path);
        return a;
    }
    static PS.MinMaxCurve Range(float a,float b) => new PS.MinMaxCurve(a,b);
    static PS.MinMaxGradient Colors(string a,string b) => new PS.MinMaxGradient(SD.Hex(a),SD.Hex(b));
    static Gradient Fade(params float[] alpha) {
        var gradient = new Gradient();
        var keys = new GradientAlphaKey[alpha.Length/2];
        for(int i=0;i<keys.Length;i++) keys[i]=new GradientAlphaKey(alpha[2*i+1],alpha[2*i]);
        gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},keys);
        return gradient;
    }
    static void Velocity(PS ps,V low,V high){
        var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.Local;
        v.x=Range(low.x,high.x); v.y=Range(low.y,high.y); v.z=Range(low.z,high.z);
        v.speedModifier=1;
    }
    static void Noise(PS ps,float strength,float frequency,float scroll) {
        var n=ps.noise; n.enabled = strength>0; if (!n.enabled) return;
        n.separateAxes=false; n.strength=Range(strength*.48f,strength);
        n.positionAmount=1; n.frequency=frequency; n.scrollSpeed=scroll;
        n.damping=false; n.quality=ParticleSystemNoiseQuality.Medium; n.octaveCount=2;
        n.octaveMultiplier=.23f; n.octaveScale=2.08f;
    }
    static Material Surface(string id,int style,string texture,float intensity,float opacity=1,float core=.15f,float halo=.18f) {
        string path=Out+"Materials/MAT_FX_"+id+".mat";
        var result=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(result) return result;
        var shader=Load<Shader>(Out+"AmberParticle.shader");
        var m=new Material(shader){name="MAT_FX_"+id};
        m.SetTexture("_BaseMap",Load<Texture2D>(Src+"FX_Textures/"+texture+".png"));
        m.SetFloat("_Style",style); m.SetFloat("_Energy",intensity); m.SetFloat("_Opacity",opacity);
        m.SetFloat("_Core",core); m.SetFloat("_Halo",halo);
        m.SetFloat("_Near",style==1?4f:1.2f);
        m.SetFloat("_SoftDistance",style==1?.86f:.14f);
        m.SetFloat("_Far",style==1?65f:43f);
        m.SetFloat("_DstBlend",(float)(style==0||style==4?BlendMode.One:BlendMode.OneMinusSrcAlpha));
        AssetDatabase.CreateAsset(m,path);
        return m;
    }

    static GameObject Make(string id,string source,Material material,float rate,V box,PS.MinMaxCurve life,PS.MinMaxCurve size,PS.MinMaxGradient colors,Action<PS,ParticleSystemRenderer> style) {
        var path=Out+"Prefabs/FX_"+id+".prefab";
        var prior=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(prior) return prior;
        var g=Object.Instantiate(Load<GameObject>(Src+"FX_Prefabs/FX_"+source+".prefab"));
        try {
            g.name="FX_"+id; g.transform.SetPositionAndRotation(V.zero,Quaternion.identity); g.transform.localScale=V.one;
            var ps=g.GetComponent<PS>(); ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;
            main.duration=Mathf.Max(5,life.constantMax); main.simulationSpeed=1;
            main.simulationSpace=ParticleSystemSimulationSpace.Local; main.scalingMode=ParticleSystemScalingMode.Shape;
            main.startLifetime=life; main.startDelay=0; main.startSpeed=0; main.startColor=colors;
            main.startSize3D=false; main.startSize=size; main.startRotation3D=false; main.startRotation=0;
            main.gravityModifier=0; main.flipRotation=0;
            main.maxParticles=Mathf.Max(14,Mathf.CeilToInt(rate*life.constantMax*1.9f));
            main.loop=true; main.prewarm=true; main.playOnAwake=true; main.cullingMode=ParticleSystemCullingMode.Pause;
            var em=ps.emission; em.enabled=true; em.rateOverTime=rate; em.rateOverDistance=0;
            var shape=ps.shape; shape.enabled=true; shape.shapeType=ParticleSystemShapeType.Box;
            shape.position=V.zero; shape.rotation=V.zero; shape.scale=box; shape.boxThickness=V.one;
            var vel=ps.velocityOverLifetime;vel.enabled=false;
            var collision=ps.collision;collision.enabled=false;
            var spin=ps.rotationOverLifetime;spin.enabled=false;
            var spinSpeed=ps.rotationBySpeed;spinSpeed.enabled=false;
            var limit=ps.limitVelocityOverLifetime;limit.enabled=false;
            var noise=ps.noise;noise.enabled=false;
            var color=ps.colorOverLifetime; color.enabled=true;
            color.color=Fade(0,0,.19f,1,.72f,1,1,0);
            var r=ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode=ParticleSystemRenderMode.Billboard; r.alignment=ParticleSystemRenderSpace.View;
            r.shadowCastingMode=ShadowCastingMode.Off; r.receiveShadows=false;
            r.sharedMaterials=new[]{material}; r.enableGPUInstancing=false;
            r.lightProbeUsage=LightProbeUsage.Off; r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            r.maxParticleSize=.12f; r.minParticleSize=0; r.sortMode=ParticleSystemSortMode.Distance;
            r.SetActiveVertexStreams(new List<ParticleSystemVertexStream>{ParticleSystemVertexStream.Position,ParticleSystemVertexStream.Color,ParticleSystemVertexStream.UV});
            style(ps,r);
            var output=PrefabUtility.SaveAsPrefabAsset(g,path);
            if(!output) throw new InvalidOperationException("Cannot save " + path);
            return output;
        } finally {Object.DestroyImmediate(g);}
    }

    static void Glow(PS ps,ParticleSystemRenderer renderer) {
        // Enlarge the original dust curves without flattening their time profile.
        var size=ps.sizeOverLifetime; size.sizeMultiplier=7.7f;
        var c=ps.colorOverLifetime;
        c.color=new PS.MinMaxGradient(
            Fade(0,0,.16f,.6f,.29f,1,.45f,.55f,.58f,1,.82f,.65f,1,0),
            Fade(0,0,.2f,1,.38f,.58f,.57f,.9f,.75f,.5f,.87f,.75f,1,0));
        Noise(ps,.106f,.47f,.11f);
        Velocity(ps,new V(-.025f,-.058f,-.035f),new V(.093f,.065f,.04f));
    }
    static void Flutter(PS ps,ParticleSystemRenderer r,bool leaf) {
        var main=ps.main;
        main.startRotation3D=true;
        main.startRotationX=Range(-.78f,.78f);main.startRotationY=Range(-.68f,.80f);main.startRotationZ=Range(-3.14f,3.14f);
        var rot=ps.rotationOverLifetime;rot.enabled=true;rot.separateAxes=true;
        rot.x=Range(-.98f,1.25f);rot.y=Range(-1.1f,.93f);rot.z=Range(-.85f,.93f);
        Velocity(ps,new V(.02f,leaf?-.72f:-.63f,-.12f),new V(.24f,leaf?-.46f:-.38f,.12f));
        Noise(ps,leaf?.34f:.26f,.32f,.44f);
        if(leaf){
            var mesh=Load<GameObject>(Src+"FX_Models/FX_Leaf_01.fbx").GetComponentInChildren<MeshFilter>(true).sharedMesh;
            r.renderMode=ParticleSystemRenderMode.Mesh;r.alignment=ParticleSystemRenderSpace.Local;
            r.mesh=mesh;
            float width=Mathf.Max(mesh.bounds.size.x,mesh.bounds.size.y,mesh.bounds.size.z);
            main.startSize=Range(.112f/width,.196f/width);
        }
    }
    static void Vapour(PS ps,ParticleSystemRenderer r,bool splash) {
        var main=ps.main; main.startSize3D=true;
        main.startSizeX=splash?Range(1.32f,2.5f):Range(4.2f,8.2f);
        main.startSizeY=splash?Range(.85f,1.78f):Range(.85f,1.65f);
        main.startSizeZ=Range(.98f,1.02f); main.startRotation=Range(-.095f,.095f);
        var spin=ps.rotationOverLifetime;spin.enabled=true;spin.separateAxes=false;spin.z=Range(-.016f,.016f);
        r.maxParticleSize=1.7f;
        if(splash)Velocity(ps,new V(-.25f,.17f,-.39f),new V(.35f,.52f,-.048f));
        else Velocity(ps,new V(.089f,-.025f,-.045f),new V(.228f,.055f,.083f));
        Noise(ps,splash?.11f:.048f,.32f,.08f);
    }
    static void Flow(PS ps,ParticleSystemRenderer r) {
        r.renderMode=ParticleSystemRenderMode.HorizontalBillboard;
        var main=ps.main; main.startRotation=Range(-Mathf.PI,Mathf.PI);
        var rot=ps.rotationOverLifetime;rot.enabled=true;rot.separateAxes=false;rot.z=Range(-.35f,.35f);
        Velocity(ps,new V(-.018f,0,.21f),new V(.018f,0,.34f));
    }
    static Transform Child(Transform p,string name) {
        var prior=p.Find(name); return prior?prior:SD.Node(name,p).transform;
    }
    static V Ground(float x,float z,float h) {
        var terrain=Terrain.activeTerrain;
        return new V(x,terrain.SampleHeight(new V(x,0,z))+terrain.transform.position.y+h,z);
    }

    public static void Build() {
        SD.Dir(Out+"Prefabs");SD.Dir(Out+"Materials");
        const string Soft="Circle_Soft_Tex_01", Dot="Circle_Tex_01", Leaf="Leaf_Tex_01";
        const string Dust="Dust_Spots_01", Fall="Leaves_01", Fog="Fog_01", Splash="Water_Splash_01";
        var gold=Colors("ffac44","fff3b4");
        var lit=Surface("DriftingGold",0,Soft,3.85f,.94f,.16f,.15f);
        var air=Make("GoldenAmbientParticles",Dust,lit,10.2f,new V(10,4.9f,7),Range(5.5f,9.2f),Range(.099f,.231f),gold,Glow);
        var near=Make("GoldenForeground",Dust,Surface("SoftGold",0,Soft,3.18f,.95f,.149f,.21f),3.3f,new V(4.4f,2.75f,2.35f),Range(4,7.1f),Range(.082f,.165f),Colors("ffa339","ffe381"),Glow);
        var motes=Make("SunRayDust",Dust,Surface("LightDust",0,Dot,3.08f,.82f,.22f,.112f),7.7f,new V(1.74f,7.3f,2.6f),Range(5.3f,9.9f),Range(.063f,.145f),Colors("ffd168","fff3c1"),Glow);
        var insects=Make("Fireflies","Fireflies_01",Surface("Fireflies",0,Soft,5.4f,1,.13f,.188f),1.34f,new V(3.5f,1.4f,2.9f),
            Range(5.4f,12.6f),Range(.174f,.306f),Colors("ffae29","ffeb6a"),(ps,r)=>{
                var c=ps.colorOverLifetime;
                c.color=new PS.MinMaxGradient(
                    Fade(0,0,.13f,1,.29f,.075f,.42f,1,.52f,.15f,.79f,1,.89f,.28f,1,0),
                    Fade(0,0,.23f,.43f,.3f,1,.49f,.23f,.72f,.63f,.79f,.11f,.91f,1,1,0));
                Noise(ps,.42f,.47f,.26f);
                Velocity(ps,new V(-.062f,-.048f,-.071f),new V(.086f,.055f,.062f));
            });
        var petals=Make("FloatingPetals",Fall,Surface("Petal",3,Soft,1.55f),1.04f,new V(5.4f,.97f,3.2f),Range(5.5f,8.7f),Range(.083f,.162f),
            Colors("ff8233","ffd06a"),(ps,r)=>Flutter(ps,r,false));
        var leaves=Make("FallingLeaves",Fall,Surface("GreenLeaf",2,Leaf,1.08f),.78f,new V(7,.86f,3.5f),Range(5,8.1f),Range(.13f,.23f),
            Colors("66873b","d6ae49"),(ps,r)=>Flutter(ps,r,true));
        var haze=Make("GroundMist",Fog,Surface("GroundMist",1,Soft,1,.088f),.68f,new V(6.3f,.49f,2.2f),Range(9.4f,13),Range(3,5),
            Colors("efc69e","ffeece"),(ps,r)=>Vapour(ps,r,false));
        var spray=Make("WaterfallMist",Fog,Surface("WaterfallMist",1,Soft,1.18f,.235f),4.15f,new V(1.98f,.29f,.19f),Range(1.3f,2.4f),Range(1,2),
            Colors("c3ece9","fff0cd"),(ps,r)=>Vapour(ps,r,true));
        var drops=Make("WaterfallSplash",Splash,Surface("WaterDrops",6,Dot,1.42f,.86f),79,new V(1.76f,.098f,.37f),Range(.32f,.7f),Range(.024f,.122f),
            Colors("abd7d3","ffebc8"),(ps,r)=>{
                var main=ps.main; main.gravityModifier=.91f;
                Velocity(ps,new V(-1.47f,1.06f,-1.61f),new V(1.42f,3.65f,.16f));
            });
        var foam=Make("FoamRings",Splash,Surface("Foam",5,Soft,1.34f,.86f),7.2f,new V(1.56f,.002f,.35f),Range(.73f,1.68f),Range(.42f,1.14f),
            Colors("b8ded9","fff1d5"),(ps,r)=>{
                Flow(ps,r);
                var size=ps.sizeOverLifetime;
                size.size=new PS.MinMaxCurve(1,AnimationCurve.EaseInOut(0,.28f,1,1));
            });
        var glints=Make("WaterSparkles","Sparkles",Surface("WaterGlint",4,"Sparkle_Tex_01",4.4f),5.21f,new V(1.7f,.002f,2.28f),
            Range(.42f,1.12f),Range(.132f,.52f),Colors("ffb24c","ffef9e"),(ps,r)=>{
                r.renderMode=ParticleSystemRenderMode.HorizontalBillboard;
                var size=ps.sizeOverLifetime;size.sizeMultiplier=10.8f;
                var main=ps.main;main.startRotation=Range(-.38f,.38f);
            });
        var drifting=Make("StreamLeaves",Fall,Surface("FloatingLeaf",2,"Leaf_Tex_02",1.29f),.48f,new V(1.07f,.002f,.43f),Range(4.7f,7.25f),Range(.15f,.28f),
            Colors("a2ae47","e6b251"),Flow);
        var afloat=Make("StreamPetals",Fall,Surface("FloatingPetal",3,Soft,1.54f),.38f,new V(1.06f,.002f,.45f),Range(4.7f,7.5f),Range(.094f,.168f),
            Colors("ff9941","ffd267"),Flow);


        var zones=new Dictionary<string,Transform>();
        foreach(var path in Areas) {
            string zone=path.Split('_')[2];
            var parent=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().First(o=>o.name==path);
            zones[zone]=Child(parent.transform,zone+"_AmbientFX");
        }
        int created=0; uint seed=107331;
        var count=new Dictionary<string,int>();
        void Place(string area,GameObject prefab,V location,float emission=1,float yaw=0,float tilt=0,float pitch=0,bool eddy=false) {
            string title=prefab.name.Substring(3);
            if(eddy)title=prefab==foam?"RockFoam":"RockSpray";
            string key=area+"_"+title;
            var parent=Child(zones[area],key);
            count.TryGetValue(key,out int n);
            string name=key+"_"+(n+1).ToString("00");
            count[key]=n+1;
            seed=unchecked(seed*1664525+1013904223);
            if(parent.Find(name))return;
            var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
            go.name=name; go.transform.SetPositionAndRotation(location,Quaternion.Euler(pitch,yaw,tilt));
            var ps=go.GetComponent<PS>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            ps.useAutoRandomSeed=false; ps.randomSeed=seed;
            if(!Mathf.Approximately(emission,1)){
                var em=ps.emission; em.rateOverTimeMultiplier*=emission;
            }
            if(eddy){
                var main=ps.main;
                var shape=ps.shape;
                if(prefab==foam){
                    main.startSize=Range(.176f,.49f);main.startLifetime=Range(.55f,1.14f);
                    shape.scale=new V(.34f,.002f,.19f);
                } else {
                    main.startSize=Range(.016f,.048f);main.startLifetime=Range(.14f,.31f);
                    shape.scale=new V(.31f,.031f,.19f);
                    Velocity(ps,new V(-.23f,.59f,.12f),new V(.24f,1.54f,.55f));
                }
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(go);
            PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(ps);
            ++created;
        }
        // Air chambers are behind or beside the focal objects, never on their faces.
        Place("A",near,new V(1.21f,1.68f,-2.43f));
        Place("A",near,new V(-3.67f,1.42f,-1.61f),.78f);
        Place("A",air,new V(1.06f,2.32f,3.24f));
        Place("A",air,new V(4.6f,3.86f,10.43f),.71f);
        Place("A",air,Ground(12,-3.76f,2.28f),.57f);
        Place("A",insects,Ground(-3.83f,.59f,.92f));
        Place("A",insects,Ground(2.21f,-1.87f,.83f));
        Place("A",insects,Ground(.08f,3.04f,.94f),1.18f);
        Place("A",insects,Ground(7.4f,3.6f,.88f));
        Place("A",petals,Ground(-4.31f,1.15f,4.24f),.76f);
        Place("A",leaves,Ground(3.7f,1.97f,4.64f),.79f);
        Place("A",haze,Ground(-4.86f,7.33f,.52f));
        Place("A",haze,new V(3.44f,.28f,5.61f),.74f);
        Place("A",haze,Ground(10.82f,5.4f,.4f),.69f);

        Place("B",air,new V(13.3f,4.24f,19.43f),1.19f);
        Place("B",air,new V(5.25f,3.78f,17.69f),.85f);
        Place("B",near,new V(10.39f,3.41f,11.38f),.71f);
        Place("B",insects,new V(13.69f,3.39f,20.03f));
        Place("B",insects,new V(17.87f,3.16f,21.72f),.81f);
        Place("B",insects,Ground(3.82f,17.8f,.97f),.93f);
        Place("B",insects,Ground(6.52f,11.17f,.84f),.86f);
        Place("B",petals,new V(14.76f,6.61f,19.98f),1.53f);
        Place("B",petals,new V(1.14f,5.4f,16.73f),.86f);
        Place("B",leaves,new V(10.42f,6.51f,16.46f),.72f);
        Place("B",haze,new V(14.31f,2.41f,19.4f),.76f);
        Place("B",haze,Ground(1.02f,17.52f,.64f),.77f);
        Place("B",haze,new V(5.72f,.29f,13.57f),.8f);
        Place("B",drops,new V(-1.53f,Water+.041f,20.18f));
        Place("B",foam,new V(-1.49f,Water+.026f,19.81f),1,166);
        Place("B",spray,new V(-1.52f,Water+.20f,20.09f));

        Place("C1",air,Ground(20.1f,-2,2.68f),.48f);
        Place("C1",air,new V(31.91f,2.36f,4.19f),.58f);
        Place("C1",insects,Ground(27,-2.01f,.78f),.7f);
        Place("C1",insects,Ground(36.82f,-2.16f,.89f),.79f);
        Place("C1",petals,Ground(24.1f,-1.08f,4.32f),.65f);
        Place("C1",leaves,Ground(38,2.23f,4.73f),.7f);
        Place("C1",haze,Ground(32.4f,9.86f,.53f),.64f);
        Place("C2",air,Ground(54.76f,8.1f,3.63f),.42f);
        Place("C2",insects,Ground(45,-.63f,.76f),.6f);
        Place("C2",leaves,Ground(63,3,4.56f),.53f);
        Place("C2",haze,Ground(47.5f,11.1f,.4f),.57f);
        for(int i=-1;i<=1;i+=2){
            Place("D",air,new V(5.6f+7.67f*i,3.53f,58.1f),.75f);
            Place("D",insects,Ground(5.6f+11.6f*i,54.22f,1.05f),.81f);
            Place("D",insects,Ground(5.6f+7.15f*i,48.43f,.79f));
            Place("D",petals,Ground(5.6f+10.57f*i,58.5f,4.36f),.88f);
            Place("D",haze,Ground(5.6f+8.64f*i,69.46f,.56f),.79f);
        }
        Place("D",air,new V(5.58f,4.3f,62.66f),.44f);

        foreach(var ray in Object.FindObjectsOfType<MeshRenderer>().Where(r=>r.name.StartsWith("Light_Shaft_")).OrderBy(r=>r.name)){
            if(!int.TryParse(ray.name.Substring("Light_Shaft_".Length),out int index)||index%3!=0)continue;
            var point=ray.transform.TransformPoint(new V(0,.23f,0));
            string area=point.z>45?"D":point.x>43?"C2":point.x>20?"C1":point.z>10?"B":"A";
            var direction=ray.transform.eulerAngles;
            Place(area,motes,point,area.StartsWith("C")?.4f:.8f,direction.y,direction.z,direction.x);
        }
        void Current(string area,float x,float z,float endX,float endZ,int variant){
            float angle=Mathf.Atan2(endX-x,endZ-z)*Mathf.Rad2Deg;
            Place(area,glints,new V((x+endX)*.5f,Water+.022f,(z+endZ)*.5f),1,angle);
            Place(area,variant==0?drifting:afloat,new V(x,Water+.025f,z),1,angle);
        }
        Current("A",.79f,-.97f,.19f,-2.94f,0);
        Current("A",3.51f,1.27f,1.77f,-.1f,1);
        Current("A",4.73f,4.13f,4.7f,2.16f,0);
        Current("A",1.55f,6.18f,3.38f,5.14f,1);
        Current("A",-3.6f,10,-1.99f,8.31f,0);
        Current("B",-1.16f,19.04f,-.26f,16.93f,0);
        Current("B",.41f,15.89f,2.43f,14.9f,1);
        Current("B",4.3f,14.05f,6.58f,13.26f,0);
        Current("B",8.53f,12.53f,10.21f,11.3f,1);
        Current("B",9.92f,10.23f,8.22f,9.06f,0);
        Current("B",6.64f,8.48f,4.51f,7.74f,1);
        // Follow actual stones at water level. Offset toward the wet side of each bank.
        void Eddies(string area,string stoneId,V focus,float yaw){
            var stones=zones[area].parent.GetComponentsInChildren<Transform>()
                .Where(t=>t.name.StartsWith(stoneId)).OrderBy(t=>(t.position-focus).sqrMagnitude);
            foreach(var stone in stones){
                if(V.Distance(stone.position,focus)>3.05f)break;
                var r=stone.GetComponentInChildren<MeshRenderer>();
                if(!r||r.bounds.max.y<Water-.02f)continue;
                var pos=stone.position;
                var inward=new V(focus.x-pos.x,0,focus.z-pos.z).normalized;
                pos+=inward*Mathf.Clamp(.74f*Mathf.Min(r.bounds.extents.x,r.bounds.extents.z),.26f,.72f);
                pos.y=Water+.025f;
                if(Ground(pos.x,pos.z,0).y>Water-.04f)continue;
                Place(area,foam,pos,.28f,yaw,eddy:true);
                Place(area,drops,pos,.12f,yaw,eddy:true);
                break;
            }
        }
        Eddies("A","A_StreamBed_",new V(.6f,Water,-1.39f),-163);
        Eddies("A","A_StreamBed_",new V(4.95f,Water,3.35f),179);
        Eddies("B","B_Waterline_",new V(3.8f,Water,14.2f),112);
        Eddies("B","B_Waterline_",new V(9.95f,Water,9.6f),-109);
        AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("AmberFX | "+count.Count+" effect groups, "+count.Values.Sum()+" instances, "+created+" new");
        Preview();
    }

    // For still captures in Edit Mode. Never step unrelated user systems.
    public static void Preview(float seconds=11f){
        if(Application.isPlaying)return;
        foreach(var ps in Object.FindObjectsOfType<PS>()){
            var mat=ps.GetComponent<ParticleSystemRenderer>().sharedMaterial;
            if(!mat||mat.shader.name!="SunDrum/AmberParticle")continue;
            ps.Simulate(seconds,false,true,true);
        }
    }
}
