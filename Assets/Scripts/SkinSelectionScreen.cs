using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class SkinSelectionScreen : MonoBehaviour
{
    internal const string ColorPreference = "Breach.OperatorColor";

    [SerializeField] Image avatarPreview;
    [SerializeField] ToggleGroup colorToggles;
    Toggle[] swatches;
    Image[] outlines;
    TextMeshProUGUI selectedColor;
    int colorIndex;

    internal void Build(UIManager ui)
    {
        ui.Header(transform, "Traje de operador", "Elige el color con el que tu equipo te reconocerá durante la partida.");
        ui.Surface(transform, new Rect(62, 200, 469, 440), UIManager.Panel);
        ui.Surface(transform, new Rect(552, 200, 666, 440), UIManager.Panel);
        ui.Surface(transform, new Rect(62, 200, 469, 2), UIManager.Cyan);
        avatarPreview = ui.Avatar(transform, new Rect(117, 226, 359, 341), UIManager.Palette[0]);
        selectedColor = ui.Text(transform, new Rect(90, 572, 419, 44), "", 26, UIManager.TextColor, TextAlignmentOptions.Center);
        ui.Text(transform, new Rect(578, 222, 615, 39), "Color del traje", 28, UIManager.TextColor);
        colorToggles = ui.Region(transform, "Colores exclusivos", new Rect(578, 276, 610, 249)).gameObject.AddComponent<ToggleGroup>();
        swatches = new Toggle[UIManager.Palette.Length];
        outlines = new Image[swatches.Length];

        for (int i = 0; i < swatches.Length; i++)
        {
            int index = i;
            var border = ui.Surface(colorToggles.transform, new Rect(i % 3 * 204, i / 3 * 78, 192, 65), UIManager.Steel);
            border.raycastTarget = true;
            var toggle = border.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = border;
            toggle.group = colorToggles;
            ui.Surface(border.transform, new Rect(10, 12, 40, 40), UIManager.Palette[i]);
            ui.Text(border.transform, new Rect(61, 0, 124, 65), UIManager.PaletteNames[i], 20, UIManager.TextColor);
            swatches[i] = toggle;
            outlines[i] = border;
            toggle.onValueChanged.AddListener(on => { if (on) Preview(index); });
        }

        ui.ActionButton(transform, new Rect(578, 551, 238, 53), "VOLVER", UIManager.Steel, ui.ShowLobbyScreen);
        ui.ActionButton(transform, new Rect(833, 551, 355, 53), "CONFIRMAR COLOR", UIManager.Cyan, ConfirmColor);
    }

    internal void ShowCurrentColor(int index)
    {
        colorToggles.allowSwitchOff = true;
        for (int i = 0; i < swatches.Length; i++)
        {
            swatches[i].SetIsOnWithoutNotify(false);
            swatches[i].interactable = UIManager.instance.IsColorAvailable(i);
        }
        swatches[index].SetIsOnWithoutNotify(true);
        colorToggles.allowSwitchOff = false;
        Preview(index);
    }

    void Preview(int index)
    {
        colorIndex = index;
        UIManager.instance.SetAvatar(avatarPreview, UIManager.Palette[index]);
        selectedColor.text = UIManager.PaletteNames[index];
        for (int i = 0; i < outlines.Length; i++)
            outlines[i].color = i == index ? new Color32(30, 102, 122, 255) : UIManager.Steel;
    }

    void ConfirmColor()
    {
        if (!UIManager.instance.IsColorAvailable(colorIndex)) return;
        PlayerPrefs.SetInt(ColorPreference, colorIndex);
        PlayerPrefs.Save();
        UIManager.instance.ConfirmColor(colorIndex);
        UIManager.instance.ShowLobbyScreen();
    }
}
