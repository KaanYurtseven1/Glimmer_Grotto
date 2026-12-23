using UnityEngine;
using UnityEngine.Rendering.Universal;

// Shows whether the boss can be hurt: steady purple outline and light = protected,
// pulsing cyan = vulnerable. GloopKing creates it as a child and it only reads the boss state.
public class BossAura : MonoBehaviour {
    static readonly Color Protected = new Color32(0x93, 0x57, 0xC7, 0xFF);
    static readonly Color Vulnerable = new Color32(0x5D, 0xE2, 0xE7, 0xFF);

    [SerializeField] SpriteRenderer[] outline; // copies of the boss sprite, each slightly offset
    [SerializeField] Light2D glow;
    [SerializeField, Min(0)] float pulsesPerSecond = 3f;
    [SerializeField, Min(0)] float lightIntensity = 2f;

    GloopKing boss;
    SpriteRenderer bossSprite;

    void Awake() {
        boss = GetComponentInParent<GloopKing>();
        bossSprite = boss.GetComponent<SpriteRenderer>();
        Refresh();
    }

    void LateUpdate() => Refresh();

    void Refresh() {
        bool visible = boss.IsFighting;
        bool vulnerable = boss.State == BossState.Vulnerable;
        Color color = vulnerable ? Vulnerable : Protected;
        float pulse = vulnerable ? 0.75f + 0.25f * Mathf.Cos(Time.time * pulsesPerSecond * 2f * Mathf.PI) : 1f;

        glow.enabled = visible;
        glow.color = color;
        // The protected glow is stronger in phase 2.
        glow.intensity = lightIntensity * pulse * (!vulnerable && boss.Phase == 2 ? 1.6f : 1f);

        color.a = vulnerable ? pulse : 1f;
        foreach (SpriteRenderer copy in outline) {
            copy.enabled = visible;
            copy.sprite = bossSprite.sprite;
            copy.color = color;
        }
    }
}
