using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Experimental.Rendering;

namespace SunStory
{
    [DisallowMultipleComponent]
    public sealed class Monsoon : MonoBehaviour
    {
        public Camera lens;
        public Transform waveCenter, goddess, drum;
        public Shader weatherShader;
        [ColorUsage(false,true)] public Color orange = new Color(1.25f,.53f,.09f);
        [Min(.05f)] public float edgeWidth = .79f;
        [Min(5)] public float radius = 39;
        [Range(0,1)] public float grayscale = 1, wetness = .91f;
        [Range(0,1.5f)] public float rain = .95f;
        [Range(0,12000)] public int dropCount = 5800;

        public float Progress { get; private set; }
        public void Set(float t) => Progress=Mathf.Clamp01(t);
        StormPass pass;
        MythArt art;
        Material fx;
        readonly List<(Renderer renderer,int count)> subjects=new List<(Renderer,int)>();

        void OnEnable()
        {
            art=GetComponent<MythArt>();
            fx=CoreUtils.CreateEngineMaterial(weatherShader);
            subjects.Clear();
            foreach(var root in new[]{goddess,drum})
                foreach(var r in root.GetComponentsInChildren<Renderer>(true))
                    if(r is MeshRenderer || r is SkinnedMeshRenderer)
                        subjects.Add((r,r.sharedMaterials.Length));
            pass=new StormPass(this);
            lens.GetUniversalAdditionalCameraData().requiresDepthTexture=true;
            RenderPipelineManager.beginCameraRendering+=Render;
        }
        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering-=Render;
            pass?.Release();
            CoreUtils.Destroy(fx);
        }
        void Render(ScriptableRenderContext ctx,Camera cam)
        {
            if(cam!=lens || Progress<=0)return;
            Vector3 p=waveCenter.position;
            fx.SetVector("_OriginRadius",new Vector4(p.x,p.y,p.z,Progress*radius));
            fx.SetColor("_WaveTint",orange.linear);
            float damping=Mathf.SmoothStep(0,1,Progress*2.1f);
            fx.SetVector("_Weather",new Vector4(edgeWidth,grayscale,rain*damping,wetness*damping));
            fx.SetFloat("_Flood",Mathf.SmoothStep(0,1,Mathf.InverseLerp(.83f,1,Progress)));
            cam.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pass);
        }

        // Compose after the existing colour grade so it cannot re-tint the grayscale.
        sealed class StormPass : ScriptableRenderPass
        {
            readonly Monsoon owner;
            RTHandle subjectMask, scratch;
            public StormPass(Monsoon scene)
            {
                owner=scene;
                renderPassEvent=RenderPassEvent.AfterRenderingPostProcessing;
                ConfigureInput(ScriptableRenderPassInput.Depth);
            }
            public override void OnCameraSetup(CommandBuffer cmd,ref RenderingData data)
            {
                var d=data.cameraData.cameraTargetDescriptor;
                d.depthBufferBits=0;
                d.msaaSamples=1;
                d.bindMS=false;
                RenderingUtils.ReAllocateIfNeeded(ref scratch,d,FilterMode.Bilinear,name:"Story color");
                d.graphicsFormat=GraphicsFormat.R8_UNorm;
                RenderingUtils.ReAllocateIfNeeded(ref subjectMask,d,FilterMode.Point,name:"Visible goddess and drum");
            }
            public override void Execute(ScriptableRenderContext context,ref RenderingData data)
            {
                var target=data.cameraData.renderer.cameraColorTargetHandle;
                var cmd=CommandBufferPool.Get("Sun Drum / Myth");
                CoreUtils.SetRenderTarget(cmd,subjectMask,ClearFlag.Color,Color.black);
                foreach(var pair in owner.subjects)
                {
                    var r=pair.renderer;
                    if(!r || !r.enabled || !r.gameObject.activeInHierarchy)continue;
                    for(int i=0;i<pair.count;i++)cmd.DrawRenderer(r,owner.fx,i,0);
                }
                cmd.SetGlobalTexture("_KeepColor",subjectMask.nameID);
                Blitter.BlitCameraTexture(cmd,target,scratch,owner.fx,1);
                Blitter.BlitCameraTexture(cmd,scratch,target);
                if(owner.rain>0 && owner.dropCount>0)
                    cmd.DrawProcedural(Matrix4x4.identity,owner.fx,2,MeshTopology.Triangles,owner.dropCount*6);
                owner.art.Draw(cmd);
                context.ExecuteCommandBuffer(cmd);
                CommandBufferPool.Release(cmd);
            }
            public void Release(){subjectMask?.Release();scratch?.Release();}
        }
    }
}
