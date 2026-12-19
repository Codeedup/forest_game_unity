using UnityEngine;

namespace Underfoot
{
    // A moth flies just ahead on the closest section of the trail. The same path leads
    // back around the guardian root to the front of Pip's house.
    public class UnderfootGuide : MonoBehaviour
    {
        public UnderfootDemo demo;
        public Vector3[] trail;
        public Transform moth, left, right;
        public string Bearing { get; private set; } = "";
        float idle;
        Vector3 last;

        public void ResetGuide()
        {
            last = demo.player.transform.position;
            idle = 0;
            Bearing = "";
            moth.gameObject.SetActive(false);
        }

        static Vector3 Flat(Vector3 vector) { vector.y = 0; return vector; }

        Vector3 Destination(Vector3 p, bool returning)
        {
            Vector3 local = demo.cave.InverseTransformPoint(p);
            if (demo.InCave || (local.z < -1.45f && local.z > -2.22f && Mathf.Abs(local.x) < .27f))
            {
                float centre = .2f + .25f * Mathf.Sin(1.3f * local.x);
                bool farBank = local.z > centre && Mathf.Abs(local.x) > .065f;
                Vector3 at = new Vector3(0, .14f, -.48f);
                if (farBank) at = new Vector3(0, .14f, .9f);
                else if (returning && local.z <= -.31f)
                    at = new Vector3(0, 0, local.z > -1.31f ? -1.4f : -2.32f);
                else if (!returning && local.z <= -.31f && local.z > -.66f && local.x > -.18f)
                {
                    foreach (var stone in demo.river.stones)
                        if (stone.state == UnderfootRiver.State.Lodged && (local - stone.bed).magnitude < UnderfootRiver.Reach)
                        { at = stone.bed; break; }
                }
                return demo.cave.TransformPoint(at);
            }
            if (returning && Mathf.Abs(p.x) < .36f && p.z > -.51f)
                return new Vector3(0, 0, p.z > .86f ? 1.44f : .97f);
            if (p.z < -.85f && p.x < 1 && !returning)
                return demo.player.Height > .19f && !demo.hollow.Visited ? demo.hollow.transform.position : trail[0];
            int segment = 0;
            float best = float.MaxValue, amount = 0;
            for (int i = 0; i < trail.Length - 1; i++)
            {
                Vector3 d = Flat(trail[i+1] - trail[i]);
                float t = Mathf.Clamp01(Vector3.Dot(Flat(p - trail[i]), d) / d.sqrMagnitude);
                float distance = Flat(p - trail[i] - t*d).sqrMagnitude;
                if (distance >= best) continue;
                best = distance; segment = i; amount = t;
            }
            // Pip stands before the first segment. Aim for the fork until the walker
            // reaches it, so the moth never shortcuts across the fallen leaf.
            if (!returning && segment == 0 && amount == 0 && best > .1f * .1f) return trail[0];
            if (returning && segment == 0 && (amount < .1f || p.x < .32f)) return new Vector3(0,0,.38f);
            int target = returning ? segment - (amount < .12f ? 1 : 0) : segment + (amount > .88f ? 2 : 1);
            return trail[Mathf.Clamp(target, 0, trail.Length - 1)];
        }

        void Update()
        {
            if (demo.settings.Paused) return;
            var player = demo.player;
            Vector3 p = player.transform.position;
            if (Flat(p-last).sqrMagnitude > .003f) { idle = 0; last = p; }
            idle += Time.deltaTime;
            bool invitation = !demo.river.Restored && !string.IsNullOrEmpty(demo.gnome.Dialogue);
            bool show = invitation || demo.settings.StrongGuidance || idle > 5 ||
                (demo.river.Restored && !demo.river.Awakening);
            show &= !demo.Finished && !demo.hollow.Shrinking && !demo.river.Awakening &&
                demo.river.Moving < 0 && demo.river.Focus < 0;
            Bearing = "";
            if (!show) { moth.gameObject.SetActive(false); return; }
            Vector3 target = Destination(p, demo.river.Restored);
            Vector3 d = Flat(target - p);
            float angle = Vector3.SignedAngle(Flat(player.orbit.transform.forward), d, Vector3.up);
            Bearing = Mathf.Abs(angle) > 142 ? "Turn around" : angle > 26 ? "Turn right" : angle < -26 ? "Turn left" : "Go ahead";
            // The trail starts behind visitors facing Pip. Keep the moth on the
            // turn side of the screen until its true direction comes into view.
            const float turnLimit = 60;
            if (invitation && Mathf.Abs(angle) > turnLimit)
                d = Quaternion.AngleAxis(Mathf.Clamp(angle, -turnLimit, turnLimit) - angle, Vector3.up) * d;
            moth.gameObject.SetActive(invitation || Mathf.Abs(angle) <= 105);
            float size = Mathf.Clamp(player.Height, .1f, .58f);
            float t = demo.settings.ReducedMotion ? 0 : Time.time;
            Vector3 at = p + Vector3.ClampMagnitude(d, size * 2.2f);
            at.y = Mathf.Max(p.y, target.y) + size * (.87f + .11f * Mathf.Sin(t * 2.5f));
            moth.position = at;
            moth.localScale = Vector3.one * size;
            moth.rotation = player.orbit.transform.rotation;
            float flutter = 29 + 17 * Mathf.Sin(8*t);
            left.localRotation = Quaternion.Euler(0, 0, -flutter);
            right.localRotation = Quaternion.Euler(0, 0, flutter);
        }
    }
}
