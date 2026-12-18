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
        public Slider sizeSlider;
        public Text heightLabel, promptLabel, messageLabel, questLabel;
        public Transform home;
        // Centre of the hollow oak (its local -z faces out through the small door).
        public Transform cave;
        public float caveRadius = 1.58f;
        public bool Discovered { get; private set; }
        public bool CaveEntered { get; private set; }
        public bool InCave
        {
            get
            {
                Vector3 offset = player.transform.position - cave.position; offset.y = 0;
                return offset.magnitude < caveRadius;
            }
        }
        float blockedUntil;

        void Start()
        {
            sizeSlider.onValueChanged.AddListener(ChangeSize);
            sizeSlider.SetValueWithoutNotify(1);
            RefreshUI();
        }
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.R) && player.ControlsEnabled) ResetDemo();
            Vector3 local = home.InverseTransformPoint(player.transform.position);
            if (Mathf.Abs(local.x) < .105f && local.z > .065f && local.z < .37f && player.Height < .19f) Discovered = true;
            if (InCave) CaveEntered = true;
            RefreshUI();
        }

        public void ChangeSize(float value)
        {
            float requested = player.minHeight * Mathf.Pow(player.maxHeight / player.minHeight, value);
            float before = player.Height;
            player.RequestHeight(requested);
            soundscape.AcceptSizeChange(before, player.Height, player.GrowthBlocked);
            if (player.GrowthBlocked) blockedUntil = Time.time + 2.4f;
            sizeSlider.SetValueWithoutNotify(Mathf.Log(player.Height / player.minHeight) / Mathf.Log(player.maxHeight / player.minHeight));
            details.Refresh();
            RefreshUI();
        }

        void RefreshUI()
        {
            bool inCave = InCave;
            heightLabel.text = player.Height < 1 ? $"{player.Height * 100:0.0} cm" : $"{player.Height:0.00} m";
            promptLabel.text = gnome.CanInteract ? "E   Talk to Pip" :
                inCave ? (player.Height > .3f ? "Shrink down to feel how wide the river really is." : "Cross the root bridge to the glowing far bank.") :
                player.Height > .19f && !CaveEntered ? "Small wonders wait beneath the roots. Try the size slider." :
                !CaveEntered ? "Follow the glowing mushrooms to the little door in the old oak." :
                "The river hollow, the warm root home and Pip are all yours to explore.";
            questLabel.text = CaveEntered ? "THE HOLLOW OAK\nA river runs inside the old tree" : "THE HOLLOW OAK\nFind the small door in the old tree";
            messageLabel.text = Time.time < blockedUntil ? "Find an open space to grow." : !string.IsNullOrEmpty(gnome.Dialogue) ? gnome.Dialogue :
                inCave ? "A river runs through the heart of the old oak.\nHow wide the world is when you are small." :
                Discovered ? "A home underfoot.\nEven the smallest places have room for a guest." : "";
        }

        public void ResetDemo()
        {
            player.ResetPlayer();
            details.ResetDetails();
            gnome.ResetGnome();
            soundscape.ResetFeedback();
            Discovered = CaveEntered = false;
            blockedUntil = 0;
            sizeSlider.SetValueWithoutNotify(1);
            RefreshUI();
        }
    }
}
