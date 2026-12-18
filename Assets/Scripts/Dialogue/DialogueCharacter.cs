using UnityEngine;

/// <summary>
/// Data for a character that can speak in a dialogue.
/// Create one via Assets > Create > Dialogue > Character.
/// </summary>
[CreateAssetMenu(fileName = "New Character", menuName = "Dialogue/Character", order = 0)]
public class DialogueCharacter : ScriptableObject
{
    [Tooltip("Name shown at the top of the dialogue box.")]
    public string displayName;

    [Tooltip("Portrait sprite shown on the left of the dialogue box.")]
    public Sprite portrait;

    [Tooltip("Color used for this character's name.")]
    public Color nameColor = new Color(1f, 0.937f, 0.808f, 1f);

    [Tooltip("Accent color for this character's portrait frame.")]
    public Color accentColor = new Color(0.62f, 0.5f, 0.32f, 1f);
}
