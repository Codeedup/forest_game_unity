using UnityEngine;

namespace Underfoot
{
    // The stones start in the channel, behind the bank rails. Each has its own arc and a
    // permanent socket in the crown of the falls. Gravity never drives these rigidbodies.
    public class UnderfootRiver : MonoBehaviour
    {
        public enum State { Lodged, Moving, Resting }

        [System.Serializable]
        public class Stone
        {
            public string title;
            public Rigidbody body;
            public Transform focus;
            public Renderer rune, corona;
            public Vector3 bed, socket;
            [System.NonSerialized] public State state;

            public Vector3 Arc(float progress)
            {
                float t = Mathf.SmoothStep(0, 1, progress);
                float lift = Mathf.Sin(t * Mathf.PI);
                return Vector3.Lerp(bed, socket, t) + Vector3.up * (.29f * lift);
            }
        }

        public UnderfootDemo demo;
        public Stone[] stones;
        public Renderer water;
        public Renderer[] blooms;
        public ParticleSystem[] ripples;
        public ParticleSystem sparks, swarm;
        public Light[] lamps;
        public Renderer crown;
        public Light wisp;
        public UnderfootHomeGlow home;
        public LineRenderer thread;
        public Transform hand;
        public int Moving { get; private set; } = -1;
        public int Focus { get; private set; } = -1;
        public int Awakenings { get; private set; }
        public float Flow { get; private set; }
        public bool Obstructed { get; private set; }
        public int Freed
        {
            get
            {
                int count = 0;
                foreach (var stone in stones) if (stone.state == State.Resting) count++;
                return count;
            }
        }
        public bool Restored => Freed == stones.Length;
        public bool Awakening => Restored && response < 5;
        public const float Reach = 1.52f;
        public const float Duration = 1.65f;
        static float SpellLight(int count) => 1.25f + .45f * count;
        static float RuneLight(int count) => .52f + .15f * count;
        MaterialPropertyBlock paint;
        static readonly Color gold = new Color(1.43f, .85f, .28f);
        float time, response;
        int landed = -1;
        int previousFocus = -2;
        bool reduced;
        float[] delays;
        Color[] colours;

        void Start()
        {
            paint = new MaterialPropertyBlock();
            delays = new float[blooms.Length];
            colours = new Color[blooms.Length];
            for (int i = 0; i < blooms.Length; i++)
            {
                Vector3 p = demo.cave.InverseTransformPoint(blooms[i].bounds.center);
                delays[i] = Mathf.Clamp((.68f - p.x) * .95f, 0, 2.35f) + .4f + p.y * .55f;
                Material mat = blooms[i].sharedMaterial;
                colours[i] = mat.HasProperty("_EmissionColor") ? mat.GetColor("_EmissionColor") : mat.color;
            }
            ResetRiver();
        }

        // Distance decides among similarly aligned stones. Looking along the channel lets
        // players call a farther stone first, with no need to click an exact point.
        public int Select(Vector3 forward, bool includeBehind = false)
        {
            if (Moving >= 0 || !demo.InCave || demo.settings.Paused) return -1;
            // Pitch is intentionally irrelevant. A horizontal keyboard turn reaches all three.
            forward = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            float best = float.NegativeInfinity;
            int index = -1;
            Vector3 eye = demo.player.transform.position + Vector3.up * (demo.player.Height * .8f);
            for (int i = 0; i < stones.Length; i++)
            {
                if (stones[i].state != State.Lodged) continue;
                Vector3 d = demo.cave.TransformPoint(stones[i].bed) - eye;
                if (d.magnitude > Reach) continue;
                float alignment = Vector3.Dot(Vector3.ProjectOnPlane(d, Vector3.up).normalized, forward);
                if (!includeBehind && alignment < .48f) continue;
                float score = alignment - .014f * d.magnitude;
                if (score > best) { best = score; index = i; }
            }
            return index;
        }

        public bool Cast()
        {
            int index = Select(demo.player.orbit.transform.forward);
            if (index < 0) return false;
            Moving = index;
            var stone = stones[index];
            stone.state = State.Moving;
            time = 0;
            SetFocus(-1);
            thread.enabled = true;
            demo.soundscape.Cast(Freed);
            if (!demo.settings.ReducedEffects)
            {
                sparks.transform.position = stone.body.position;
                sparks.Emit(16);
            }
            return true;
        }

        void SetFocus(int index)
        {
            Focus = index;
            if (previousFocus == index) return;
            previousFocus = index;
            for (int i = 0; i < stones.Length; i++)
            {
                var s = stones[i];
                bool active = s.state == State.Moving || index == i;
                s.focus.gameObject.SetActive(active);
                paint.Clear();
                paint.SetColor("_EmissionColor", s.state == State.Resting ? new Color(.34f, 1.55f, 1.4f) :
                    gold * (active ? 1.08f : .46f));
                s.rune.SetPropertyBlock(paint);
            }
        }

        void FixedUpdate()
        {
            if (Moving < 0 || demo.settings.Paused) return;
            var s = stones[Moving];
            float next = Mathf.Min(Duration, time + Time.fixedDeltaTime);
            Vector3 point = demo.cave.TransformPoint(s.Arc(next / Duration));
            // Check the player's entire vertical capsule, including growth or jumping during a lift.
            var player = demo.player;
            var feet = player.transform.position;
            float radius = player.Controller.radius;
            feet.y = Mathf.Clamp(point.y, feet.y + radius, feet.y + player.Height - radius);
            Obstructed = Vector3.Distance(point, feet) < radius + (Moving == 1 ? .32f : .26f);
            if (Obstructed) return;
            s.body.MovePosition(point);
            time = next;
            if (time < Duration) return;

            s.state = State.Resting;
            landed = Moving;
            response = 0;
            Moving = -1;
            thread.enabled = false;
            demo.player.CastPose = 0;
            previousFocus = -2;
            if (!demo.settings.ReducedEffects)
            {
                sparks.transform.position = point;
                sparks.Emit(22);
            }
            demo.soundscape.Settle(Freed);
            if (Restored)
            {
                Awakenings++;
                demo.soundscape.Sing();
                if (!demo.settings.ReducedEffects) swarm.Emit(65);
            }
            Illuminate();
        }

        void Update()
        {
            if (demo.settings.Paused) return;
            SetFocus(Select(demo.player.orbit.transform.forward));
            if (Focus >= 0)
            {
                float pulse = demo.settings.ReducedEffects ? 0 : Mathf.Sin(Time.time * 3) * .05f;
                stones[Focus].focus.localScale = Vector3.one * (1 + pulse);
            }
            if (Moving >= 0)
            {
                float t = time / Duration;
                demo.player.CastPose = Mathf.Clamp01(Mathf.Sin(t * Mathf.PI) * 3);
                var s = stones[Moving];
                // The first half is a thread from the hand, the remainder traces the destination.
                for (int i = 0; i <= 24; i++)
                {
                    float f = i / 12f;
                    Vector3 p = f <= 1 ? Vector3.Lerp(hand.position, s.body.position, f) + Vector3.up * (.066f * Mathf.Sin(Mathf.PI * f))
                        : demo.cave.TransformPoint(s.Arc(Mathf.Lerp(t, 1, f - 1)));
                    thread.SetPosition(i, p);
                }
            }
            bool changed = reduced != demo.settings.ReducedEffects;
            if (landed >= 0 && response < (Restored ? 5 : 1.25f))
            {
                response += Time.deltaTime;
                Illuminate();
            }
            else if (changed) Illuminate();
            else if (Moving >= 0) CastLight();
        }

        void Rosette(Renderer halo, float light, float open)
        {
            halo.enabled = light > .001f;
            if (!halo.enabled) return;
            paint.Clear();
            paint.SetFloat("_Radiance", light);
            paint.SetFloat("_Unfurl", open);
            halo.SetPropertyBlock(paint);
        }

        // One warm point light travels with the spell. It never illuminates
        // outside the hall and comes to rest once the wave has passed.
        void CastLight()
        {
            var stone = stones[Moving];
            float lift = Mathf.SmoothStep(0, 1, time / Duration);
            Rosette(stone.corona, reduced ? 0 : Mathf.Lerp(.22f, RuneLight(Freed), lift), lift);
            wisp.enabled = !reduced;
            wisp.intensity = reduced ? 0 : lift * SpellLight(Freed);
            wisp.transform.position = stone.body.position - Vector3.up * .2f;
        }

        void Illuminate()
        {
            reduced = demo.settings.ReducedEffects;
            int count = Freed;
            bool final = Restored;
            float dawn = final ? response : 0;
            float rise = Mathf.SmoothStep(0, 1, response / (reduced ? .65f : .26f));
            float stage = landed < 0 ? 0 : count - 1 + rise;
            float arrival = reduced || landed < 0 ? 0 : 1 - rise;
            // The first answers leave the chamber brighter after their notes
            // decay. The last chord sustains until the water reaches the bridge.
            float swell = reduced ? 0 : rise * Mathf.SmoothStep(1, 0, (response - .28f) / (final ? 2.58f : .94f));
            Flow = Mathf.SmoothStep(0, 1, dawn / 2.8f);
            float front = Mathf.Lerp(.68f, -1.9f, Flow);
            for (int i = 0; i < stones.Length; i++)
            {
                if (i == Moving) continue;
                bool resting = stones[i].state == State.Resting;
                float afterglow = (reduced ? .09f : .19f) * stage;
                float burst = (i == landed || final) ? swell * (.55f + .66f * count) : 0;
                if (i == landed) burst += arrival * RuneLight(count - 1);
                Rosette(stones[i].corona, resting ? afterglow + burst : 0, 1);
            }
            Rosette(crown, stage * (reduced ? .029f : .055f) + swell * (final ? 1.12f : .18f * count),
                final ? Mathf.SmoothStep(.32f, 1, dawn / .82f) : .16f * stage);
            if (Moving >= 0) CastLight();
            else
            {
                float pulse = arrival * SpellLight(count - 1) + swell * (final ? 3.6f : 1.45f + count * .7f);
                wisp.enabled = pulse > .01f;
                wisp.intensity = pulse;
                if (wisp.enabled)
                {
                    var start = stones[landed].socket - Vector3.up * .2f;
                    var stream = new Vector3(front, .32f, .2f + .25f * Mathf.Sin(1.3f * front));
                    wisp.transform.position = demo.cave.TransformPoint(Vector3.Lerp(start, stream, Mathf.SmoothStep(0, 1, dawn / .65f)));
                }
            }
            paint.Clear();
            paint.SetFloat("_Front", front);
            paint.SetFloat("_Seep", count / 3f);
            paint.SetFloat("_Sparkle", reduced ? 0 : 1);
            paint.SetFloat("_Surge", final ? swell : swell * .12f * count);
            water.SetPropertyBlock(paint);
            foreach (var ps in ripples)
            {
                bool active = !reduced && demo.cave.InverseTransformPoint(ps.transform.position).x > front;
                if (ps.gameObject.activeSelf != active) ps.gameObject.SetActive(active);
            }
            for (int i = 0; i < blooms.Length; i++)
            {
                float amount = Mathf.SmoothStep(0, 1, (dawn - delays[i]) / .75f);
                float intensity = Mathf.Lerp(.095f + stage * .066f, reduced ? .65f : 1, amount)
                    + swell * (final ? .44f : .06f * count);
                paint.Clear();
                if (blooms[i].sharedMaterial.HasProperty("_EmissionColor")) paint.SetColor("_EmissionColor", colours[i] * intensity);
                else paint.SetColor("_Color", colours[i] * intensity);
                blooms[i].SetPropertyBlock(paint);
            }
            lamps[0].intensity = .36f + stage * .15f + Flow * .90f + (final ? swell * 2.1f : 0);
            lamps[1].intensity = .78f + stage * .29f + Flow * .32f + swell * .82f * count;
            home.Welcome = Mathf.SmoothStep(0, 1, (dawn - 2) / 2);
            if (reduced) { sparks.Clear(); swarm.Clear(); }
        }

        public void ResetRiver()
        {
            foreach (var s in stones)
            {
                s.state = State.Lodged;
                s.body.position = demo.cave.TransformPoint(s.bed);
                s.focus.localScale = Vector3.one;
            }
            previousFocus = -2;
            SetFocus(-1);
            landed = Moving = -1; Obstructed = false;
            response = time = 0;
            Awakenings = 0;
            demo.player.CastPose = 0;
            thread.enabled = false;
            sparks.Clear(); swarm.Clear();
            foreach (var ps in ripples) ps.Clear();
            Illuminate();
        }
    }
}
