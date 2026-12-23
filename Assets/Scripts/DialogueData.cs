using System;
using System.Collections.Generic;
using UnityEngine;

// The content of one dialogue. The ID is persistent: GameSession remembers it.
[CreateAssetMenu(menuName = "Glimmer Grotto/Dialogue")]
public class DialogueData : ScriptableObject {
    [SerializeField] string id;
    [SerializeField] DialogueLine[] lines;

    public string Id => id;
    public IReadOnlyList<DialogueLine> Lines => lines;
}

[Serializable]
public class DialogueLine {
    [SerializeField] string speaker;
    [SerializeField, TextArea] string text;
    [SerializeField] Sprite portrait; // optional

    public string Speaker => speaker;
    public string Text => text;
    public Sprite Portrait => portrait;
}
