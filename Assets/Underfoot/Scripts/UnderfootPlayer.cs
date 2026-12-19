using UnityEngine;
using UnityEngine.EventSystems;

namespace Underfoot
{
    [RequireComponent(typeof(CharacterController))]
    public class UnderfootPlayer : MonoBehaviour
    {
        public float minHeight = .08f;
        public float maxHeight = 1.7f;
        public Transform body;
        public Transform leftFoot, rightFoot, leftArm, rightArm;
        public UnderfootCamera orbit;
        public float Height { get; private set; } = 1.7f;
        public bool GrowthBlocked { get; private set; }
        public bool ControlsEnabled { get; set; } = true;
        public float CastPose { get; set; }
        public float WalkingSpeed => .222f * Mathf.Pow(Height / minHeight, .69f);
        public CharacterController Controller => GetComponent<CharacterController>();
        readonly Collider[] overlaps = new Collider[64];
        float fallSpeed, gait, groundGrace, jumpGravity, landing;
        public bool Airborne => jumpGravity > 0;
        public bool Seated { get; set; }
        Vector3 startPosition;
        Quaternion startRotation;

        void Awake()
        {
            startPosition = transform.position;
            startRotation = body.rotation;
            ApplyHeight(maxHeight);
        }

        void Update()
        {
            if (Time.deltaTime <= 0 || Seated) return;
            bool usingUI = Input.GetMouseButton(0) && EventSystem.current && EventSystem.current.IsPointerOverGameObject();
            Vector2 input = Vector2.zero;
            if (ControlsEnabled && !usingUI)
            {
                // Keep navigation and keyboard orbit independent of walking.
                if (Input.GetKey(KeyCode.A)) input.x--;
                if (Input.GetKey(KeyCode.D)) input.x++;
                if (Input.GetKey(KeyCode.S)) input.y--;
                if (Input.GetKey(KeyCode.W)) input.y++;
                if (Input.GetKeyDown(KeyCode.Space)) Jump();
            }
            Walk(input, Time.deltaTime);
        }

        public bool Jump()
        {
            if (Seated || groundGrace <= 0 || Airborne || Time.timeScale == 0) return false;
            // Preserve the safe apex but spread the arc over a longer beat. Latch the
            // acceleration at take-off so shrinking over the rim cannot bend the arc.
            float scale = Mathf.InverseLerp(minHeight, maxHeight, Height);
            float rise = Mathf.Lerp(.045f, .32f, scale);
            float duration = Mathf.Lerp(.39f, .72f, scale);
            jumpGravity = 8 * rise / (duration * duration);
            fallSpeed = 4 * rise / duration;
            landing = 0;
            groundGrace = 0;
            return true;
        }

        // The same movement path is used by keyboard input and the focused Play Mode check.
        public void Walk(Vector2 input, float dt)
        {
            if (Seated) return;
            input = Vector2.ClampMagnitude(input, 1);
            Vector3 forward = Vector3.ProjectOnPlane(orbit.transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 direction = forward * input.y + right * input.x;
            Vector3 before = transform.position;
            // Bound the integration step and handle overhead contacts.
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt * 60), 1, 20);
            float step = dt / steps;
            var cc = Controller;
            for (int i = 0; i < steps; i++)
            {
                float gravity = Airborne ? jumpGravity : 9.81f;
                float vertical = fallSpeed - gravity * step * .5f;
                fallSpeed = Mathf.Max(fallSpeed - gravity * step, -12);
                landing = Mathf.Max(0, landing - step);
                var hit = cc.Move((direction * WalkingSpeed + Vector3.up * vertical) * step);
                if ((hit & CollisionFlags.Above) != 0) fallSpeed = Mathf.Min(fallSpeed, 0);
                groundGrace -= step;
                if ((hit & CollisionFlags.Below) != 0 && fallSpeed <= 0)
                {
                    if (Airborne) landing = .18f;
                    jumpGravity = 0;
                    fallSpeed = -.12f;
                    groundGrace = .09f;
                }
            }
            bool moving = direction.sqrMagnitude > .000001f &&
                Vector3.ProjectOnPlane(transform.position - before, Vector3.up).sqrMagnitude > .00000001f;
            if (moving)
            {
                body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(direction), 12 * dt);
                gait += dt * 8;
            }
            else if (CastPose > 0 && !orbit.settings.ReducedMotion)
                body.rotation = Quaternion.Slerp(body.rotation, Quaternion.LookRotation(forward), CastPose * 9 * dt);
            // Soften the knees without changing the capsule or jolting the camera.
            float dip = orbit.settings.ReducedMotion ? 0 : Mathf.Sin(landing * Mathf.PI / .18f);
            body.localScale = new Vector3(1 + .018f * dip, 1 - .055f * dip, 1 + .018f * dip) * Height;
            float swing = Airborne ? 24 : moving ? Mathf.Sin(gait) * 22 : 0;
            leftFoot.localRotation = Quaternion.Euler(swing, 0, 0);
            rightFoot.localRotation = Quaternion.Euler(-swing, 0, 0);
            leftArm.localRotation = Quaternion.Euler(-swing * .6f, 0, -8);
            rightArm.localRotation = Quaternion.Euler(Mathf.Lerp(swing * .6f, -122, CastPose), 0, Mathf.Lerp(8, 22, CastPose));
        }

        public float RequestHeight(float desired)
        {
            desired = Mathf.Clamp(desired, minHeight, maxHeight);
            GrowthBlocked = false;
            if (desired > Height && !Fits(desired))
            {
                float low = Height, high = desired;
                for (int i = 0; i < 13; i++)
                {
                    float middle = (low + high) * .5f;
                    if (Fits(middle)) low = middle; else high = middle;
                }
                desired = low;
                GrowthBlocked = true;
            }
            ApplyHeight(desired);
            return Height;
        }

        public bool Fits(float height)
        {
            float radius = height * .18f;
            Vector3 bottom = transform.position + Vector3.up * (radius + .002f);
            Vector3 top = transform.position + Vector3.up * (height - radius);
            int count = Physics.OverlapCapsuleNonAlloc(bottom, top, radius * .98f, overlaps, ~0, QueryTriggerInteraction.Ignore);
            if (count == overlaps.Length) return false;
            for (int i = 0; i < count; i++)
                if (overlaps[i] != Controller && !overlaps[i].transform.IsChildOf(transform)) return false;
            return true;
        }

        void ApplyHeight(float value)
        {
            Height = value;
            var cc = Controller;
            cc.height = value;
            cc.radius = value * .18f;
            cc.center = Vector3.up * (value * .5f);
            cc.skinWidth = Mathf.Max(.0008f, value * .012f);
            cc.stepOffset = value * .1f;
            cc.minMoveDistance = 0;
            body.localScale = Vector3.one * value;
        }

        public void RecoverAt(Vector3 position)
        {
            Controller.enabled = false;
            transform.position = position;
            Controller.enabled = true;
            groundGrace = fallSpeed = jumpGravity = landing = 0;
        }

        public void ResetPlayer()
        {
            Controller.enabled = false;
            transform.position = startPosition;
            body.rotation = startRotation;
            Controller.enabled = true;
            CastPose = groundGrace = fallSpeed = gait = jumpGravity = landing = 0;
            Seated = false;
            GrowthBlocked = false;
            ApplyHeight(maxHeight);
            orbit.ResetView();
        }
    }
}
