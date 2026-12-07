using System;
using System.Text;
using UnityEngine;

public partial class BreachGame
{
    enum Minigame { Sql, Packets, Tls, Logs, Hash, TwoFactor }

    static readonly Minigame[,] StationMinigames =
    {
        { Minigame.Sql, Minigame.Hash, Minigame.Sql },
        { Minigame.Packets, Minigame.Tls, Minigame.Packets },
        { Minigame.TwoFactor, Minigame.Tls, Minigame.TwoFactor },
        { Minigame.Logs, Minigame.Hash, Minigame.Logs }
    };
    static readonly string[] MinigameTitles =
    {
        "Blindaje SQL", "Escudo de paquetes", "Emparejamiento TLS",
        "Caza de intrusos", "Verificación SHA-256", "Autenticación 2FA"
    };
    static readonly string[] SecurityLessons =
    {
        "Separar los datos de las instrucciones evita que una entrada cambie la consulta.",
        "Filtrar el tráfico dañino mantiene el servicio disponible para las personas.",
        "Comprobar la huella ayuda a confirmar con qué servicio estás hablando.",
        "Los registros ayudan a detectar intentos sospechosos antes de que causen daño.",
        "Si cambia la huella, la copia puede estar dañada o haber sido alterada.",
        "El segundo factor protege la cuenta incluso si alguien descubre la clave."
    };
    static readonly string[] MatchCodes = { "7A:2F", "D4:91", "C8:35" };
    static readonly Color[] WireColors =
    {
        new Color(.28f, .93f, 1f), new Color(.92f, .52f, 1f), new Color(1f, .76f, .32f)
    };
    static readonly string[] SafeEvents =
    {
        "LOGIN_OK       Sesión del operador",
        "READ_EVENT     Consulta autorizada",
        "HEALTH_OK      Nodo disponible",
        "BACKUP_DONE    Copia programada",
        "TOKEN_OK       Segundo factor verificado"
    };

    const int PacketCount = 14;
    const int PacketGoal = 7;
    readonly int[] slotOrder = new int[3];
    readonly bool[] connections = new bool[3];
    readonly bool[] resolvedPackets = new bool[PacketCount];
    Minigame activeMinigame;
    int selectedPiece, anomalousRow, selectedRow, saturation, blockedPackets, tokenStep;
    string gameFeedback, referenceHash, observedHash, demoPassword, demoToken, digits;
    float minigameTime, tokenIssuedAt, logScrollTime;
    bool gameFailed, logHovered;

    void StartMinigame(int taskIndex)
    {
        activeMinigame = StationMinigames[selectedNode, taskIndex];
        Array.Clear(connections, 0, connections.Length);
        Array.Clear(resolvedPackets, 0, resolvedPackets.Length);
        for (int i = 0; i < slotOrder.Length; i++) slotOrder[i] = i;
        for (int i = slotOrder.Length - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (slotOrder[i], slotOrder[j]) = (slotOrder[j], slotOrder[i]);
        }

        selectedPiece = selectedRow = -1;
        anomalousRow = rng.Next(6);
        minigameTime = logScrollTime = 0;
        logHovered = false;
        saturation = blockedPackets = tokenStep = 0;
        gameFeedback = digits = "";
        gameFailed = false;

        if (activeMinigame == Minigame.Hash)
        {
            const string hex = "0123456789ABCDEF";
            var sample = new StringBuilder(64);
            for (int i = 0; i < 64; i++) sample.Append(hex[rng.Next(hex.Length)]);
            referenceHash = sample.ToString();
            if (rng.Next(2) == 0)
            {
                int index = rng.Next(sample.Length);
                sample[index] = hex[(hex.IndexOf(sample[index]) + rng.Next(1, 16)) % 16];
            }
            observedHash = sample.ToString();
        }

        if (activeMinigame == Minigame.TwoFactor)
        {
            demoPassword = rng.Next(1000, 10000).ToString();
            IssueToken();
        }
    }

    void IssueToken()
    {
        demoToken = rng.Next(1000, 10000).ToString();
        tokenIssuedAt = minigameTime;
    }

    void TickMinigame(float dt)
    {
        if (gameFailed) return;
        minigameTime += dt;
        if (activeMinigame == Minigame.Logs && !logHovered && selectedRow < 0)
            logScrollTime += dt;
        if (activeMinigame == Minigame.TwoFactor && tokenStep == 1 && minigameTime - tokenIssuedAt >= 15)
        {
            IssueToken();
            digits = "";
            gameFeedback = "El token cambió. Introduce el código nuevo.";
        }

        if (activeMinigame != Minigame.Packets) return;
        for (int i = 0; i < PacketCount; i++)
        {
            if (resolvedPackets[i] || PacketProgress(i) < 1) continue;
            resolvedPackets[i] = true;
            if (ThreatPacket(i)) saturation++;
        }
        if (saturation >= 4 || minigameTime >= (PacketCount - 1) * .48f + 2.9f)
        {
            gameFailed = true;
            gameFeedback = saturation >= 4 ? "Núcleo saturado." : "Faltaron paquetes por bloquear.";
        }
    }

    void CompleteMinigame(Node station)
    {
        if (phase != Phase.Task || station.down || station.tasks >= 3) return;
        station.tasks++;
        tasksDone++;
        phase = Phase.Playing;
        Notify(station.name + " · " + MinigameTitles[(int)activeMinigame] + " completado.", 6);
        CheckWin();
    }

    void DrawMinigame(Node station)
    {
        Text(new Rect(277, 154, 727, 46), MinigameTitles[(int)activeMinigame], title);
        switch (activeMinigame)
        {
            case Minigame.Sql: DrawSql(station); break;
            case Minigame.Packets: DrawPackets(station); break;
            case Minigame.Tls: DrawTls(station); break;
            case Minigame.Logs: DrawLogs(station); break;
            case Minigame.Hash: DrawHash(station); break;
            case Minigame.TwoFactor: DrawTwoFactor(station); break;
        }
        Text(new Rect(280, 568, 502, 51), SecurityLessons[(int)activeMinigame], muted);
        if (!string.IsNullOrEmpty(gameFeedback))
            Text(new Rect(280, 531, 710, 32), gameFeedback, muted);
    }

    void DrawSql(Node station)
    {
        Text(new Rect(280, 206, 720, 32), "Arrastra cada parámetro hasta el campo correspondiente.", label);
        DrawRect(new Rect(280, 248, 720, 125), background);
        Text(new Rect(298, 254, 682, 31), station.tasks == 0
            ? "SELECT cuenta FROM vista_segura WHERE …"
            : "SELECT permiso FROM vista_segura WHERE …", label);

        string[] fields = { "usuario", "clave" };
        Rect[] targets = { new Rect(312, 295, 292, 56), new Rect(651, 295, 292, 56) };
        Rect[] sources = { new Rect(367, 411, 206, 56), new Rect(707, 411, 206, 56) };
        Event mouse = Event.current;
        for (int i = 0; i < fields.Length; i++)
        {
            NeonFrame(targets[i], connections[i] ? cyan : red, false);
            Text(targets[i], fields[i] + " = " + (connections[i] ? "@" + fields[i] : "[entrada directa]"), center);
            int piece = (i + slotOrder[0]) % fields.Length;
            if (connections[piece] || selectedPiece == piece) continue;
            NeonFrame(sources[i], cyan, false);
            Text(sources[i], "@" + fields[piece], center);
            if (mouse.type == EventType.MouseDown && mouse.button == 0 && sources[i].Contains(mouse.mousePosition))
            {
                selectedPiece = piece;
                mouse.Use();
            }
        }

        if (selectedPiece < 0) return;
        Vector2 cursor = mouse.mousePosition;
        Rect drag = new Rect(cursor.x - 76, cursor.y - 21, 152, 42);
        NeonFrame(drag, cyan);
        Text(drag, "@" + fields[selectedPiece], center);
        if (mouse.type != EventType.MouseUp || mouse.button != 0) return;
        if (targets[selectedPiece].Contains(cursor))
        {
            connections[selectedPiece] = true;
            gameFeedback = "";
        }
        else
        {
            gameFeedback = "Une el parámetro con el campo del mismo nombre.";
        }
        selectedPiece = -1;
        mouse.Use();
        if (connections[0] && connections[1]) CompleteMinigame(station);
    }

    float PacketProgress(int index) => (minigameTime - index * .48f) / 2.9f;
    bool ThreatPacket(int index) => (index + slotOrder[0]) % 4 != 1;

    void DrawPackets(Node station)
    {
        Text(new Rect(280, 206, 720, 32), "Bloquea los paquetes rojos antes de que lleguen al núcleo.", label);
        Text(new Rect(280, 245, 330, 28), "Bloqueados  " + blockedPackets + " / " + PacketGoal, muted);
        Text(new Rect(675, 245, 310, 28), "Saturación  " + saturation + " / 4", muted);
        ProgressBar(new Rect(680, 272, 300, 6), saturation / 4f, red);

        for (int lane = 0; lane < 3; lane++)
            DrawRect(new Rect(290, 323 + lane * 70, 660, 2), line);
        NeonFrame(new Rect(943, 298, 49, 192), station.color, false);
        Text(new Rect(942, 363, 51, 54), "NODO", small);

        if (gameFailed)
        {
            if (Btn(new Rect(475, 374, 330, 58), "REINTENTAR", station.color))
                StartMinigame(station.tasks);
            return;
        }

        for (int i = PacketCount - 1; i >= 0; i--)
        {
            float progress = PacketProgress(i);
            if (resolvedPackets[i] || progress < 0 || progress >= 1) continue;
            bool threat = ThreatPacket(i);
            Rect packet = new Rect(294 + progress * 602, 301 + (i % 3) * 70, 48, 43);
            NeonFrame(packet, threat ? red : Stations[0].accent);
            Text(packet, threat ? "!" : "+", center);
            Event current = Event.current;
            if (current.type != EventType.MouseDown || current.button != 0 || !packet.Contains(current.mousePosition)) continue;
            current.Use();
            resolvedPackets[i] = true;
            if (threat)
            {
                blockedPackets++;
                if (blockedPackets >= PacketGoal)
                {
                    CompleteMinigame(station);
                    return;
                }
            }
            else
            {
                saturation++;
                gameFeedback = "Se bloqueó tráfico legítimo. Prioriza los paquetes marcados con !.";
            }
        }
    }

    static Vector2 TlsPort(bool output, int row)
    {
        return new Vector2(output ? 511 : 757, 302 + row * 72);
    }

    void DrawTls(Node station)
    {
        Text(new Rect(280, 206, 720, 32), "Pulsa un punto de salida y luego el punto de entrada de la misma huella.", label);
        Text(new Rect(289, 240, 250, 30), "CERTIFICADOS", muted);
        Text(new Rect(769, 240, 240, 30), "HUELLAS REGISTRADAS", muted);

        for (int i = 0; i < MatchCodes.Length; i++)
        {
            if (connections[i])
                Wire(TlsPort(true, i), TlsPort(false, Array.IndexOf(slotOrder, i)), WireColors[i]);
        }

        for (int i = 0; i < MatchCodes.Length; i++)
        {
            float y = 278 + i * 72;
            int target = slotOrder[i];
            Rect certificate = new Rect(290, y, 198, 48);
            Rect fingerprint = new Rect(780, y, 200, 48);
            NeonFrame(certificate, WireColors[i], false);
            NeonFrame(fingerprint, WireColors[target], false);
            Text(certificate, MatchCodes[i], center);
            Text(fingerprint, MatchCodes[target], center);

            if (DrawTlsPort(TlsPort(true, i), WireColors[i], connections[i], selectedPiece == i))
            {
                selectedPiece = selectedPiece == i ? -1 : i;
                gameFeedback = "";
            }

            if (!DrawTlsPort(TlsPort(false, i), WireColors[target], connections[target], false) || selectedPiece < 0)
                continue;
            if (selectedPiece != target)
            {
                gameFeedback = "Estos puntos tienen huellas distintas.";
                continue;
            }

            connections[target] = true;
            selectedPiece = -1;
            gameFeedback = "";
            if (connections[0] && connections[1] && connections[2])
            {
                CompleteMinigame(station);
                return;
            }
        }
    }

    bool DrawTlsPort(Vector2 position, Color color, bool connected, bool selected)
    {
        var hit = new Rect(position.x - 21, position.y - 21, 42, 42);
        bool highlight = selected || (!connected && hit.Contains(Event.current.mousePosition));
        if (highlight)
            DrawRect(new Rect(position.x - 13, position.y - 13, 26, 26), WithOpacity(color, .24f));
        DrawRect(new Rect(position.x - 8, position.y - 8, 16, 16), color);
        if (!connected && !selected)
            DrawRect(new Rect(position.x - 4, position.y - 4, 8, 8), panel);

        bool clicked = GUI.Button(hit, GUIContent.none, GUIStyle.none);
        return clicked && !connected;
    }

    void Wire(Vector2 from, Vector2 to, Color color)
    {
        if (Event.current.type != EventType.Repaint) return;
        Vector2 direction = to - from;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Matrix4x4 old = GUI.matrix;
        // Los extremos están en coordenadas del panel y comparten su escala y desplazamiento.
        GUI.matrix = old * Matrix4x4.TRS(from, Quaternion.Euler(0, 0, angle), Vector3.one);
        DrawRect(new Rect(0, -3, direction.magnitude, 6), WithOpacity(color, .24f));
        DrawRect(new Rect(0, -1, direction.magnitude, 2), color);
        GUI.matrix = old;
    }

    void DrawLogs(Node station)
    {
        Text(new Rect(280, 206, 720, 32), "Selecciona el evento anómalo y bloquea su origen en la simulación.", label);
        Rect feed = new Rect(280, 251, 720, 218);
        logHovered = feed.Contains(Event.current.mousePosition);
        DrawRect(feed, background);
        GUI.BeginGroup(feed);
        const int rowHeight = 36;
        // La lista se congela cuando el cursor entra, para que se pueda seleccionar con precisión.
        float scroll = logScrollTime * 27f;
        int first = Mathf.FloorToInt(scroll / rowHeight) % 6;
        float offset = scroll % rowHeight;
        for (int row = 0; row <= 6; row++)
        {
            int entry = (first + row) % 6;
            bool anomaly = entry == anomalousRow;
            string caption = anomaly ? "FAILED_LOGIN ×50    203.0.113.42" : SafeEvents[entry < anomalousRow ? entry : entry - 1];
            if (Btn(new Rect(6, 2 + row * rowHeight - offset, 708, 33), caption,
                entry == selectedRow ? station.color : anomaly ? red : line, true))
                selectedRow = entry;
        }
        GUI.EndGroup();

        if (Btn(new Rect(280, 481, 223, 42), "BLOQUEAR IP", station.color))
        {
            if (selectedRow == anomalousRow)
                CompleteMinigame(station);
            else
                gameFeedback = "Busca la ráfaga de intentos fallidos en el registro.";
        }
    }

    void DrawHash(Node station)
    {
        Text(new Rect(280, 206, 720, 32), "Compara las dos huellas. Una sola diferencia invalida la copia.", label);
        DrawHashCard(new Rect(280, 250, 720, 88), "HUELLA DE REFERENCIA", referenceHash, station.color);
        DrawHashCard(new Rect(280, 347, 720, 88), "HUELLA DE LA COPIA", observedHash, station.color);
        bool same = referenceHash == observedHash;
        bool validate = Btn(new Rect(280, 467, 351, 48), "VALIDAR", station.color);
        bool quarantine = Btn(new Rect(649, 467, 351, 48), "CUARENTENA", station.color);
        if (!validate && !quarantine) return;
        if (validate == same)
            CompleteMinigame(station);
        else
            gameFeedback = "Revisa los dos renglones carácter por carácter.";
    }

    void DrawHashCard(Rect rect, string caption, string hash, Color accent)
    {
        NeonFrame(rect, accent, false);
        Text(new Rect(rect.x + 14, rect.y + 4, rect.width - 28, 27), caption, muted);
        for (int i = 0; i < 16; i++)
        {
            int offset = i * 4;
            Text(new Rect(rect.x + 18 + (i % 8) * 86, rect.y + 30 + (i / 8) * 24, 72, 24),
                hash.Substring(offset, 4), center);
        }
    }

    void DrawTwoFactor(Node station)
    {
        bool token = tokenStep == 1;
        Text(new Rect(280, 206, 720, 32), token ? "2 / 2   Teclea el código vigente del token." : "1 / 2   Teclea la clave de práctica para acceder.", label);
        NeonFrame(new Rect(280, 263, 302, 120), station.color, false);
        Text(new Rect(294, 270, 272, 29), token ? "TOKEN DE PRÁCTICA" : "CLAVE DE PRÁCTICA", muted);
        Text(new Rect(294, 302, 270, 48), token ? demoToken : demoPassword, title);
        if (token)
            ProgressBar(new Rect(298, 363, 260, 6), 1f - (minigameTime - tokenIssuedAt) / 15f, station.color);
        Text(new Rect(295, 413, 280, 45), "ENTRADA   " + (token ? digits : new string('●', digits.Length)), label);

        for (int i = 0; i < 12; i++)
        {
            string caption = i < 9 ? (i + 1).ToString() : i == 9 ? "BORRAR" : i == 10 ? "0" : "ENVIAR";
            if (!Btn(new Rect(617 + (i % 3) * 126, 257 + (i / 3) * 63, 116, 55), caption, station.color)) continue;
            if (i == 9)
            {
                if (digits.Length > 0) digits = digits.Substring(0, digits.Length - 1);
            }
            else if (i == 11)
            {
                if (digits != (token ? demoToken : demoPassword))
                {
                    gameFeedback = "La entrada no coincide. Comprueba los cuatro dígitos.";
                }
                else if (token)
                {
                    CompleteMinigame(station);
                    return;
                }
                else
                {
                    tokenStep = 1;
                    IssueToken();
                    gameFeedback = "";
                }
                digits = "";
            }
            else if (digits.Length < 4)
            {
                digits += caption;
            }
        }
    }
}
