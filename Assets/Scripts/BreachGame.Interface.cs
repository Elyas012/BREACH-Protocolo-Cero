using UnityEngine;

public partial class BreachGame
{
    int lastRepairFrame = -1;
    const float RepairDuration = 12f;

    static Color WithOpacity(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }

    void NeonFrame(Rect bounds, Color accent, bool glow = true)
    {
        if (glow)
        {
            DrawRect(new Rect(bounds.x - 5, bounds.y - 5, bounds.width + 10, bounds.height + 10), WithOpacity(accent, .10f));
            DrawRect(new Rect(bounds.x - 2, bounds.y - 2, bounds.width + 4, bounds.height + 4), WithOpacity(accent, .23f));
        }
        DrawRect(bounds, glow ? accent : Color.Lerp(panel, accent, .36f));
        DrawRect(new Rect(bounds.x + 2, bounds.y + 2, bounds.width - 4, bounds.height - 4), panel);
    }

    void ProgressBar(Rect bounds, float progress, Color accent)
    {
        DrawRect(bounds, line);
        if (progress > 0)
            DrawRect(new Rect(bounds.x, bounds.y, bounds.width * Mathf.Clamp01(progress), bounds.height), accent);
    }

    bool Btn(Rect bounds, string caption, Color? accent = null, bool alignLeft = false)
    {
        bool hovered = bounds.Contains(Event.current.mousePosition);
        Color tint = accent ?? cyan;
        NeonFrame(bounds, tint, false);
        if (hovered)
            DrawRect(new Rect(bounds.x + 2, bounds.y + 2, bounds.width - 4, bounds.height - 4), Color.Lerp(panel, tint, .19f));
        Rect textBounds = alignLeft ? new Rect(bounds.x + 12, bounds.y + 10, bounds.width - 24, bounds.height - 12) : bounds;
        Text(textBounds, caption, alignLeft ? label : center);
        return GUI.Button(bounds, GUIContent.none, GUIStyle.none);
    }

    void DrawTask()
    {
        Node station = nodes[selectedNode];
        Color accent = station.color;
        DrawRect(new Rect(0, 0, 1280, 720), new Color(.013f, .026f, .047f, .74f));
        NeonFrame(new Rect(245, 80, 790, 560), accent);
        DrawRect(new Rect(247, 82, 786, 62), Color.Lerp(panel, accent, .13f));
        DrawRect(new Rect(277, 106, 10, 10), accent);
        Text(new Rect(300, 94, 385, 38), station.name);
        Text(new Rect(781, 94, 222, 34), "AUDITORÍA   " + station.tasks + " / 3", muted);
        ProgressBar(new Rect(784, 123, 207, 4), station.tasks / 3f, accent);

        if (station.down)
            DrawRepair(station);
        else
            DrawMinigame(station);

        if (phase == Phase.Task && Btn(new Rect(810, 568, 180, 42), "CERRAR  [ESC]", accent))
            phase = Phase.Playing;
    }

    void DrawRepair(Node station)
    {
        Color accent = station.color;
        Text(new Rect(277, 159, 727, 49), "Reinicio de emergencia", title);
        Text(new Rect(280, 218, 715, 55), "Mantén pulsado el botón para restaurar el servicio.", label);

        Text(new Rect(280, 568, 502, 51), "Restaurar un nodo permite que el equipo vuelva a usar el servicio.", muted);
        var hold = new Rect(280, 300, 720, 65);
        NeonFrame(hold, accent, false);
        Text(hold, "MANTENER PARA REINICIAR", center);
        bool held = GUI.RepeatButton(hold, GUIContent.none, GUIStyle.none);
        ProgressBar(new Rect(280, 392, 720, 10), station.repair / RepairDuration, accent);
        Text(new Rect(278, 412, 500, 37), Mathf.FloorToInt(station.repair) + " / " + RepairDuration + " s", muted);
        if (Event.current.type != EventType.Repaint || lastRepairFrame == Time.frameCount) return;

        lastRepairFrame = Time.frameCount;
        station.repair = Mathf.Clamp(station.repair + Time.deltaTime * (held ? 1f : -.3f), 0f, RepairDuration);
        if (station.repair < RepairDuration) return;

        station.down = false;
        phase = Phase.Playing;
        Notify(station.name + " restaurado.");
    }
}
