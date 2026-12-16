using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HotMitts
{
    /// <summary>The camera: follows Coalby on a soft arm, shakes, and can be borrowed by scenes.</summary>
    public class Eye : MonoBehaviour
    {
        public Camera Cam; public float Yaw, Pitch = 18, Want = 7.4f, Arm = 7.4f, Side = 1.3f, Shake = 1; public Transform T; float trauma, kick, fov = 58, roll, beside; Vector3 at, vel; Vector3 jolt; public float FovAdd; public bool Less; float idle;
        // a scene can take over: it gives a place and a point to look at
        public bool Borrowed; public Vector3 SceneAt, SceneLook; public float SceneFov = 45; float blend; Vector3 fromAt; Quaternion fromTurn;

        public void Build()
        {
            var go = new GameObject("eye"); go.transform.SetParent(transform, false); T = go.transform; Cam = go.AddComponent<Camera>(); go.tag = "MainCamera"; Cam.nearClipPlane = .12f; Cam.farClipPlane = 900; Cam.fieldOfView = fov; Cam.allowHDR = true; Cam.clearFlags = CameraClearFlags.Skybox; go.AddComponent<AudioListener>(); var d = go.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.None; d.requiresColorOption = CameraOverrideOption.Off; d.requiresDepthOption = CameraOverrideOption.Off;
        }

        public Vector3 Ahead => Quaternion.Euler(0, Yaw, 0) * Vector3.forward; public Vector3 Right => Quaternion.Euler(0, Yaw, 0) * Vector3.right; public Vector3 Forward => Quaternion.Euler(Pitch, Yaw, 0) * Vector3.forward;
        public void Jolt(float amount, Vector3 dir = default) { trauma = Mathf.Min(1, trauma + amount); jolt += dir * amount; }
        public void Punch(float amount) => kick = Mathf.Max(kick, amount);
        public void Snap(Vector3 target, float yaw, float pitch = 10) { Yaw = yaw; Pitch = pitch; at = target; Arm = Want; vel = Vector3.zero; blend = 0; Borrowed = false; Place(0); }

        /// <summary>Straight to the picture of a scene, without gliding there.</summary>
        public void Cut(Vector3 at, Vector3 look, float wide) { Borrowed = true; blend = 1; SceneAt = at; SceneLook = look; SceneFov = fov = wide; }

        public void Tick(Vector3 target, Vector3 speed, bool ground, float dt)
        {
            Yaw += Controls.Turn.x * 1.0f; Pitch = Mathf.Clamp(Pitch - Controls.Turn.y * .85f, -38, 74); idle = Controls.Turn.sqrMagnitude > .001f ? 0 : idle + dt;
            // without touching the view it drifts behind Coalby
            if (idle > 1.1f && Controls.Now != Controls.Kind.Keys && speed.Flat().sqrMagnitude > 9) { float want = Mathf.Atan2(speed.x, speed.z) * Mathf.Rad2Deg, off = Mathf.DeltaAngle(Yaw, want); if (Mathf.Abs(off) < 140) Yaw += off * dt * .9f * Mathf.Clamp01(idle - 1.1f); }
            var lead = Vector3.ClampMagnitude(speed.Flat() * .055f, .7f); at = new Vector3(Mathf.Lerp(at.x, target.x + lead.x, Ease.Towards(14, dt)), Mathf.Lerp(at.y, target.y, Ease.Towards(ground ? 9 : 13, dt)), Mathf.Lerp(at.z, target.z + lead.z, Ease.Towards(14, dt)));
            if ((at - target).sqrMagnitude > 100) at = target; Place(dt);
        }

        void Place(float dt)
        {
            float t = Time.unscaledTime; trauma = Mathf.Max(0, trauma - dt * 1.7f); kick = Mathf.Lerp(kick, 0, Ease.Towards(9, dt)); jolt = Vector3.Lerp(jolt, Vector3.zero, Ease.Towards(13, dt)); float s = trauma * trauma * Shake * (Less ? .25f : 1);
            var turn = Quaternion.Euler(Pitch, Yaw, 0); var back = turn * Vector3.back; float far = Want * (1 + Mathf.Max(0, Pitch - 30) * .006f);
            // only land, houses and trees push the camera in: ice is seen through
            if (Physics.SphereCast(at, .28f, back, out var hit, far, 1 << On.Ground | 1 << On.Props, QueryTriggerInteraction.Ignore)) far = Mathf.Max(1.1f, hit.distance); Arm = far < Arm ? Mathf.Lerp(Arm, far, Ease.Towards(30, dt)) : Mathf.Lerp(Arm, far, Ease.Towards(3.2f, dt)); if (dt == 0) Arm = far;
            // and the step to the right must not end in a wall
            float step = Side * Mathf.Min(1, Cam.aspect / 1.5f) * Mathf.Clamp01(Arm / 5); if (Physics.SphereCast(at + back * Arm, .2f, turn * Vector3.right, out hit, step, 1 << On.Ground | 1 << On.Props, QueryTriggerInteraction.Ignore)) step = hit.distance; beside = step < beside ? Mathf.Lerp(beside, step, Ease.Towards(30, dt)) : Mathf.Lerp(beside, step, Ease.Towards(3.2f, dt)); if (dt == 0) beside = step;
            var p = at + back * Arm + turn * Vector3.right * beside; float g = Ground.At(p.x, p.z) + .45f; if (p.y < g) p.y = g;
            var shake = new Vector3(Mathf.PerlinNoise(t * 27, 1) - .5f, Mathf.PerlinNoise(t * 29, 5) - .5f, 0) * 2 * s; var q = turn * Quaternion.Euler(shake.y * 3.4f, shake.x * 3.4f, (Mathf.PerlinNoise(t * 23, 9) - .5f) * 5 * s + roll); p += turn * shake * .22f + jolt * .35f * Shake;
            if (Borrowed) { if (blend == 0) { fromAt = T.position; fromTurn = T.rotation; } blend = Mathf.Min(1, blend + dt * 1.25f); var look = Quaternion.LookRotation(SceneLook - SceneAt); float k = Ease.InOut(blend); p = Vector3.Lerp(fromAt, SceneAt, k) + shake * .2f; q = Quaternion.Slerp(fromTurn, look, k) * Quaternion.Euler(shake.y * 2, shake.x * 2, 0); fov = Mathf.Lerp(fov, SceneFov, Ease.Towards(4, dt)); }
            else if (blend > 0) { blend = Mathf.Max(0, blend - dt * 1.7f); float k = Ease.InOut(blend); p = Vector3.Lerp(p, SceneAt, k); q = Quaternion.Slerp(q, Quaternion.LookRotation(SceneLook - SceneAt), k); fov = Mathf.Lerp(fov, 58, Ease.Towards(4, dt)); }
            else fov = Mathf.Lerp(fov, 58 + (Less ? 0 : FovAdd), Ease.Towards(5, dt));
            T.SetPositionAndRotation(p, q); Cam.fieldOfView = Mathf.Clamp(fov - kick * (Less ? 0 : 1), 20, 100) * (Cam.aspect < 1.2f ? 1.2f : 1);
        }
    }
}
