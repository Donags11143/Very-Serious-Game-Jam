using UnityEngine;

/// <summary>
/// Debug-only IMGUI button that injects dirty money into the GameManager.
/// Drop this on any GameObject in a scene that has a GameManager to test
/// laundering flows without playing through the loop. Remove before shipping.
/// </summary>
public class DebugMoneyButton : MonoBehaviour
{
    [Tooltip("Dirty money added per button click.")]
    public int amountPerClick = 100;

    [Tooltip("Top-left corner of the debug panel, in screen pixels.")]
    public Vector2 screenPosition = new Vector2(10f, 180f);

    private GUIStyle _buttonStyle;

    private void OnGUI()
    {
        var game = GameManager.Instance;
        if (game == null)
            return;

        _buttonStyle ??= new GUIStyle(GUI.skin.button) { fontSize = 16 };

        GUILayout.BeginArea(new Rect(screenPosition.x, screenPosition.y, 260f, 70f), GUI.skin.box);
        if (GUILayout.Button($"+${amountPerClick} Dirty Money", _buttonStyle, GUILayout.Height(50f)))
            game.AddDirtyMoney(amountPerClick);
        GUILayout.EndArea();
    }
}
