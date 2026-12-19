using UnityEngine;
using UnityEngine.UI;

namespace Underfoot
{
    public class UnderfootDemo : MonoBehaviour
    {
        public UnderfootPlayer player;
        public UnderfootDetails details;
        public UnderfootGnome gnome;
        public UnderfootSoundscape soundscape;
        public UnderfootSettings settings;
        public UnderfootRiver river;
        public UnderfootHollow hollow;
        public UnderfootGuide guide;
        public UnderfootFireside fireside;
        public Slider sizeSlider;
        public Text heightLabel, promptLabel, messageLabel, questLabel;
        public Transform home, cave;
        public float caveRadius = 1.58f;
        public bool Discovered { get; private set; }
        public bool CaveEntered { get; private set; }
        public bool Finished { get; private set; }
        public bool InCave
        {
            get
            {
                Vector3 offset = player.transform.position - cave.position; offset.y = 0;
                return offset.sqrMagnitude < caveRadius * caveRadius;
            }
        }
        float blockedUntil;
        bool welcomed;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        // Windows keeps the last window size even when the build defaults to fullscreen.
        // Do this once, on the monitor Unity selected, so Alt+Enter remains available.
        System.Collections.IEnumerator Fullscreen()
        {
            var display = Screen.mainWindowDisplayInfo;
            int width = display.width > 0 ? display.width : Screen.currentResolution.width;
            int height = display.height > 0 ? display.height : Screen.currentResolution.height;
            Debug.Log($"Underfoot startup: {Screen.fullScreenMode} {Screen.width}x{Screen.height}, display {width}x{height}");
            Screen.SetResolution(width, height, FullScreenMode.FullScreenWindow);
            yield return null;
            yield return null;
            Debug.Log($"Underfoot ready: {Screen.fullScreenMode} {Screen.width}x{Screen.height}");
        }
#endif

        void Start()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            StartCoroutine(Fullscreen());
#endif
            sizeSlider.onValueChanged.AddListener(ChangeSize);
            sizeSlider.SetValueWithoutNotify(1);
            RefreshUI();
        }

        void Update()
        {
            if (settings.Paused) return;
            if (fireside.Active) return;
            if (player.ControlsEnabled)
            {
                if (Input.GetKeyDown(KeyCode.R)) { ResetDemo(); return; }
                if (Input.GetKeyDown(KeyCode.E)) river.Cast();
            }
            Vector3 local = home.InverseTransformPoint(player.transform.position);
            bool indoors = Mathf.Abs(local.x) < .105f && local.z > .065f && local.z < .37f && player.Height < .19f;
            if (indoors)
            {
                Discovered = true;
                if (river.Restored && !Finished && local.z >= .18f && local.x > -.065f &&
                    player.Controller.isGrounded && !player.Airborne)
                {
                    Finished = welcomed = true;
                    fireside.Begin();
                    return;
                }
            }
            if (river.Restored && !welcomed && gnome.CanInteract)
            {
                gnome.Welcome();
                welcomed = true;
            }
            if (InCave) CaveEntered = true;
            RefreshUI();
        }

        public void ChangeSize(float value)
        {
            if (fireside.Active) return;
            hollow.CancelShrink();
            ApplyHeightFraction(value);
        }

        public void ApplyHeightFraction(float value)
        {
            float requested = player.minHeight * Mathf.Pow(player.maxHeight / player.minHeight, value);
            float before = player.Height;
            player.RequestHeight(requested);
            soundscape.AcceptSizeChange(before, player.Height, player.GrowthBlocked);
            blockedUntil = player.GrowthBlocked ? Time.time + 2.4f : 0;
            sizeSlider.SetValueWithoutNotify(Mathf.Log(player.Height / player.minHeight) / Mathf.Log(player.maxHeight / player.minHeight));
            details.Refresh();
            RefreshUI();
        }

        void RefreshUI()
        {
            bool small = player.Height <= .19f;
            heightLabel.text = player.Height < 1 ? $"{player.Height * 100:0.0} cm" : $"{player.Height:0.00} m";
            questLabel.text = Finished ? "THE OAK SINGS\nWelcome home" :
                river.Restored ? "THE OAK SINGS\nVisit Pip's root home" :
                CaveEntered ? $"THE SILENT RIVER\n{river.Freed} of 3 stones lifted" :
                "THE HOLLOW OAK\nFind the little oak door";
            string prompt, caption = "";
            if (river.Moving >= 0)
                prompt = river.Obstructed ? "Step back or press 1 to give the stone room." :
                    $"Lifting the {river.stones[river.Moving].title} stone to its cradle...";
            else if (river.Awakening)
            {
                prompt = "The river is free!";
                caption = "Light runs along the roots. The old oak sings again.";
            }
            else if (gnome.CanInteract) prompt = "E   Talk to Pip";
            else if (river.Restored)
            {
                prompt = Finished ? "Explore the woodland, or press R to play again." :
                    Discovered && home.InverseTransformPoint(player.transform.position).z > .04f &&
                    Vector3.Distance(player.transform.position, home.position) < .43f ? "Walk across the rug to sit by the fire." :
                    InCave ? "Return through the arch. Follow the gold moth home." :
                    small ? "Follow the gold moth to Pip's lantern." : "Press 1 to fit through the little doors.";
                if (Finished && Time.time > blockedUntil) caption = "A cup by the fire. A song in the roots.";
            }
            else if (InCave)
            {
                prompt = river.Focus >= 0 ? $"E   Lift the {river.stones[river.Focus].title} runestone   ·   {river.Freed}/3 free" :
                    "Walk to the bank. Face the marked stones by the falls.";
                if (river.Focus >= 0 && settings.ReducedMotion) prompt += "   ·   Look up to see the cradles";
                if (river.Freed == 0) caption = "Three stones hold back the river and the oak's song.";
                else caption = river.Freed == 1 ? "A trickle slips between the stones." : "One more stone. The roots begin to hum.";
            }
            else if (hollow.Shrinking) prompt = "The hollow folds the world around you...";
            else if (!small && !CaveEntered && hollow.Near && !hollow.Visited)
                prompt = "Step or jump into the moss ring to shrink, or press 1.";
            else prompt = small ? "Follow the glowing caps around the root to the oak door." :
                "Press 1 for Tiny. Look for the glowing mushroom trail.";
            if (!string.IsNullOrEmpty(guide.Bearing) && !gnome.CanInteract && !river.Awakening && river.Focus < 0)
                prompt = guide.Bearing + "   ·   " + prompt;
            promptLabel.text = prompt;
            messageLabel.text = Time.time < blockedUntil ? "Find an open space to grow." :
                !InCave && !string.IsNullOrEmpty(gnome.Dialogue) ? gnome.Dialogue : caption;
        }

        public void ResetDemo()
        {
            if (settings.Paused) settings.SetPaused(false);
            fireside.ResetScene();
            settings.SetHeightFocus(false);
            player.ResetPlayer();
            hollow.ResetHollow();
            river.ResetRiver();
            guide.ResetGuide();
            details.ResetDetails();
            gnome.ResetGnome();
            soundscape.ResetFeedback();
            Discovered = CaveEntered = Finished = welcomed = false;
            blockedUntil = 0;
            sizeSlider.SetValueWithoutNotify(1);
            RefreshUI();
        }
    }
}
