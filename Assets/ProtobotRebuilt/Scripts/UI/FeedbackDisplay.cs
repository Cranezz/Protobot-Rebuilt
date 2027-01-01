using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Protobot.UI {
    public class FeedbackDisplay : MonoBehaviour {
        [CacheComponent] private UIMovement movement;

        [Header("UI Reference")]
        public Text displayText;
        public Image displayImage;

        [Header("Sprites")]
        public Sprite alertSprite;
        public Sprite successSprite;

        public enum DisplayType {alert, success}

        [Header("Current Data")]
        public bool showing;
        public float duration = 5;
        public DisplayType curDisplayType;
        public string curDisplayString;
        private float timer;
        private RectTransform rectTransform;
        private float lineHeight;

        void Start() {
            rectTransform = GetComponent<RectTransform>();
            timer = 0;
            lineHeight = rectTransform.sizeDelta.y;
        }

        void Update() {
            if (showing) {
                displayText.text = curDisplayString;
                Fit();

                if (curDisplayType == DisplayType.alert) {
                    displayImage.sprite = alertSprite;
                }
                else if (curDisplayType == DisplayType.success) {
                    displayImage.sprite = successSprite;
                }
                movement.SetActivePos();
                timer += Time.deltaTime;

                if (timer >= Mathf.Max(duration, curDisplayString.Length / 16f))   // V2 (build 219): a long one stays long enough to read
                    showing = false;
            }
            else {
                timer = 0;
                movement.ResetPos();
            }
        }

        // V2 (build 219): a long message goes on in a second line instead of running under the parts panel (its end, which
        // says what to do, couldn't be read).
        private void Fit() {
            var wide = displayText.preferredWidth + 40f;
            var most = Mathf.Max(360f, 2f * FreeToTheRight() - 24f);
            rectTransform.sizeDelta = new Vector2(Mathf.Min(wide, most), rectTransform.sizeDelta.y);
            rectTransform.sizeDelta = new Vector2(rectTransform.sizeDelta.x, wide <= most ? lineHeight : Mathf.Max(lineHeight, displayText.preferredHeight + 6f));
        }

        // From the middle of the screen to the parts panel (or the screen's edge), in the canvas's units.
        private static readonly Vector3[] corners = new Vector3[4];
        private float FreeToTheRight() {
            var canvas = GetComponentInParent<Canvas>().rootCanvas;
            var right = (float)Screen.width;
            var panel = Interface.Interface.Root != null ? Interface.Interface.Root.Find("Parts Browser/Panel") as RectTransform : null;
            if (panel != null && panel.gameObject.activeInHierarchy) {
                panel.GetWorldCorners(corners);
                if (corners[0].x > Screen.width * 0.5f) right = Mathf.Min(right, corners[0].x);
            }
            return (right - Screen.width * 0.5f) / Mathf.Max(canvas.scaleFactor, 0.01f);
        }

        // V2: the user wants few notifications: confirmations of ordinary actions ("Cut 2\"", "Painted…") aren't shown;
        // refusals and problems (alerts) are, and the few successes worth telling (a file saved or exported, a score)
        // go through Interface.Announce, which sets this for its message.
        public static bool important;

        public void Show(string stringToDisplay, DisplayType type) {
            if (type == DisplayType.success && !important) return;
            if (stringToDisplay != curDisplayString) timer = 0f;   // V2 (build 219): a new message gets its whole time
            curDisplayType = type;
            curDisplayString = stringToDisplay;
            showing = true;
        }

        public void ShowSuccess(string stringToDisplay) {
            Show(stringToDisplay, DisplayType.success);
        }

        public void ShowAlert(string stringToDisplay) {
            Show(stringToDisplay, DisplayType.alert);
        }
    }
}