using UnityEngine;
using UnityEngine.UI;

namespace Underfoot
{
    // Fit the card to actual wrapped captions, including enlarged text. No shrinking to fit.
    [DefaultExecutionOrder(60)]
    public class UnderfootMessagePanel : MonoBehaviour
    {
        public Text message, prompt, controls;
        public RectTransform subtitle, footer;
        string lastMessage, lastPrompt, lastKeys;
        int lastSize;
        float scale;

        void LateUpdate() => Reflow();

        public void Reflow()
        {
            if (lastMessage == message.text && lastPrompt == prompt.text && lastKeys == controls.text && lastKeys == controls.text &&
                lastSize == message.fontSize &&
                Mathf.Approximately(scale, message.canvas.scaleFactor)) return;
            lastMessage = message.text;
            lastKeys = controls.text;
            lastPrompt = prompt.text;
            lastKeys = controls.text;
            lastSize = message.fontSize;
            scale = message.canvas.scaleFactor;
            // Keep enough room for the key guide, but let a long hint wrap above it.
            float width = Mathf.Clamp(Mathf.Max(controls.preferredWidth + 64, prompt.preferredWidth + 64), 640, 1040);
            float hint = FitLine(prompt, width, 7);
            float bottom = FitLine(controls, width, 11 + hint);
            footer.sizeDelta = new Vector2(width, hint + bottom + 20);
            bool visible = !string.IsNullOrEmpty(message.text);
            subtitle.GetComponent<Image>().enabled = visible;
            if (!visible) return;
            subtitle.anchoredPosition = footer.anchoredPosition + Vector2.up * (footer.sizeDelta.y + 8);
            float wrap = Mathf.Clamp(message.preferredWidth + 64, 320, 1040);
            subtitle.sizeDelta = new Vector2(wrap, FitLine(message, wrap, 10) + 20);
        }

        static float FitLine(Text label, float width, float inset)
        {
            var rect = label.rectTransform;
            rect.anchoredPosition = new Vector2(16, -inset);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width - 32);
            // preferredHeight depends on the available width, so query after setting that width.
            rect.sizeDelta = new Vector2(width - 32, Mathf.Ceil(label.preferredHeight) + 2);
            return rect.sizeDelta.y;
        }
    }
}
