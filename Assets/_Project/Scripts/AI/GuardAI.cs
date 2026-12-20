// AI-assisted: written with Claude (Anthropic) for Castamere Games, Dec 2026. Reviewed and play-tested in Unity.
// Guard brain: finite state machine on a NavMeshAgent. Sight (cone + raycast) and hearing raise suspicion;
// at full suspicion the guard calls "Who's there?" once (the bluff, judged by the local LLM) or gives chase.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace RobNight
{
    public enum GuardState { Patrol, Investigate, Challenge, Chase, Search, Down }

    [RequireComponent(typeof(NavMeshAgent))]
    public class GuardAI : MonoBehaviour
    {
        public static readonly List<GuardAI> All = new();

        public string GuardName = "Guard";
        public Transform[] Route;
        public float ViewDistance = 14f, ViewAngle = 100f;
        public float WalkSpeed = 1.5f, InvestigateSpeed = 2.3f, ChaseSpeed = 4.4f;
        public float CatchDistance = 1.25f;

        public GuardState State { get; private set; } = GuardState.Patrol;
        public float Suspicion { get; private set; }
        public bool SeesPlayer { get; private set; }
        public bool BluffUsed { get; private set; }
        public bool BodyFound { get; private set; }
        Light flashlight;
        bool sawHide;

        NavMeshAgent agent;
        Animator anim;
        int routeIndex;
        float waitTimer, lostTimer, searchTimer, visionTimer, ignoreUntil, lookYaw, noticeTimer;
        Vector3 lastKnown;
        static readonly int SpeedHash = Animator.StringToHash("Speed");

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            anim = GetComponentInChildren<Animator>();
            // hand torch: a moving pool of light that shows where the guard is looking (and lights you up)
            var fl = new GameObject("Flashlight"); fl.transform.SetParent(transform, false);
            fl.transform.localPosition = new Vector3(0.25f, 1.35f, 0.35f); fl.transform.localRotation = Quaternion.Euler(12f, 0f, 0f);
            flashlight = fl.AddComponent<Light>(); flashlight.type = LightType.Spot; flashlight.color = new Color(1f, 0.93f, 0.8f);
            flashlight.intensity = 6f; flashlight.range = 14f; flashlight.spotAngle = 48f; flashlight.innerSpotAngle = 22f; flashlight.shadows = LightShadows.None;
        }

        void OnEnable() { All.Add(this); Noise.Emitted += OnNoise; }
        void OnDisable() { All.Remove(this); Noise.Emitted -= OnNoise; }

        void Update()
        {
            var gm = GameManager.I;
            if (State == GuardState.Down) return;
            if (anim) anim.SetFloat(SpeedHash, agent.velocity.magnitude, 0.12f, Time.deltaTime);
            if (gm == null || gm.State == GameState.Ended) { agent.isStopped = true; return; }
            agent.isStopped = false;
            bool playing = gm.State == GameState.Playing;

            visionTimer -= Time.deltaTime;
            if (visionTimer <= 0f) { visionTimer = 0.1f; SeesPlayer = playing && CanSeePlayer(out _); if (playing) LookForBodies(gm); }
            if (playing) UpdateSuspicion(gm);

            switch (State)
            {
                case GuardState.Patrol: Patrol(); break;
                case GuardState.Investigate: Investigate(); break;
                case GuardState.Chase: Chase(gm); break;
                case GuardState.Search: Search(); break;
                case GuardState.Challenge: agent.isStopped = true; FacePlayer(); break;
            }
        }

        // ------------------------------------------------------------------ perception
        bool CanSeePlayer(out float distance)
        {
            distance = 0f;
            var p = GameManager.I.Player;
            if (!p || !p.gameObject.activeInHierarchy || p.Hidden) return false;
            var eye = transform.position + Vector3.up * 1.65f;
            var to = p.ChestPosition - eye; distance = to.magnitude;
            // shadows and crouching shrink how far a guard can pick you out; an alarm sharpens everyone
            float range = ViewDistance * GameSettings.SightScale * Mathf.Lerp(0.45f, 1f, LightMeter.Level) * (p.Crouching ? 0.7f : 1f) * (GameManager.I.Alarm ? 1.25f : 1f);
            if (distance > range) return false;
            if (p.Concealed && distance > 1.4f) return false;   // crouched in a bush
            bool close = distance < 1.5f;                       // a guard notices someone brushing past him
            if (!close && Vector3.Angle(transform.forward, to) > ViewAngle * 0.5f) return false;
            return Clear(eye, p.ChestPosition, p) || Clear(eye, p.HeadPosition, p);
        }

        static bool Clear(Vector3 from, Vector3 to, PlayerController p)
        {
            if (!Physics.Linecast(from, to, out var hit, ~0, QueryTriggerInteraction.Ignore)) return true;
            return hit.collider.transform.IsChildOf(p.transform);
        }

        void UpdateSuspicion(GameManager gm)
        {
            if (SeesPlayer && Time.time >= ignoreUntil && !gm.InGrace && Time.time >= gm.RunStartTime + 4f)
            {
                var p = gm.Player;
                float d = Vector3.Distance(transform.position, p.transform.position);
                // close, lit, standing, running = fast; far, dark, crouched = slow (see the How to play page)
                float rate = Mathf.Lerp(1.0f, 0.18f, d / ViewDistance) * LightMeter.Exposure * GameSettings.AwarenessScale
                             * (p.Crouching ? 0.6f : 1f) * (p.Running ? 1.4f : 1f) * (gm.Alarm ? 1.5f : 1f);
                Suspicion = d < 1.3f ? 1f : Mathf.Min(1f, Suspicion + rate * Time.deltaTime);
                lastKnown = p.transform.position;
                if (State == GuardState.Patrol && Suspicion >= 0.3f) BeginInvestigate(lastKnown);
                if (Suspicion >= 1f && (State == GuardState.Patrol || State == GuardState.Investigate || State == GuardState.Search)) Confront();
            }
            else if (State != GuardState.Chase) Suspicion = Mathf.Max(0f, Suspicion - (State == GuardState.Patrol ? 0.2f : 0.12f) * Time.deltaTime);
        }

        void OnNoise(Vector3 at, float radius)
        {
            if (GameManager.I == null || GameManager.I.State != GameState.Playing || GameManager.I.InGrace) return;
            if (State == GuardState.Chase || State == GuardState.Challenge || State == GuardState.Down) return;
            if ((at - transform.position).sqrMagnitude > radius * radius) return;
            Suspicion = Mathf.Max(Suspicion, 0.35f);
            BeginInvestigate(at);
        }

        /// <summary>Alarm from a camera: go and look, faster.</summary>
        public void Alert(Vector3 at)
        {
            if (State == GuardState.Down || GameManager.I.InGrace) return;
            if (State == GuardState.Chase || State == GuardState.Challenge) return;
            Suspicion = Mathf.Max(Suspicion, 0.6f);
            BeginInvestigate(at); agent.speed = InvestigateSpeed * 1.4f;
        }

        // ------------------------------------------------------------------ states
        void Patrol()
        {
            agent.speed = WalkSpeed;
            if (Route == null || Route.Length == 0) return;
            if (!agent.pathPending && agent.remainingDistance < 0.6f)
            {
                waitTimer += Time.deltaTime;
                LookAround(35f);
                if (waitTimer > 2.5f) { waitTimer = 0f; routeIndex = (routeIndex + 1) % Route.Length; agent.SetDestination(Route[routeIndex].position); }
            }
        }

        void BeginInvestigate(Vector3 at)
        {
            bool fresh = State != GuardState.Investigate;
            State = GuardState.Investigate; lastKnown = at; searchTimer = 0f;
            agent.speed = InvestigateSpeed;
            // a fresh noticing first stops and stares for a moment: the thief's window to slip away
            if (fresh) { noticeTimer = 1.4f; agent.ResetPath(); } else agent.SetDestination(at);
            if (fresh && GameManager.I.State == GameState.Playing && Near(14f)) GameManager.I.Say($"{GuardName}: \"Hm? What was that?\"");
        }

        void Investigate()
        {
            if (noticeTimer > 0f)
            {
                noticeTimer -= Time.deltaTime; FaceTowards(lastKnown);
                if (noticeTimer <= 0f) agent.SetDestination(lastKnown);
                return;
            }
            if (agent.pathPending || agent.remainingDistance > 0.8f) return;
            searchTimer += Time.deltaTime; LookAround(70f);
            if (searchTimer > 4f) ReturnToPatrol();
        }

        void Confront()
        {
            var gm = GameManager.I;
            float d = Vector3.Distance(transform.position, gm.Player.transform.position);
            if (!BluffUsed && d < 12f && !gm.Alarm && BluffDirector.I != null)
            {
                State = GuardState.Challenge; agent.ResetPath();
                BluffDirector.I.Open(this);
            }
            else StartChase();
        }

        void StartChase()
        {
            State = GuardState.Chase; lostTimer = 0f; agent.speed = ChaseSpeed;
            if (Near(20f)) GameManager.I.Say($"{GuardName}: \"Stop right there!\"");
        }

        void Chase(GameManager gm)
        {
            var p = gm.Player;
            if (p.Hidden && lostTimer < 0.4f) sawHide = true;          // he watched you climb in
            if (!p.Hidden) sawHide = false;
            if (SeesPlayer || sawHide) { lostTimer = 0f; lastKnown = p.transform.position; }
            else lostTimer += Time.deltaTime;
            agent.speed = ChaseSpeed;
            agent.SetDestination(lostTimer < 1.5f ? p.transform.position : lastKnown);
            if (gm.State == GameState.Playing && Vector3.Distance(transform.position, p.transform.position) < CatchDistance + (sawHide ? 1.2f : 0f) &&
                Mathf.Abs(transform.position.y - p.transform.position.y) < 1.5f) gm.Caught(this);
            if (lostTimer > 7f) { State = GuardState.Search; searchTimer = 0f; agent.speed = InvestigateSpeed; Suspicion = 0.6f; gm.Say($"{GuardName}: \"Where did you go...\""); }
        }

        void Search()
        {
            searchTimer += Time.deltaTime;
            if (!agent.pathPending && agent.remainingDistance < 0.7f)
            {
                var r = lastKnown + Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward * Random.Range(2f, 7f);
                if (NavMesh.SamplePosition(r, out var hit, 2f, NavMesh.AllAreas)) agent.SetDestination(hit.position);
            }
            if (searchTimer > 14f) ReturnToPatrol();
        }

        void ReturnToPatrol()
        {
            State = GuardState.Patrol; waitTimer = 0f; agent.speed = WalkSpeed;
            if (Route != null && Route.Length > 0)
            {
                routeIndex = NearestRoutePoint();
                agent.SetDestination(Route[routeIndex].position);
            }
        }

        // ------------------------------------------------------------------ silenced pistol
        public void TakeDown()
        {
            if (State == GuardState.Down) return;
            State = GuardState.Down; Suspicion = 0f; SeesPlayer = false;
            agent.ResetPath(); agent.enabled = false;
            if (anim) anim.enabled = false;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            if (flashlight) flashlight.intensity = 2f;
            // fall backwards onto the floor
            var body = transform;
            PrimeTween.Tween.Rotation(body, body.rotation * Quaternion.Euler(-88f, 0f, 0f), 0.45f, PrimeTween.Ease.InQuad);
            PrimeTween.Tween.PositionY(body, body.position.y + 0.12f, 0.45f, PrimeTween.Ease.InQuad);
            GameManager.I.GuardsDown++;
            GameManager.I.Say($"{GuardName} is down.");
            StealthHUD.Tip("body", "BODIES ARE FOUND", "If another guard sees him lying there, every guard is alerted. Shoot only when you must.");
        }

        void LookForBodies(GameManager gm)
        {
            var eye = transform.position + Vector3.up * 1.65f;
            foreach (var other in All)
            {
                if (other == this || other.State != GuardState.Down || other.BodyFound) continue;
                var to = other.transform.position + Vector3.up * 0.3f - eye;
                if (to.magnitude > 12f || Vector3.Angle(transform.forward, to) > ViewAngle * 0.5f) continue;
                if (Physics.Linecast(eye, other.transform.position + Vector3.up * 0.3f, out var hit, ~0, QueryTriggerInteraction.Ignore) &&
                    !hit.collider.transform.IsChildOf(other.transform)) continue;
                other.BodyFound = true;
                gm.Say($"{GuardName}: \"{other.GuardName} is down! Lock the house!\"");
                gm.RaiseAlarm(other.transform.position);
            }
        }

        // ------------------------------------------------------------------ bluff outcome (called by BluffDirector)
        public void ResolveBluff(BluffVerdict verdict)
        {
            BluffUsed = true;
            switch (verdict)
            {
                case BluffVerdict.Believe:
                case BluffVerdict.Suspicious:
                    // talked his way out: every guard and camera leaves the thief alone for 15 s, so he can slip away
                    ignoreUntil = Time.time + 15f; GameManager.I.GraceUntil = Time.time + 15f;
                    foreach (var g in All) if (g && g.State != GuardState.Down && g.State != GuardState.Challenge) g.CalmDown();
                    CalmDown(); GameManager.I.BluffsWon++; break;
                default:
                    GameManager.I.BluffsLost++; StartChase(); break;
            }
        }

        void CalmDown() { Suspicion = 0f; agent.speed = WalkSpeed; ReturnToPatrol(); }

        // ------------------------------------------------------------------ helpers
        bool Near(float d) { var p = GameManager.I.Player; return p && p.gameObject.activeInHierarchy && Vector3.Distance(p.transform.position, transform.position) < d; }

        int NearestRoutePoint()
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < Route.Length; i++) { float d = (Route[i].position - transform.position).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
            return best;
        }

        void LookAround(float amplitude)
        {
            lookYaw += Time.deltaTime * 40f;
            transform.Rotate(0f, Mathf.Sin(lookYaw * Mathf.Deg2Rad * 2f) * amplitude * Time.deltaTime * 0.8f, 0f);
        }

        void FaceTowards(Vector3 at)
        {
            var d = at - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 240f * Time.deltaTime);
        }

        void FacePlayer()
        {
            var p = GameManager.I.Player; if (!p) return;
            var d = p.transform.position - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(d);
        }

        public void Begin()
        {
            if (Route != null && Route.Length > 0)
            {
                routeIndex = Random.Range(0, Route.Length);
                agent.Warp(Route[routeIndex].position);
                agent.SetDestination(Route[(routeIndex + 1) % Route.Length].position);
            }
        }

        void Start() => Begin();
    }
}
