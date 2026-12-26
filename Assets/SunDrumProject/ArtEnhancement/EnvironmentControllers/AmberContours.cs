using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// A scene-local pass. No changes to the project's URP Renderer asset.
[ExecuteAlways, DisallowMultipleComponent]
public sealed class AmberContours : MonoBehaviour {
    public Material linework;
    sealed class Ink : ScriptableRenderPass {
        public Material material;
        public Ink() {
            renderPassEvent=RenderPassEvent.BeforeRenderingTransparents;
            ConfigureInput(ScriptableRenderPassInput.Depth);
        }
        public override void Execute(ScriptableRenderContext context,ref RenderingData data){
            if(!material)return;
            var cmd=CommandBufferPool.Get("Sun Drum • warm contour");
            CoreUtils.DrawFullScreen(cmd,material);
            context.ExecuteCommandBuffer(cmd);
            CommandBufferPool.Release(cmd);
        }
    }
    Ink pass;
    void OnEnable(){pass=new Ink();RenderPipelineManager.beginCameraRendering+=ForCamera;}
    void OnDisable(){RenderPipelineManager.beginCameraRendering-=ForCamera;pass=null;}
    void ForCamera(ScriptableRenderContext context, Camera cam) {
        if(!linework||!cam||pass==null||!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset))return;
        if(cam.cameraType!=CameraType.Game && cam.cameraType!=CameraType.SceneView)return;
        if(cam.orthographic)return;
        if(!cam.TryGetComponent<UniversalAdditionalCameraData>(out var data)||data.renderType==CameraRenderType.Overlay)return;
        pass.material=linework;
        data.scriptableRenderer.EnqueuePass(pass);
    }
}
