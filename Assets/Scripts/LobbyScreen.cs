using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class LobbyScreen : MonoBehaviour
{
    [SerializeField] Transform operatorListContainer;
    [SerializeField] GameObject operatorRowPrefab;
    [SerializeField] Button btnStartGame;
    readonly List<(string name, Color32 color)> additionalPlayers = new List<(string, Color32)>();
    readonly HashSet<Color32> usedColors = new HashSet<Color32>();
    UIManager ui;
    TextMeshProUGUI readiness, role;
    bool blackHat;
    int displayedPlayers;

    internal void Build(UIManager manager)
    {
        ui = manager;
        ui.Header(transform, "Lobby de operadores", "Sala local de práctica");
        ui.Surface(transform, new Rect(62, 198, 670, 461), UIManager.Panel);
        ui.Surface(transform, new Rect(758, 198, 460, 461), UIManager.Panel);
        ui.Surface(transform, new Rect(62, 198, 670, 2), UIManager.Cyan);
        ui.Text(transform, new Rect(84, 209, 620, 40), "Equipo de operaciones", 28, UIManager.TextColor);
        operatorListContainer = ui.Region(transform, "Lista de operadores", new Rect(84, 258, 627, 384));

        if (operatorRowPrefab == null)
            operatorRowPrefab = Resources.Load<GameObject>("Breach/OperatorRow");

        ui.Text(transform, new Rect(785, 217, 405, 44), "Preparar misión", 29, UIManager.TextColor);
        readiness = ui.Text(transform, new Rect(785, 268, 405, 54), "", 19, UIManager.Muted);
        ui.ActionButton(transform, new Rect(785, 336, 405, 51), "PERSONALIZAR TRAJE", UIManager.Steel, ui.ShowSkinSelectionScreen);
        role = ui.Text(transform, new Rect(785, 402, 405, 32), "Rol: Analista SOC", 21, UIManager.TextColor);
        ui.ActionButton(transform, new Rect(785, 444, 193, 47), "ANALISTA", UIManager.Steel, () => SelectRole(false));
        ui.ActionButton(transform, new Rect(990, 444, 200, 47), "BLACK HAT", UIManager.Steel, () => SelectRole(true));
        btnStartGame = ui.ActionButton(transform, new Rect(785, 512, 405, 61), "INICIAR PARTIDA", UIManager.Cyan, () => ui.BeginRound(blackHat));
        btnStartGame.interactable = false;
        ui.ActionButton(transform, new Rect(785, 588, 405, 44), "VOLVER AL ACCESO", UIManager.Steel, ui.ShowStartScreen);
    }

    void SelectRole(bool value)
    {
        blackHat = value;
        role.text = value ? "Rol: Black Hat" : "Rol: Analista SOC";
    }

    internal void ClearAdditionalPlayers()
    {
        additionalPlayers.Clear();
        SelectRole(false);
    }

    internal void RefreshLocalCrew()
    {
        foreach (Transform row in operatorListContainer)
        {
            row.gameObject.SetActive(false);
            Destroy(row.gameObject);
        }
        displayedPlayers = 0;
        usedColors.Clear();
        AddRow(ui.PlayerName + "  ·  Tú", UIManager.Palette[ui.ColorIndex]);
        for (int i = 0; i < UIManager.BotNames.Length; i++)
            AddRow(UIManager.BotNames[i] + "  ·  Bot", UIManager.Palette[ui.BotColor(i)]);
        foreach (var entry in additionalPlayers)
            AddRow(entry.name, entry.color);

        btnStartGame.interactable = ui.ColorConfirmed;
        readiness.color = ui.ColorConfirmed ? UIManager.Green : UIManager.Muted;
        readiness.text = ui.ColorConfirmed ? "Traje confirmado · " + UIManager.PaletteNames[ui.ColorIndex] : "Elige un color de traje para activar el inicio.";
    }

    internal bool HasAdditionalColor(Color32 candidate)
    {
        foreach (var entry in additionalPlayers)
            if (entry.color.Equals(candidate)) return true;
        return false;
    }

    public void AddPlayer(string playerName, Color playerColor)
    {
        Color32 color = playerColor;
        color.a = 255;
        if (ui == null || string.IsNullOrEmpty(ui.PlayerName) || string.IsNullOrWhiteSpace(playerName)
            || additionalPlayers.Count >= 2 || usedColors.Contains(color)) return;
        string displayName = playerName.Trim();
        additionalPlayers.Add((displayName, color));
        AddRow(displayName, color);
    }

    void AddRow(string playerName, Color32 color)
    {
        RectTransform rect;
        if (operatorRowPrefab != null)
            rect = (RectTransform)Instantiate(operatorRowPrefab, operatorListContainer, false).transform;
        else
            rect = ui.Region(operatorListContainer, "Operador", new Rect(0, 0, 627, 44));

        rect.anchoredPosition = new Vector2(-313.5f, 192 - displayedPlayers * 48);
        rect.gameObject.name = playerName;
        ui.Surface(rect, new Rect(0, 0, 627, 44), UIManager.Steel);
        ui.Avatar(rect, new Rect(10, 2, 41, 41), color);
        ui.Text(rect, new Rect(63, 0, 553, 44), playerName, 22, UIManager.TextColor);
        rect.gameObject.SetActive(true);
        usedColors.Add(color);
        displayedPlayers++;
    }
}
