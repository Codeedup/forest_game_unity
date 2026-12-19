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

        string RiverPrompt()
        {
            if (river.Focus >= 0)
                return $"Press E to lift the {river.stones[river.Focus].title} stone in the gold brackets.";
            Vector3 forward = player.orbit.transform.forward;
            int near = river.Select(forward, includeBehind: true);
            if (near < 0) return "Walk to the end of the root bridge nearest the door.";
            Vector3 target = cave.TransformPoint(river.stones[near].bed) - player.transform.position;
            forward.y = target.y = 0;
            string turn = Vector3.SignedAngle(forward, target, Vector3.up) > 0 ? "Right" : "Left";
            return settings.HeightFocused ? "Press Tab to leave height control, then turn toward the falls." :
                $"Hold the {turn} Arrow to face a stone until gold brackets appear.";
        }

        void RefreshUI()
        {
            bool small = player.Height <= .19f;
            Vector3 position = player.transform.position;
            var house = home.InverseTransformPoint(position);
            var oak = cave.InverseTransformPoint(position);
            bool atHome = Mathf.Abs(house.x) < .14f && house.z > .025f && house.z < .4f;
            bool atArch = Mathf.Abs(oak.x) < .32f && oak.z > -2.56f && oak.z < -1.5f;
            bool atRing = hollow.Near && !hollow.Visited && !CaveEntered;
            heightLabel.text = player.Height < 1 ? $"{player.Height * 100:0.0} cm" : $"{player.Height:0.00} m";
            questLabel.text = Finished ? "THE OAK SINGS\nWelcome home" :
                river.Restored ? "THE OAK SINGS\n" + (atHome ? "Sit beside the fire" : "Return to Pip's house") :
                InCave ? $"FREE THE RIVER\n{river.Freed} of 3 stones lifted" :
                !small ? "THE HOLLOW OAK\nShrink to enter the oak" :
                "THE HOLLOW OAK\nEnter the lantern-lit arch";
            string prompt, caption = "";
            if (river.Moving >= 0)
                prompt = river.Obstructed ? "Step back or press 1 to give the stone room." :
                    $"Lifting the {river.stones[river.Moving].title} stone to its cradle...";
            else if (river.Awakening)
            {
                prompt = "The river is free!";
                caption = "Light runs along the roots. The old oak sings again.";
            }
            else if (river.Restored)
            {
                prompt = Finished ? "Explore the woodland, or press R to play again." :
                    !small ? "Press 1 to shrink and fit through the doorway." :
                    atHome ? "Walk up the middle of the rug toward the fire to sit down." :
                    InCave && oak.z > .5f ? "Cross the root bridge back to the entrance bank." :
                    InCave ? "Follow the gold moth back out through the arch." :
                    house.z > -.64f && Mathf.Abs(house.x) < .28f ? "Enter the little house beside the glowing round window." :
                    "Follow the gold moth to Pip's house by the stepping stones.";
                if (Finished && Time.time > blockedUntil) caption = "A cup by the fire. A song in the roots.";
            }
            else if (InCave)
            {
                prompt = RiverPrompt();
                if (river.Freed == 0) caption = "Three stones hold back the river and the oak's song.";
                else caption = river.Freed == 1 ? "A trickle slips between the stones." : "One more stone. The roots begin to hum.";
            }
            else if (hollow.Shrinking) prompt = "You're shrinking! Walk up the mossy slope to leave the hollow.";
            else if (!small) prompt = atRing ? "Walk into the ring beneath the golden seed to shrink, or press 1." :
                "Press 1 to shrink, then follow the blue mushrooms.";
            else if (position.y < -.025f && hollow.Near) prompt = "Walk up the slope toward the glowing blue mushrooms.";
            else if (atHome) prompt = "Leave Pip's house and follow the blue mushrooms to the oak.";
            else if (atArch) prompt = "Go through the arch and walk up the ramp to the bridge.";
            else if (gnome.CanInteract && !string.IsNullOrEmpty(gnome.Dialogue))
                prompt = "Follow the gold moth to the Old Oak sign.";
            else if (gnome.CanInteract)
                prompt = "Press E to talk to Pip, or follow the blue mushrooms.";
            else if (position.z < -.76f) prompt = "Look for the Old Oak sign beside the blue mushrooms.";
            else prompt = "Follow the blue mushrooms around the root to the lantern-lit arch.";
            if (!string.IsNullOrEmpty(guide.Bearing) && !river.Awakening && river.Moving < 0 &&
                !(InCave && !river.Restored && river.Select(player.orbit.transform.forward, true) >= 0))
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
