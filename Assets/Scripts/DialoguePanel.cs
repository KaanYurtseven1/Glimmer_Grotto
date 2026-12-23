using TMPro;
using UnityEngine;

// Shows the running dialogue on the GameplayHUD canvas; sits on its root, because the panel
// itself is inactive while no dialogue runs. It only reads: E already reaches DialogueManager
// through PlayerInteractor. DialogueManager starts no dialogue without this listener.
// The HUD and the DialogueManager are both new in every level.
// Runs after the default scripts, so DialogueManager is ready in OnEnable.
[DefaultExecutionOrder(100)]
[DisallowMultipleComponent]
public class DialoguePanel : MonoBehaviour {
    [SerializeField] GameObject panel; // inactive in the prefab
    [SerializeField] TMP_Text speakerText;
    [SerializeField] TMP_Text dialogueText;
    [SerializeField] TMP_Text lineCountText;

    DialogueManager manager;

    void OnEnable() {
        manager = DialogueManager.Instance;
        if (manager) {
            manager.LineShown += Show;
            manager.DialogueEnded += Hide;
        }
        if (manager && manager.Current) Show(manager.CurrentLine, manager.LineIndex, manager.Current.Lines.Count);
        else panel.SetActive(false);
    }

    void OnDisable() {
        if (manager) {
            manager.LineShown -= Show;
            manager.DialogueEnded -= Hide;
        }
        if (panel) panel.SetActive(false);
    }

    void Show(DialogueLine line, int index, int count) {
        speakerText.text = line.Speaker;
        dialogueText.text = line.Text;
        lineCountText.text = $"{index + 1} / {count}";
        panel.SetActive(true);
    }

    void Hide(DialogueData dialogue, bool completed) => panel.SetActive(false);
}
