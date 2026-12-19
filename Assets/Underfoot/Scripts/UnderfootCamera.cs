using UnityEngine;
using UnityEngine.EventSystems;

namespace Underfoot
{
    [RequireComponent(typeof(Camera))]
    public class UnderfootCamera : MonoBehaviour
    {
        public UnderfootPlayer player;
        public float yaw, pitch = 14;
        public UnderfootSettings settings;
        public float distanceInHeights = 2.65f;
        public bool ControlsEnabled { get; set; } = true;
        Camera view;
        bool dragging, followSpell;
        int lastStone = -1;
        float framing, spellPitch, spellYaw, linger, reveal;
        Vector3 castAt;
        readonly RaycastHit[] hits = new RaycastHit[32];

        void Awake() { view = GetComponent<Camera>(); }
        void Start() { ResetView(); }
        void LateUpdate()
        {
            bool looking = ControlsEnabled && !settings.HeightFocused && !settings.Paused;
            if (!looking || Input.GetMouseButtonUp(1)) dragging = false;
            if (looking && Input.GetMouseButtonDown(1))
                dragging = !(EventSystem.current && EventSystem.current.IsPointerOverGameObject());
            if (looking)
            {
                var arrows = new Vector2(
                    (Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0),
                    (Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.DownArrow) ? 1 : 0));
                var turn = Vector2.ClampMagnitude(arrows, 1) * (90 * Time.deltaTime);
                if (dragging && Input.GetMouseButton(1))
                    turn += new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 3;
                Turn(turn);
            }
            UpdateSpellView();
            Frame();
        }

        // Briefly open up the composition to include both the riverbed and the crown.
        // A manual turn or walking away gives the camera back immediately.
        void UpdateSpellView()
        {
            if (settings.Paused) return;
            var demo = settings.demo;
            var river = demo.river;
            if (river.Moving >= 0 && river.Moving != lastStone)
            {
                castAt = player.transform.position;
                Vector3 aim = demo.cave.TransformPoint(.88f, .46f, .36f) - castAt;
                spellYaw = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
                spellPitch = -15;
                reveal = .5f;
                followSpell = !settings.ReducedMotion && !dragging && player.Height < .4f;
            }
            lastStone = river.Moving;
            if (river.Awakening) reveal -= Time.deltaTime;
            if (river.Awakening && followSpell && reveal <= 0)
            {
                // Return the view downstream with the wave. The player always owns manual input.
                Vector3 stream = demo.cave.TransformPoint(-.24f,.15f,.24f) - player.transform.position;
                float angle = Mathf.Atan2(stream.x, stream.z) * Mathf.Rad2Deg;
                spellYaw = Mathf.MoveTowardsAngle(spellYaw, angle, Time.deltaTime * 32);
                spellPitch = Mathf.MoveTowards(spellPitch, 6, Time.deltaTime * 13);
            }
            if (lastStone >= 0) linger = .32f;
            else linger -= Time.deltaTime;
            if (settings.ReducedMotion || (castAt-player.transform.position).sqrMagnitude > .013f ||
                player.Height > .4f || (linger <= 0 && !river.Awakening)) followSpell = false;
            framing = Mathf.MoveTowards(framing, followSpell ? 1 : 0, Time.deltaTime / .63f);
        }

        public void Turn(Vector2 degrees)
        {
            if (settings.HeightFocused || settings.Paused) return;
            if (degrees.sqrMagnitude > .00001f && framing > 0)
            {
                yaw = Mathf.LerpAngle(yaw, spellYaw, Mathf.SmoothStep(0, 1, framing));
                pitch = Mathf.Lerp(pitch, spellPitch, Mathf.SmoothStep(0, 1, framing));
                followSpell = false;
                framing = 0;
            }
            degrees *= settings.Sensitivity * (settings.ReducedMotion ? .65f : 1);
            yaw += degrees.x;
            pitch = Mathf.Clamp(pitch + degrees.y * (settings.InvertY ? 1 : -1), -22, 67);
        }

        public void ResetView() { yaw = 0; pitch = 14; dragging = followSpell = false; lastStone = -1; framing = linger = 0; Frame(); }
        public void Frame()
        {
            if (!view) view = GetComponent<Camera>();
            if (settings && settings.demo.fireside && settings.demo.fireside.Frame(view)) return;
            float h = player.Height;
            float miniature = 1 - Mathf.InverseLerp(.10f, .35f, h);
            Vector3 target = player.transform.position + Vector3.up * (h * Mathf.Lerp(.64f, 1.08f, miniature));
            float weight = Mathf.SmoothStep(0, 1, framing);
            target.y += weight * Mathf.Min(.057f, h * .32f);
            view.fieldOfView = 55 + weight * 10;
            Quaternion rotation = Quaternion.Euler(Mathf.Lerp(pitch, spellPitch, weight), Mathf.LerpAngle(yaw, spellYaw, weight), 0);
            // Offset the tall camera so the hood leaves the hollow visible. Fade the offset
            // out before the oak doorway, where the shoulder needs all the available space.
            float shoulder = Mathf.SmoothStep(0, .96f, Mathf.InverseLerp(.45f, 1.7f, h));
            Vector3 back = rotation * (Vector3.back + Vector3.right * (shoulder / distanceInHeights)).normalized;
            float distance = h * (distanceInHeights + .35f * miniature);
            float radius = h * .06f;
            int count = Physics.SphereCastNonAlloc(target, radius, back, hits, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!hits[i].transform.IsChildOf(player.transform)) distance = Mathf.Min(distance, Mathf.Max(h * .23f, hits[i].distance - radius));
            transform.SetPositionAndRotation(target + back * distance, rotation);
            view.nearClipPlane = Mathf.Max(.001f, h * .012f);
            view.farClipPlane = 60;
        }
    }
}
