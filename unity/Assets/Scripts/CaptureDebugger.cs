// CaptureDebugger.cs — temporary diagnostic; remove after root cause confirmed.
// Add to the same GameObject as PerceptionCamera. Logs:
//   1. Active render pipeline type (is HDRP running?)
//   2. Screen dimensions (non-zero required for PerceptionCamera captures)
//   3. Count of RenderPipelineManager.endCameraRendering callbacks (fires if
//      a camera is actually rendered by SRP)
// All output goes to Player.log in AppData/LocalLow/<company>/<product>/.

using UnityEngine;
using UnityEngine.Rendering;

namespace FireDT
{
    public class CaptureDebugger : MonoBehaviour
    {
        int _endCameraCount;

        void Awake()
        {
            RenderPipelineManager.endCameraRendering += OnEndCamera;
            var pipe = RenderPipelineManager.currentPipeline;
            var defRP = UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline;
            Debug.Log($"[CaptureDebugger] Awake  pipeline={pipe?.GetType().Name ?? "null"}  " +
                      $"defaultRP={defRP?.name ?? "null"}  defRP_type={defRP?.GetType().Name ?? "null"}  " +
                      $"Screen={Screen.width}x{Screen.height}");
        }

        void OnDestroy()
        {
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
        }

        void OnEndCamera(ScriptableRenderContext ctx, Camera cam)
        {
            _endCameraCount++;
            if (_endCameraCount == 1)
                Debug.Log($"[CaptureDebugger] First endCameraRendering: cam={cam.name}  " +
                          $"pipeline={RenderPipelineManager.currentPipeline?.GetType().Name ?? "null"}");
        }

        void Update()
        {
            // Log once per 50 frames so we can see progression.
            if (Time.frameCount % 50 == 1)
                Debug.Log($"[CaptureDebugger] frame={Time.frameCount}  " +
                          $"endCameraCallbacks={_endCameraCount}  " +
                          $"Screen={Screen.width}x{Screen.height}  " +
                          $"pipeline={RenderPipelineManager.currentPipeline?.GetType().Name ?? "null"}");
        }
    }
}
