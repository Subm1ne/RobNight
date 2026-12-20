// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// All game audio in one place: footsteps by floor material (player and guards), night ambience outside, ticking
// clocks, a three-layer music bed (calm / suspicious / chase) with a heartbeat, the alarm, stingers and one-shots.
// It watches game state rather than being called, so gameplay scripts stay free of audio code.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RobNight
{
    public class AudioDirector : MonoBehaviour
    {
        public static AudioDirector I { get; private set; }

        [Header("Footsteps")] public AudioClip[] StepWood, StepStone, StepCarpet, StepGrass;
        [Header("Beds")] public AudioClip NightOutside, ClockTick, MusicCalm, MusicTension, MusicChase, MusicMenu, Heartbeat, AlarmLoop;
        [Header("One-shots")] public AudioClip Pistol, Lockpick1, Lockpick2, DoorOpen, GlassBreak, Pickup, BodyFall, Cabinet, Climb, UiClick, StingSpotted, StingNotice;
        [Range(0, 1)] public float Master = 1f;

        AudioSource sfx, outside, calm, tension, chase, menu, heart, alarm;
        readonly Dictionary<GuardAI, (GuardState state, float step, AudioSource src)> guards = new();
        PlayerController player;
        int lastStolen; bool lastHidden; Vector3 lastPos; float pickTimer;
        readonly Dictionary<LockedDoor, bool> doors = new();

        void Awake()
        {
            I = this;
            sfx = Src("SFX", null, false, 1f);
            outside = Src("Outside", NightOutside, true, 0f); calm = Src("Calm", MusicCalm, true, 0f); tension = Src("Tension", MusicTension, true, 0f);
            chase = Src("Chase", MusicChase, true, 0f); menu = Src("Menu", MusicMenu, true, 0f); heart = Src("Heart", Heartbeat, true, 0f); alarm = Src("Alarm", AlarmLoop, true, 0f);
            PlayerController.Step += OnStep;
            RobNight.Pistol.Fired += OnFired; RobNight.Pistol.Reloading += OnReload;
        }

        void OnFired() => Play(Pistol, 0.8f);
        void OnReload() { Play(Lockpick1, 0.9f, 0.1f); PrimeTween.Tween.Delay(0.75f, () => { if (this) Play(Lockpick2, 1f, 0.05f); }); }
        void OnDestroy() { PlayerController.Step -= OnStep; RobNight.Pistol.Fired -= OnFired; RobNight.Pistol.Reloading -= OnReload; if (I == this) I = null; }

        void Start()
        {
            player = GameManager.I ? GameManager.I.Player : null;
            foreach (var d in FindObjectsByType<LockedDoor>(FindObjectsSortMode.None)) doors[d] = d.IsOpen;
            foreach (var b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)) b.onClick.AddListener(() => Play(UiClick, 0.5f));
            // ticking grandfather clocks
            if (ClockTick)
                foreach (var t in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                    if (t.name.StartsWith("vintage_grandfather_clock_01") && t.parent && t.parent.name == "PH_Props")
                    { var s = Src("Clock", ClockTick, true, 0.55f, t); s.spatialBlend = 1f; s.minDistance = 1f; s.maxDistance = 9f; s.Play(); }
            foreach (var s in new[] { outside, calm, tension, chase, menu, heart, alarm }) if (s.clip) s.Play();
        }

        AudioSource Src(string n, AudioClip c, bool loop, float vol, Transform parent = null)
        {
            var go = new GameObject("Audio_" + n); go.transform.SetParent(parent ? parent : transform, false);
            var s = go.AddComponent<AudioSource>(); s.clip = c; s.loop = loop; s.volume = vol; s.playOnAwake = false; s.spatialBlend = 0f;
            s.rolloffMode = AudioRolloffMode.Linear; s.dopplerLevel = 0f; s.ignoreListenerPause = n == "Menu";
            return s;
        }

        public void Play(AudioClip c, float vol = 1f, float pitchJitter = 0.04f)
        {
            if (!c) return; sfx.pitch = 1f + Random.Range(-pitchJitter, pitchJitter); sfx.PlayOneShot(c, vol * Master);
        }

        public void PlayAt(AudioClip c, Vector3 at, float vol)
        {
            if (!c) return;
            var go = new GameObject("OneShot"); go.transform.position = at;
            var s = go.AddComponent<AudioSource>(); s.clip = c; s.volume = vol * Master; s.spatialBlend = 1f; s.rolloffMode = AudioRolloffMode.Linear;
            s.minDistance = 2f; s.maxDistance = 22f; s.Play(); Destroy(go, c.length + 0.1f);
        }

        AudioClip[] Surface(Vector3 at, out float vol)
        {
            vol = 1f;
            if (!Physics.Raycast(at + Vector3.up * 0.3f, Vector3.down, out var hit, 1.5f, ~0, QueryTriggerInteraction.Ignore)) return StepStone;
            var r = hit.collider.GetComponent<Renderer>(); string m = "";
            if (r && r.sharedMaterials.Length > 0)
            {
                // pick the sub-mesh under the foot when the collider is the mesh itself
                var mc = hit.collider as MeshCollider; int sub = 0;
                if (mc && mc.sharedMesh && hit.triangleIndex >= 0) sub = SubMesh(mc.sharedMesh, hit.triangleIndex);
                var mat = r.sharedMaterials[Mathf.Clamp(sub, 0, r.sharedMaterials.Length - 1)]; m = mat ? mat.name : "";
            }
            if (m.Contains("Carpet") || m.Contains("Velvet")) { vol = 0.7f; return StepCarpet; }
            if (m.Contains("Grass") || m.Contains("Gravel") || m.Contains("Hedge")) return StepGrass;
            if (m.Contains("Parquet") || m.Contains("Herringbone") || m.Contains("Wood")) return StepWood;
            return StepStone;
        }

        static int SubMesh(Mesh mesh, int tri)
        {
            int start = 0;
            for (int i = 0; i < mesh.subMeshCount; i++) { int n = mesh.GetSubMesh(i).indexCount / 3; if (tri < start + n) return i; start += n; }
            return 0;
        }

        void OnStep(float intensity)
        {
            if (!player) return;
            var set = Surface(player.transform.position, out var v);
            if (set != null && set.Length > 0) Play(set[Random.Range(0, set.Length)], intensity * 0.55f * v, 0.08f);
        }

        void Update()
        {
            var gm = GameManager.I; if (!gm) return;
            float dt = Time.unscaledDeltaTime;
            bool inMenu = gm.State == GameState.Menu, ended = gm.State == GameState.Ended;

            // threat level from the guards
            float sus = 0f; bool chasing = false;
            foreach (var g in GuardAI.All)
            {
                if (g.State == GuardState.Down) continue;
                sus = Mathf.Max(sus, g.Suspicion); chasing |= g.State == GuardState.Chase || g.State == GuardState.Challenge;
            }
            bool danger = chasing || gm.Alarm;

            Fade(menu, inMenu ? 0.55f : 0f, dt, 0.6f);
            Fade(calm, !inMenu && !ended && !danger ? 0.28f : 0f, dt, 0.4f);
            Fade(tension, !inMenu && !ended && !danger && sus > 0.25f ? 0.45f : 0f, dt, 0.8f);
            Fade(chase, !inMenu && !ended && danger ? 0.6f : 0f, dt, 1.5f);
            Fade(alarm, gm.Alarm && !ended ? 0.35f : 0f, dt, 2f);
            Fade(heart, !inMenu && !ended ? Mathf.InverseLerp(0.3f, 1f, chasing ? 1f : sus) * 0.8f : 0f, dt, 1.5f);
            bool indoors = player && Physics.Raycast(player.transform.position + Vector3.up * 1.8f, Vector3.up, 8f, ~0, QueryTriggerInteraction.Ignore);
            Fade(outside, inMenu ? 0.35f : ended ? 0f : indoors ? 0.08f : 0.45f, dt, 0.7f);
            AudioListener.pause = gm.State == GameState.Paused;

            if (gm.State != GameState.Playing && gm.State != GameState.Bluff) return;

            // guards: their own footsteps, stingers when they turn on you, a thud when they drop
            foreach (var g in GuardAI.All)
            {
                if (!guards.TryGetValue(g, out var e))
                {
                    var s = Src("GuardSteps", null, false, 1f, g.transform); s.spatialBlend = 1f; s.minDistance = 1.5f; s.maxDistance = 20f;
                    e = (g.State, 0f, s);
                }
                if (g.State != e.state)
                {
                    if ((g.State == GuardState.Chase || g.State == GuardState.Challenge) && e.state != GuardState.Chase && e.state != GuardState.Challenge) Play(StingSpotted, 0.7f, 0f);
                    else if (g.State == GuardState.Investigate && e.state == GuardState.Patrol) Play(StingNotice, 0.35f, 0f);
                    if (g.State == GuardState.Down) PlayAt(BodyFall, g.transform.position, 1f);
                    e.state = g.State;
                }
                var agent = g.GetComponent<UnityEngine.AI.NavMeshAgent>();
                float sp = agent && agent.enabled ? agent.velocity.magnitude : 0f;
                e.step -= Time.deltaTime;
                if (sp > 0.4f && e.step <= 0f)
                {
                    e.step = sp > 3f ? 0.33f : 0.55f;
                    var set = Surface(g.transform.position, out var v);
                    if (set != null && set.Length > 0) { e.src.pitch = Random.Range(0.85f, 0.95f); e.src.PlayOneShot(set[Random.Range(0, set.Length)], (sp > 3f ? 0.9f : 0.6f) * v * Master); }
                }
                guards[g] = e;
            }

            // loot, doors, hiding, climbing
            if (gm.Stolen != lastStolen) { lastStolen = gm.Stolen; Play(GlassBreak, 0.55f); Play(Pickup, 0.8f); }
            foreach (var d in new List<LockedDoor>(doors.Keys)) if (d.IsOpen && !doors[d]) { doors[d] = true; PlayAt(DoorOpen, d.transform.position, 1f); }
            if (player)
            {
                if (player.Hidden != lastHidden) { lastHidden = player.Hidden; Play(Cabinet, 0.6f); }
                if ((player.transform.position - lastPos).sqrMagnitude > 4f && lastPos != Vector3.zero && !player.Hidden && !lastHidden) Play(Climb, 0.6f);
                lastPos = player.transform.position;
                var it = player.GetComponent<PlayerInteractor>();
                pickTimer -= Time.deltaTime;
                if (it && it.Current is LockedDoor && it.Progress > 0.02f && pickTimer <= 0f) { pickTimer = 0.55f; Play(Random.value < 0.5f ? Lockpick1 : Lockpick2, 0.6f, 0.1f); }
            }
        }

        static void Fade(AudioSource s, float target, float dt, float speed) { if (s && s.clip) s.volume = Mathf.MoveTowards(s.volume, target * (I ? I.Master : 1f), dt * speed); }
    }
}
