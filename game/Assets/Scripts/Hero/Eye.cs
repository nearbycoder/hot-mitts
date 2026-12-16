using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HotMitts
{
    /// <summary>
    /// The camera: follows Coalby on a soft arm, shakes, and can be borrowed by scenes. Only land and real walls push it (On.Props); it looks through ice, posts and machines,
    /// which dissolve around Coalby (Shown and Lens in Mitts.hlsl). On land it slides instead of coming nearer, over ice it climbs as far as that helps, and the view tilts so that Coalby stays in the picture.
    /// </summary>
    public class Eye : MonoBehaviour
    {
        public Camera Cam; public float Yaw, Pitch = 18, Want = 7.4f, Arm = 7.4f, Side = 1.3f, Shake = 1; public Transform T; float trauma, kick, fov = 58, roll; Vector3 at, vel; Vector3 jolt; public float FovAdd; public bool Less; float idle;
        // what the surroundings do to the view: tilted down by so many degrees, lifted over ice, the same for a fall, and how tight it is (0 free, 1 a wall right behind him)
        float tilt, lift, liftV, fall, tight; const int Walls = 1 << On.Props; const float Head = 1.5f, Over = 1.9f, Nearest = 3.9f;
        // a scene can take over: it gives a place and a point to look at
        public bool Borrowed; public Vector3 SceneAt, SceneLook; public float SceneFov = 45; float blend; Vector3 fromAt; Quaternion fromTurn;

        public void Build()
        {
            var go = new GameObject("eye"); go.transform.SetParent(transform, false); T = go.transform; Cam = go.AddComponent<Camera>(); go.tag = "MainCamera"; Cam.nearClipPlane = .12f; Cam.farClipPlane = 900; Cam.fieldOfView = fov; Cam.allowHDR = true; Cam.clearFlags = CameraClearFlags.Skybox; go.AddComponent<AudioListener>(); var d = go.AddComponent<UniversalAdditionalCameraData>(); d.renderPostProcessing = true; d.antialiasing = AntialiasingMode.None; d.requiresColorOption = CameraOverrideOption.Off; d.requiresDepthOption = CameraOverrideOption.Off;
        }

        public Vector3 Ahead => Quaternion.Euler(0, Yaw, 0) * Vector3.forward; public Vector3 Right => Quaternion.Euler(0, Yaw, 0) * Vector3.right; public Vector3 Forward => Quaternion.Euler(Pitch, Yaw, 0) * Vector3.forward;
        public void Jolt(float amount, Vector3 dir = default) { trauma = Mathf.Min(1, trauma + amount); jolt += dir * amount; }
        public void Punch(float amount) => kick = Mathf.Max(kick, amount);
        public void Snap(Vector3 target, float yaw, float pitch = 10) { Yaw = yaw; Pitch = pitch; at = target; fall = 0; vel = Vector3.zero; blend = 0; Borrowed = false; Place(0); }

        /// <summary>Straight to the picture of a scene, without gliding there.</summary>
        public void Cut(Vector3 at, Vector3 look, float wide) { Borrowed = true; blend = 1; SceneAt = at; SceneLook = look; SceneFov = fov = wide; }

        public void Tick(Vector3 target, Vector3 speed, bool ground, float dt)
        {
            Yaw += Controls.Turn.x * 1.0f; Pitch = Mathf.Clamp(Pitch - Controls.Turn.y * .85f, -38, 74); idle = Controls.Turn.sqrMagnitude > .001f ? 0 : idle + dt;
            // without touching the view it drifts behind Coalby
            if (idle > 1.1f && Controls.Now != Controls.Kind.Keys && speed.Flat().sqrMagnitude > 9) { float want = Mathf.Atan2(speed.x, speed.z) * Mathf.Rad2Deg, off = Mathf.DeltaAngle(Yaw, want); if (Mathf.Abs(off) < 140) Yaw += off * dt * .9f * Mathf.Clamp01(idle - 1.1f); }
            // the faster he falls, the closer it keeps and the further it runs ahead of him, and from high up it looks down to where he will land
            float down = ground ? 0 : Mathf.Clamp01((-speed.y - 5) / 12), high = ground || speed.y > 1 ? 0 : Physics.Raycast(target, Vector3.down, out var floor, 60, On.Solid, QueryTriggerInteraction.Ignore) ? floor.distance - Over : 60;
            fall = Mathf.Lerp(fall, Ease.Smooth(4, 11, high) * (Less ? 6 : 12), Ease.Towards(high > 4 ? 2.2f : 4, dt)); float y = target.y + Mathf.Max(-1.5f, speed.y * .06f) * down;
            var lead = Vector3.ClampMagnitude(speed.Flat() * .055f, .7f); at = new Vector3(Mathf.Lerp(at.x, target.x + lead.x, Ease.Towards(14, dt)), Mathf.Lerp(at.y, y, Ease.Towards(ground ? 9 : Mathf.Lerp(13, 22, down), dt)), Mathf.Lerp(at.z, target.z + lead.z, Ease.Towards(14, dt)));
            if ((at - target).sqrMagnitude > 100) at = target; Place(dt);
        }

        /// <summary>The land, with water on it.</summary>
        static float Land(Vector3 p) => Mathf.Max(Ground.At(p.x, p.z), p.XZ().sqrMagnitude < 14400 ? Plan.WaterY : -99);
        /// <summary>The end of the arm: not in the earth, and no hill between it and Coalby. Looking up it may come close to the ground, looking down it keeps off it.</summary>
        Vector3 End(Quaternion turn, float far, float wide, out float free)
        {
            var p = at + turn * new Vector3(wide * Mathf.Clamp01(far / 5), 0, -far); free = p.y; float off = Mathf.Clamp01((turn * Vector3.back).y * 4), chest = at.y - .95f, y = Land(p) + .5f + .9f * off; for (float k = .4f; k < .8f; k += .3f) y = Mathf.Max(y, Mathf.Min(p.y + 3, chest + (Land(Vector3.Lerp(at, p, k)) + .35f + .45f * off - chest) / k)); p.y = Mathf.Max(p.y, y); return p;
        }
        /// <summary>How far it has to climb to look over the ice it would be in. In a tunnel it stays where it is, and deep inside a big heap climbing does not help: there it looks through.</summary>
        float Climb(Vector3 p)
        {
            var ice = Valley.Now ? Valley.Now.Ice : null; if (!ice) return 0; float into = 0; foreach (int i in ice.Near(p, 3.4f)) into = Mathf.Max(into, 1.2f - ice.Gap(i, p) * 2); if (into <= 0) return 0; float top = -99; for (int i = 0; i < 5; i++) { float x = i == 1 ? .8f : i == 2 ? -.8f : 0, z = i == 3 ? .8f : i == 4 ? -.8f : 0, t = ice.Top(p.x + x, p.z + z); if (i == 0 || t < p.y + 5) top = Mathf.Max(top, t); } if (top < Land(p) + .3f) return 0;
            float need = top + .7f - p.y; return (need <= 0 ? 0 : need < 5 ? need : Mathf.Max(0, 5 - (need - 5) * 1.5f)) * Mathf.Min(1, into);
        }

        void Place(float dt)
        {
            float t = Time.unscaledTime; trauma = Mathf.Max(0, trauma - dt * 1.7f); kick = Mathf.Lerp(kick, 0, Ease.Towards(9, dt)); jolt = Vector3.Lerp(jolt, Vector3.zero, Ease.Towards(13, dt)); float s = trauma * trauma * Shake * (Less ? .25f : 1);
            float Near(float was, float to, float speed) => dt == 0 ? to : Mathf.Lerp(was, to, Ease.Towards(speed, dt));
            float steep = Mathf.Min(80, Pitch + fall * .4f), far = Want * (1 + Mathf.Max(0, steep - 30) * .006f), wide = Side * Mathf.Min(1, Cam.aspect / 1.5f); var turn = Quaternion.Euler(steep, Yaw, 0); var p = End(turn, far, wide, out float free);
            // looking up it slides towards him along the ground, as far as it takes to keep his head in the picture
            float up = -steep - Mathf.Lerp(11, 19, (-steep - 15) / 23), head = at.y - Over + Head; if (up > 0 && p.y > free) { for (int i = 0; i < 2; i++) { float near = Mathf.Max(.01f, head - p.y) / Mathf.Tan(up * Mathf.Deg2Rad) / Mathf.Cos(steep * Mathf.Deg2Rad); if (near < far || i > 0) p = End(turn, Mathf.Clamp(near, Nearest, far), wide, out _); } }
            float climb = Climb(p); lift = dt == 0 ? climb : Mathf.SmoothDamp(lift, climb, ref liftV, climb > lift ? .42f : .75f, 99, dt); if (dt == 0) liftV = 0; p.y += lift;
            // a wall behind him: it stays in front of it, and it feels to both sides so that it already comes nearer before the wall is there. The tighter it gets the more it looks over his shoulder
            var way = p - at; float len = way.magnitude, room = len, soon = len; way /= len; if (Physics.SphereCast(at, .3f, way, out var hit, len, Walls, QueryTriggerInteraction.Ignore)) room = Mathf.Max(.8f, hit.distance); for (int i = -1; i < 2; i += 2) if (Physics.SphereCast(at, .3f, Quaternion.Euler(0, 11 * i, 0) * way, out hit, len, Walls, QueryTriggerInteraction.Ignore)) soon = Mathf.Min(soon, hit.distance + .8f);
            Arm = Mathf.Min(Near(Arm, Mathf.Min(room, soon), soon < Arm ? 7 : 3.2f), room); p = at + way * Arm; p.y = Mathf.Max(p.y, Land(p) + .4f); tight = Mathf.Clamp01(1.12f - Arm / 3);
            if (tight > 0) { var over = turn * new Vector3(.5f * tight, .85f * tight, 0); float n = over.magnitude; p += over * (Physics.SphereCast(p, .25f, over / n, out hit, n, Walls, QueryTriggerInteraction.Ignore) ? hit.distance / n : 1); }
            // whatever moved it up: tilt, so that he does not sink out of the picture
            float below = Mathf.Atan2(p.y - head, (p - at).Flat().magnitude) * Mathf.Rad2Deg - steep, most = Mathf.Lerp(9, 20, -steep / 15); tilt = Near(tilt, Mathf.Max(0, below - most) * (1 - tight) + 8 * tight, 9);
            turn = Quaternion.Euler(Mathf.Min(86, steep + tilt + fall * .6f), Yaw, 0);
            var shake = new Vector3(Mathf.PerlinNoise(t * 27, 1) - .5f, Mathf.PerlinNoise(t * 29, 5) - .5f, 0) * 2 * s; var q = turn * Quaternion.Euler(shake.y * 3.4f, shake.x * 3.4f, (Mathf.PerlinNoise(t * 23, 9) - .5f) * 5 * s + roll); p += turn * shake * .22f + jolt * .35f * Shake;
            if (Borrowed) { if (blend == 0) { fromAt = T.position; fromTurn = T.rotation; } blend = Mathf.Min(1, blend + dt * 1.25f); var look = Quaternion.LookRotation(SceneLook - SceneAt); float k = Ease.InOut(blend); p = Vector3.Lerp(fromAt, SceneAt, k) + shake * .2f; q = Quaternion.Slerp(fromTurn, look, k) * Quaternion.Euler(shake.y * 2, shake.x * 2, 0); fov = Mathf.Lerp(fov, SceneFov, Ease.Towards(4, dt)); }
            else if (blend > 0) { blend = Mathf.Max(0, blend - dt * 1.7f); float k = Ease.InOut(blend); p = Vector3.Lerp(p, SceneAt, k); q = Quaternion.Slerp(q, Quaternion.LookRotation(SceneLook - SceneAt), k); fov = Mathf.Lerp(fov, 58, Ease.Towards(4, dt)); }
            else fov = Near(fov, 58 + (Less ? 0 : FovAdd) + 10 * tight, 5);
            T.SetPositionAndRotation(p, q); Cam.fieldOfView = Mathf.Clamp(fov - kick * (Less ? 0 : 1), 20, 100) * (Cam.aspect < 1.2f ? 1.2f : 1);
        }
    }
}
