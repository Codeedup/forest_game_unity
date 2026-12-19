using UnityEngine;

namespace Underfoot
{
    // Pip, a friendly local who points small wanderers towards the little door in the old oak.
    public class UnderfootGnome : MonoBehaviour
    {
        public UnderfootPlayer player;
        public UnderfootSoundscape sound;
        public Transform model, pointingArm;
        public float interactionRange = .23f, maximumHeight = .19f;
        public string Dialogue { get; private set; } = "";
        public bool ByFire { get; set; }
        public bool CanInteract => !ByFire && player.Height <= maximumHeight &&
            Vector3.Distance(player.transform.position, transform.position) < interactionRange;
        static readonly string[] lines = {
            "Pip: Follow the blue mushrooms to the oak door.\nThree stones inside have silenced the river.",
            "Pip: Stand by the bridge and look at the falls.\nPress E once for each stone with gold brackets."
        };
        int nextLine;
        float dialogueUntil;
        Quaternion idleRotation;

        void Awake()
        {
            idleRotation = model.rotation;
            if (!sound) sound = FindAnyObjectByType<UnderfootSoundscape>();
        }

        void Update()
        {
            if (ByFire) return;
            if (player.ControlsEnabled && Input.GetKeyDown(KeyCode.E)) Interact();
            if (sound.demo.InCave) EndConversation();
            bool talking = Time.time <= dialogueUntil;
            if (!talking) Dialogue = "";
            Vector3 direction = player.transform.position - transform.position; direction.y = 0;
            Quaternion facing = CanInteract && direction.sqrMagnitude > .00001f ? Quaternion.LookRotation(direction) : idleRotation;
            model.rotation = Quaternion.Slerp(model.rotation, facing, Time.deltaTime * 4);
            pointingArm.localRotation = Quaternion.Slerp(pointingArm.localRotation,
                Quaternion.Euler(talking && CanInteract ? -65 : 0, 0, -12), Time.deltaTime * 5);
        }

        public bool Interact()
        {
            if (!CanInteract) return false;
            if (sound.demo.river.Restored) Welcome();
            else Say(lines[nextLine], 12);
            nextLine = (nextLine + 1) % lines.Length;
            return true;
        }

        public void Welcome() => Say("Pip: The old oak is singing again!\nCome in, wanderer. I saved you a seat by the fire.", 12);

        public void EndConversation() { dialogueUntil = 0; Dialogue = ""; }

        void Say(string text, float seconds)
        {
            Dialogue = text; dialogueUntil = Time.time + seconds;
            if (sound) sound.PlayVoice(text);
        }

        public void ResetGnome()
        {
            ByFire = false;
            nextLine = 0; dialogueUntil = 0; Dialogue = "";
            pointingArm.localRotation = Quaternion.Euler(0, 0, -12);
            model.rotation = idleRotation;
        }
    }
}
