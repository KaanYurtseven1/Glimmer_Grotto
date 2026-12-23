using TMPro;
using UnityEngine;

// Shows "[E] action" above the target that PlayerInteractor has selected; sits on the
// GameplayHUD root. Range, priority and eligibility are decided by PlayerInteractor only.
// The state is read every frame instead of through events: the prompt has to follow the
// camera anyway, and so nothing can stay behind after a death, pause or level change.
// Runs late, after the Cinemachine camera has moved.
[DefaultExecutionOrder(1000)]
[DisallowMultipleComponent]
public class InteractionPrompt : MonoBehaviour {
    const float TickHeight = 6f; // the tick hangs below the root of the prompt
    const float Margin = 8f;     // to the target and to the screen edge

    [SerializeField] RectTransform prompt; // inactive in the prefab
    [SerializeField] TMP_Text actionText;

    Canvas canvas;
    PlayerInteractor player;
    Camera view;

    void Awake() => canvas = GetComponent<Canvas>();

    void Start() {
        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject) player = playerObject.GetComponent<PlayerInteractor>();
    }

    void OnDisable() { if (prompt) prompt.gameObject.SetActive(false); }

    void LateUpdate() {
        Interactable target = player ? player.Current : null;
        if (!view) view = Camera.main;
        // The selection is from Update; a death or pause later in the same frame counts too.
        bool isVisible = target && target.CanInteract && view && !PlayerInteractor.IsBlocked && !DialogueManager.IsRunning;
        if (isVisible) {
            actionText.text = Label(target.Priority);
            Place(target.Top);
        }
        if (prompt.gameObject.activeSelf != isVisible) prompt.gameObject.SetActive(isVisible);
    }

    static string Label(InteractionPriority kind) {
        switch (kind) {
            case InteractionPriority.EchoStone: return "Activate";
            case InteractionPriority.LunaNote: return "Read";
            case InteractionPriority.LunaRescue: return "Talk";
            default: return "Use";
        }
    }

    // World -> screen -> canvas units, kept completely on the screen.
    void Place(Vector2 world) {
        var root = (RectTransform)transform;
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 screen = view.WorldToScreenPoint(world);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, uiCamera, out Vector2 point);
        Rect area = root.rect;
        Vector2 size = prompt.rect.size;
        point.y += TickHeight + Margin;
        point.x = Mathf.Clamp(point.x, area.xMin + size.x / 2f + Margin, area.xMax - size.x / 2f - Margin);
        point.y = Mathf.Clamp(point.y, area.yMin + TickHeight + Margin, area.yMax - size.y - Margin);
        prompt.anchoredPosition = point - area.center; // anchored to the center of the canvas
    }
}
