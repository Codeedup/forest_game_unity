using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Underfoot
{
    // Choreography uses the actual two character rigs. Only the camera takes a cut,
    // masked by a short dip to plum as the player reaches the edge of the hearth rug.
    public class UnderfootFireside : MonoBehaviour
    {
        public UnderfootDemo demo;
        public CanvasGroup hud, ending;
        public Image veil;
        public Button explore, replay;
        public RectTransform selection;
        public bool Active { get; private set; }
        public bool ShowingThanks => Active && ending.interactable;
        public bool SeatedTogether => Active && clock >= 4;
        public const float ThanksAt = 10;
        float clock;
        bool choseReplay, hadPlayer, hadOrbit;
        Vector3 pipStart, rug;
        Quaternion approach;
        Rig guest, host;
        const float Cut = .32f;

        // Save the standing rig once. Optional replacement models may lack the extra joints.
        sealed class Rig
        {
            readonly Transform body, head, left, right, armL, armR;
            readonly Vector3 leftAt, rightAt;
            readonly Quaternion nod;
            public Rig(Transform model)
            {
                body = model;
                head = model.Find("Head and hood") ?? model.Find("Head and hat");
                left = model.Find("Left boot"); right = model.Find("Right boot");
                armL = model.Find("Left arm"); armR = model.Find("Right arm");
                if (left && right) { leftAt = left.localPosition; rightAt = right.localPosition; }
                if (head) nod = head.localRotation;
            }

            public void Pose(float sit, float stride, float turn)
            {
                body.localPosition = Vector3.up * (.014f - body.localScale.y * .16f) * sit;
                if (left && right)
                {
                    left.localPosition = leftAt + Vector3.forward * (.055f * sit);
                    right.localPosition = rightAt + Vector3.forward * (.055f * sit);
                    left.localRotation = Quaternion.Euler(-62 * sit + stride, -9 * sit, 0);
                    right.localRotation = Quaternion.Euler(-62 * sit - stride, 9 * sit, 0);
                }
                if (armL && armR)
                {
                    armL.localRotation = Quaternion.Euler(-38 * sit - stride * .6f, 0, -9);
                    armR.localRotation = Quaternion.Euler(-38 * sit + stride * .6f, 0, 9);
                }
                if (head) head.localRotation = nod * Quaternion.Euler(5 * sit, turn, 0);
            }
        }

        void Awake()
        {
            pipStart = demo.gnome.transform.position;
            guest = new Rig(demo.player.body);
            host = new Rig(demo.gnome.model);
            explore.onClick.AddListener(Explore);
            replay.onClick.AddListener(demo.ResetDemo);
        }

        public void Begin()
        {
            var p = demo.player;
            hadPlayer = p.ControlsEnabled;
            hadOrbit = p.orbit.ControlsEnabled;
            demo.settings.SetHeightFocus(false);
            demo.gnome.EndConversation();
            demo.gnome.ByFire = true;
            rug = demo.home.InverseTransformPoint(p.transform.position);
            approach = p.body.rotation;
            p.ControlsEnabled = p.orbit.ControlsEnabled = false;
            p.Seated = Active = true;
            hud.interactable = hud.blocksRaycasts = false;
            clock = 0;
        }

        static float Ease(float time, float from, float to) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, time));

        void Update()
        {
            if (!Active || demo.settings.Paused) return;
            var p = demo.player;
            var pip = demo.gnome;
            float before = clock;
            clock += Time.deltaTime;
            hud.alpha = 1 - Ease(clock, 0, Cut);
            if (before < Cut && clock >= Cut)
            {
                p.Controller.enabled = false;
                p.RequestHeight(p.minHeight);
                pip.GetComponent<CapsuleCollider>().enabled = false;
            }

            if (clock >= Cut)
            {
                bool still = demo.settings.ReducedMotion;
                float walk = Ease(clock, Cut, 1.28f);
                float sit = Ease(clock, 1.18f, 1.96f);
                float join = Ease(clock, 2, 3.38f);
                float settle = Ease(clock, 3.25f, 4);
                float glance = Ease(clock, 2.35f, 3.22f) - Ease(clock, 5.2f, 6.4f);
                float sway = still ? 0 : Mathf.Sin(clock * 1.7f) * 2;
                float Stride(float progress) => still ? 0 : 22 * Mathf.Sin(progress * Mathf.PI * 6);
                p.transform.position = demo.home.TransformPoint(Vector3.Lerp(rug, new Vector3(-.024f, .001f, .287f), walk));
                p.body.rotation = Quaternion.Slerp(approach, demo.home.rotation * Quaternion.Euler(0, 125, 0), Ease(clock, .64f, 1.46f));
                guest.Pose(sit, Stride(walk), sit * (13 - glance * 23 + sway));

                // Pip enters from out of shot on the right, then turns towards the guest.
                pip.transform.position = demo.home.TransformPoint(Vector3.Lerp(new Vector3(.132f, .001f, .145f),
                    new Vector3(.089f, .001f, .287f), join));
                pip.model.rotation = demo.home.rotation * Quaternion.Euler(0, Mathf.Lerp(-18, -128, Ease(clock, 2.8f, 3.65f)), 0);
                host.Pose(settle, Stride(join), settle * (-14 + glance * 19 - sway));
            }
            float dissolve = Ease(clock, ThanksAt, ThanksAt + 1.35f);
            float dim = dissolve * (demo.settings.HighContrast ? 1 : .87f);
            veil.color = new Color(.105f, .055f, .107f, Mathf.Max(dim, Ease(clock, 0, Cut) - Ease(clock, Cut, .87f)));
            ending.alpha = dissolve;
            if (dissolve > .92f && !ending.interactable)
            {
                ending.interactable = ending.blocksRaycasts = true;
                Select(false);
            }
        }

        public bool Frame(Camera camera)
        {
            if (!Active || clock < Cut) return false;
            float push = demo.settings.ReducedMotion ? 1 : Ease(clock, .6f, 5.8f);
            var position = demo.home.TransformPoint(.022f, .079f, Mathf.Lerp(.045f, .092f, push));
            var focus = demo.home.TransformPoint(.03f, .067f, .295f);
            camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position));
            camera.nearClipPlane = .001f;
            camera.fieldOfView = 43;
            return true;
        }

        void Select(bool second)
        {
            choseReplay = second;
            var choice = second ? replay : explore;
            selection.anchoredPosition = ((RectTransform)choice.transform).anchoredPosition + new Vector2(22, -26);
            EventSystem.current.SetSelectedGameObject(choice.gameObject);
        }

        public void ChangeChoice() => Select(!choseReplay);
        public void Confirm() { if (choseReplay) demo.ResetDemo(); else Explore(); }

        void Explore()
        {
            EndShot();
            demo.player.RecoverAt(demo.home.TransformPoint(0, .002f, .155f));
            demo.player.body.rotation = demo.home.rotation;
            demo.player.orbit.ResetView();
            demo.sizeSlider.SetValueWithoutNotify(0);
            demo.details.Refresh();
        }

        void EndShot()
        {
            if (!Active) return;
            Active = false;
            guest.Pose(0, 0, 0);
            demo.player.Seated = false;
            demo.player.Controller.enabled = true;
            demo.player.ControlsEnabled = hadPlayer;
            demo.player.orbit.ControlsEnabled = hadOrbit;
            demo.gnome.GetComponent<CapsuleCollider>().enabled = true;
            hud.alpha = 1;
            hud.interactable = hud.blocksRaycasts = true;
            ending.alpha = 0;
            ending.interactable = ending.blocksRaycasts = false;
            veil.color = Color.clear;
            if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
        }

        public void ResetScene()
        {
            EndShot();
            host.Pose(0, 0, 0);
            demo.gnome.transform.position = pipStart;
        }
    }
}
