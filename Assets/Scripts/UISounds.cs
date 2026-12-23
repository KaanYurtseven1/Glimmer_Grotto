using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Menu sounds. Sits beside MainMenuController, PauseMenuController or ResultScreen, which call
// Click and Back only for accepted actions. Hover sounds come from the buttons given to Watch.
[DisallowMultipleComponent]
public class UISounds : MonoBehaviour {
    const float HoverInterval = 0.05f;

    [SerializeField] AudioClip hoverSound;
    [SerializeField] AudioClip clickSound;
    [SerializeField] AudioClip backSound;
    [SerializeField, Range(0, 1)] float hoverVolume = 0.2f;
    [SerializeField, Range(0, 1)] float clickVolume = 0.35f;

    float nextHover;

    public void Watch(params Button[] buttons) {
        foreach (Button button in buttons) button.gameObject.AddComponent<Hover>().sounds = this;
    }

    public void Click() => Play(clickSound);
    public void Back() => Play(backSound);

    void Play(AudioClip clip) {
        nextHover = Time.unscaledTime + HoverInterval;
        Sfx.PlayUI(clip, clickVolume);
    }

    void PlayHover() {
        if (SceneFlow.IsLoading || Time.unscaledTime < nextHover) return;
        nextHover = Time.unscaledTime + HoverInterval;
        Sfx.PlayUI(hoverSound, hoverVolume);
    }

    class Hover : MonoBehaviour, IPointerEnterHandler, ISelectHandler {
        public UISounds sounds;

        public void OnPointerEnter(PointerEventData eventData) => sounds.PlayHover();

        // Only keyboard or gamepad navigation; a selection made by a menu script or a click is silent.
        public void OnSelect(BaseEventData eventData) {
            if (eventData is AxisEventData) sounds.PlayHover();
        }
    }
}
