using System;
using System.Linq;
using UnityEngine;

[ExecuteAlways,DisallowMultipleComponent]
public sealed class AmberEnvironment : MonoBehaviour {
    public bool environmentAnimationEnabled=true;
    [Range(0,2)] public float windStrength=1;
    [Range(0,3)] public float glowFlowerIntensity=1;
    [Range(0,3)] public float waterSparkleIntensity=1;
    [Range(0,2)] public float fogIntensity=1;
    [Range(.001f,.05f)] public float baseFogDensity=.018f;
    [Header("Particle multipliers   /   Play Mode")]
    [Range(0,3)] public float ambientParticleDensity=1;
    [Range(0,3)] public float fireflyDensity=1;
    [Range(0,3)] public float groundMistDensity=1;
    [Range(20,150)] public float particleDistance=58;
    public TriForge.TFFWFoliageController foliage;
    public Transform[] effectsByArea;
    struct Emitter {
        public ParticleSystem system;
        public float baseRate;
        public int group;
        public bool culled, paused;
    }
    [NonSerialized] Emitter[] emitters;
    Camera observer;
    void OnEnable(){
        Apply();
        if(Application.IsPlaying(gameObject)) ReadEmitters();
    }
    void ReadEmitters(){
        if(effectsByArea==null)return;
        emitters=effectsByArea.Where(t=>t).SelectMany(t=>t.GetComponentsInChildren<ParticleSystem>(true)).Distinct().Select(p=>new Emitter{
            system=p, baseRate=p.emission.rateOverTimeMultiplier, group=p.name.Contains("Firefl")?1:p.name.Contains("Mist")||p.name.Contains("Fog")?2:0
        }).ToArray();
        observer=Camera.main;
    }
    public void Apply(){
        float motion=environmentAnimationEnabled?1:0;
        Shader.SetGlobalFloat("_SDMotion",motion);
        Shader.SetGlobalFloat("_SDGlow",glowFlowerIntensity);
        Shader.SetGlobalFloat("_SDBreeze",windStrength);
        Shader.SetGlobalFloat("_SDSparkle",waterSparkleIntensity);
        float density=baseFogDensity*fogIntensity;
        if(!Mathf.Approximately(RenderSettings.fogDensity,density))RenderSettings.fogDensity=density;
        if(foliage){
            foliage.WindStrength=.215f*windStrength*motion;
            foliage.GrassWindStrength=.31f*windStrength*motion;
            foliage.EnableGrassWind=foliage.GrassWindStrength>0;
        }
    }
    void Update(){
        Apply();
        if(!Application.IsPlaying(gameObject)||emitters==null)return;
        if(!observer)observer=Camera.main;
        Vector3 eye=observer?observer.transform.position:Vector3.zero;
        for(int i=0;i<emitters.Length;i++){
            ref var e=ref emitters[i];
            var ps=e.system;
            if(!ps||!ps.gameObject.activeInHierarchy)continue;
            float density=e.group==1?fireflyDensity:e.group==2?groundMistDensity:ambientParticleDensity;
            bool off=density<=0|| (observer&&(eye-ps.transform.position).sqrMagnitude>particleDistance*particleDistance);
            if(off){
                if(!e.culled||ps.isPlaying)ps.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
                e.culled=true;continue;
            }
            var emission=ps.emission;
            float rate=e.baseRate*density;
            if(!Mathf.Approximately(rate,emission.rateOverTimeMultiplier))emission.rateOverTimeMultiplier=rate;
            if(environmentAnimationEnabled){
                if(e.culled||e.paused)ps.Play(false);
                e.culled=e.paused=false;
            } else if(ps.isPlaying){ps.Pause(false);e.paused=true;}
        }
    }
    void OnDisable(){
        if(emitters==null)return;
        foreach(var e in emitters)if(e.system&&e.system.gameObject.activeInHierarchy){
            var em=e.system.emission;em.rateOverTimeMultiplier=e.baseRate;
            if(e.paused||e.culled)e.system.Play(false);
        }
        emitters=null;
    }
}
