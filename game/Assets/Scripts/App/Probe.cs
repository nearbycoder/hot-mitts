#if UNITY_EDITOR || ROBOT
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HotMitts
{
    /// <summary>Finds out what a graphics chip does with the picture. Test builds only: page.game.SendMessage('Hot Mitts', 'Tune', 'layers').</summary>
    public class Probe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Add() => App.Me.gameObject.AddComponent<Probe>();
        public void Tune(string what)
        {
            var w = what.Split(' '); var cam = Camera.main; var v = App.Me.V; var data = cam.GetUniversalAdditionalCameraData(); bool on = w.Length < 2 || w[1] != "0";
            switch (w[0])
            {
                case "post": v.Look.Post(on); data.renderPostProcessing = on; break;
                case "hdr": cam.allowHDR = on; break;
                case "msaa": cam.allowMSAA = on; break;
                case "scale": ((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline).renderScale = float.Parse(w[1]); break;
                case "shadows": v.Look.Sun.shadows = on ? LightShadows.Soft : LightShadows.None; break;
                case "quality": QualitySettings.SetQualityLevel(int.Parse(w[1]), true); break;
                case "mask": cam.cullingMask = int.Parse(w[1]); break;
                case "play": App.Me.Begin(Mode.Cosy, true); break;
                case "info": Debug.Log($"[probe] {SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceVersion} instancing {SystemInfo.supportsInstancing} rp {GraphicsSettings.currentRenderPipeline.name} level {QualitySettings.GetQualityLevel()} cam {cam.transform.position} {cam.clearFlags} mask {cam.cullingMask} far {cam.farClipPlane} target {cam.targetTexture} enabled {cam.enabled} size {cam.pixelRect} post {data.renderPostProcessing} sky {RenderSettings.skybox} {(RenderSettings.skybox ? RenderSettings.skybox.shader.isSupported : false)}"); foreach (var s in Resources.LoadAll<Shader>("Shaders")) Debug.Log($"[probe] shader {s.name} supported {s.isSupported} passes {s.passCount}"); break;
                case "layers":
                    int mask = cam.cullingMask; var flags = cam.clearFlags; Debug.Log("[probe] all " + Read(cam)); cam.cullingMask = 0; Debug.Log("[probe] sky " + Read(cam)); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.2f, .4f, .6f); Debug.Log("[probe] clear " + Read(cam));
                    for (int i = 0; i < 32; i++) { if ((mask & 1 << i) == 0 || LayerMask.LayerToName(i) == "" && i < 8) continue; cam.cullingMask = 1 << i; Debug.Log($"[probe] layer {i} {LayerMask.LayerToName(i)} " + Read(cam)); } cam.cullingMask = mask; cam.clearFlags = flags; break;
            }
        }
        static string Read(Camera cam)
        {
            var rt = new RenderTexture(160, 90, 24, RenderTextureFormat.ARGBHalf); var req = new UniversalRenderPipeline.SingleCameraRequest { destination = rt }; RenderPipeline.SubmitRenderRequest(cam, req);
            var t = new Texture2D(160, 90, TextureFormat.RGBAHalf, false); RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, 160, 90), 0, 0); RenderTexture.active = null; int bad = 0, black = 0; Vector3 sum = default; foreach (var c in t.GetPixels()) { if (float.IsNaN(c.r + c.g + c.b) || float.IsInfinity(c.r + c.g + c.b)) { bad++; continue; } if (c.r + c.g + c.b < .001f) black++; sum += new Vector3(c.r, c.g, c.b); }
            Destroy(rt); Destroy(t); return $"broken {bad} black {black} mean {sum / Mathf.Max(1, 14400 - bad):0.000}";
        }
    }
}
#endif
