using UnityEngine;

// Pantallas de presentación para el prototipo local. No manejan credenciales reales.
public partial class BreachGame
{
    string nombreOperador = "NOVA";
    bool elegirBlackHat;
    Texture2D texturaCirculo;
    readonly Color colorFondo = new Color(.018f, .035f, .075f);
    readonly Color colorPanel = new Color(.035f, .085f, .14f);
    readonly Color colorCian = new Color(.12f, .78f, .9f);
    readonly Color colorVerde = new Color(.28f, .95f, .68f);
    readonly Color colorRojo = new Color(.98f, .22f, .36f);

    void Marco(Rect zona, Color color, float grosor = 2)
    {
        DrawRect(zona, colorPanel);
        DrawRect(new Rect(zona.x, zona.y, zona.width, grosor), color);
        DrawRect(new Rect(zona.x, zona.yMax - grosor, zona.width, grosor), color);
        DrawRect(new Rect(zona.x, zona.y, grosor, zona.height), color);
        DrawRect(new Rect(zona.xMax - grosor, zona.y, grosor, zona.height), color);
    }

    void Encabezado(string titulo, string subtitulo)
    {
        DrawRect(new Rect(0, 0, 1280, 720), colorFondo);
        for (int x = 32; x < 1280; x += 32) DrawRect(new Rect(x, 0, 1, 720), new Color(.06f, .12f, .17f, .22f));
        for (int y = 32; y < 720; y += 32) DrawRect(new Rect(0, y, 1280, 1), new Color(.06f, .12f, .17f, .22f));
        Marco(new Rect(65, 55, 1150, 44), colorCian, 1);
        Text(new Rect(82, 63, 1000, 32), titulo, label);
        Text(new Rect(66, 105, 1100, 26), subtitulo, small);
    }

    void Circulo(Rect zona, Color color)
    {
        if (texturaCirculo == null)
        {
            texturaCirculo = new Texture2D(64, 64);
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float distancia = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
                texturaCirculo.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(32 - distancia)));
            }
            texturaCirculo.Apply();
        }
        Color anterior = GUI.color; GUI.color = color; GUI.DrawTexture(zona, texturaCirculo); GUI.color = anterior;
    }

    void Avatar(float x, float y, float tamano, Color color, bool infiltrado = false)
    {
        Circulo(new Rect(x + tamano*.16f, y + tamano*.05f, tamano*.68f, tamano*.68f), Color.black);
        Circulo(new Rect(x + tamano*.2f, y + tamano*.09f, tamano*.6f, tamano*.6f), color);
        DrawRect(new Rect(x + tamano*.26f, y + tamano*.58f, tamano*.48f, tamano*.30f), Color.black);
        DrawRect(new Rect(x + tamano*.30f, y + tamano*.61f, tamano*.40f, tamano*.23f), color);
        Circulo(new Rect(x + tamano*.24f, y + tamano*.31f, tamano*.52f, tamano*.28f), Color.black);
        Circulo(new Rect(x + tamano*.29f, y + tamano*.34f, tamano*.42f, tamano*.22f), infiltrado ? colorRojo : colorCian);
        Circulo(new Rect(x + tamano*.37f, y + tamano*.40f, tamano*.07f, tamano*.07f), Color.white);
        Circulo(new Rect(x + tamano*.56f, y + tamano*.40f, tamano*.07f, tamano*.07f), Color.white);
        DrawRect(new Rect(x + tamano*.29f, y + tamano*.83f, tamano*.15f, tamano*.10f), Color.black);
        DrawRect(new Rect(x + tamano*.56f, y + tamano*.83f, tamano*.15f, tamano*.10f), Color.black);
    }

    bool BotonColor(Rect zona, string texto, Color color)
    {
        DrawRect(zona, color);
        GUIStyle estilo = new GUIStyle(center) { fontSize = 14, normal = { textColor = colorFondo } };
        if (GUI.Button(zona, texto, estilo)) return true;
        return false;
    }

    void DibujarAcceso()
    {
        Encabezado("ACCESO AL SISTEMA", "BREACH · PROTOCOLO CERO");
        Marco(new Rect(430, 155, 420, 475), colorCian);
        Text(new Rect(455, 172, 350, 35), "INICIAR SESIÓN", label);
        Avatar(580, 213, 120, new Color(.85f, .94f, .94f));
        Text(new Rect(475, 355, 300, 25), "OPERADOR", small);
        nombreOperador = GUI.TextField(new Rect(475, 383, 330, 36), nombreOperador, 16);
        Text(new Rect(475, 435, 325, 55), "Acceso local de demostración. No requiere contraseña ni crea una cuenta.", small);
        if (BotonColor(new Rect(475, 515, 330, 48), "ENTRAR AL SISTEMA", colorVerde))
        {
            nombreOperador = nombreOperador.Trim();
            if (nombreOperador.Length == 0) nombreOperador = "NOVA";
            phase = Phase.Sala;
        }
        Text(new Rect(450, 650, 500, 30), "PROTOTIPO LOCAL · SIN CONEXIÓN", small);
    }

    void DibujarSala()
    {
        Encabezado("SALA DE ESPERA", "Partida local · 6 operadores · 1 Black Hat");
        Marco(new Rect(65, 150, 325, 460), colorCian, 1);
        Marco(new Rect(410, 150, 520, 460), colorCian, 1);
        Marco(new Rect(950, 150, 265, 460), colorCian, 1);
        Text(new Rect(82, 168, 280, 30), "OPERADORES CONECTADOS", label);
        Text(new Rect(430, 168, 450, 30), "AVATARES DE LA SALA", label);
        Text(new Rect(970, 168, 210, 30), "CONFIGURACIÓN", small);
        for (int i = 0; i < 6; i++)
        {
            string nombre = i == 0 ? nombreOperador.ToUpperInvariant() : names[i];
            DrawRect(new Rect(82, 210 + i*55, 290, 45), new Color(.065f,.13f,.18f));
            Avatar(87, 211 + i*55, 40, colors[i], i == 5);
            Text(new Rect(135, 222 + i*55, 140, 25), nombre, small);
            Text(new Rect(300, 222 + i*55, 65, 25), "LISTO", small);
            int columna = i % 3, fila = i / 3;
            Avatar(448 + columna*155, 220 + fila*170, 105, colors[i], i == 5);
            Text(new Rect(445 + columna*155, 325 + fila*170, 125, 26), nombre, center);
        }
        Text(new Rect(975, 230, 220, 130), "MODO DE PRUEBA\nLOCAL CON BOTS\n\nJUGADORES\n6 / 8\n\nBLACK HATS\n1", small);
        elegirBlackHat = GUI.Toggle(new Rect(975, 395, 205, 45), elegirBlackHat, " Jugar como Black Hat");
        if (BotonColor(new Rect(970, 520, 220, 45), "INICIAR PARTIDA", colorVerde))
        {
            StartGame(elegirBlackHat); player.name = nombreOperador.ToUpperInvariant(); phase = Phase.Rol;
        }
        if (Btn(new Rect(65, 635, 150, 40), "VOLVER")) phase = Phase.Menu;
        Text(new Rect(970, 630, 220, 30), "6 / 6 LISTOS", small);
    }

    void DibujarRol()
    {
        Encabezado("ASIGNACIÓN DE ROL", "Tu misión es secreta. Protege o compromete la infraestructura.");
        Color acento = playerBlackhat ? colorRojo : colorCian;
        Marco(new Rect(150, 165, 760, 420), acento);
        Marco(new Rect(955, 165, 245, 300), playerBlackhat ? colorCian : colorRojo, 1);
        Text(new Rect(270, 190, 600, 50), playerBlackhat ? "ERES BLACK HAT" : "ERES ANALISTA SOC", title);
        Avatar(190, 260, 245, playerBlackhat ? colorRojo : new Color(.88f,.95f,.95f), playerBlackhat);
        Text(new Rect(490, 285, 360, 165), playerBlackhat ? "MISIÓN: SABOTEAR\n\n» Derribar nodos\n» Confundir al equipo\n» Evitar ser descubierto" : "MISIÓN: DEFENDER\n\n» Completar auditorías\n» Reparar nodos caídos\n» Identificar infiltrados", label);
        Text(new Rect(490, 475, 360, 40), playerBlackhat ? "IDENTIDAD Y ACCIONES OCULTAS" : "NODO ASIGNADO: " + nodes[player.node].name, small);
        Text(new Rect(980, 185, 200, 30), "ROL OCULTO", label);
        Avatar(1000, 235, 150, playerBlackhat ? colors[0] : colorRojo, !playerBlackhat);
        if (BotonColor(new Rect(425, 625, 430, 48), "COMENZAR OPERACIONES", colorVerde)) phase = Phase.Playing;
    }
}
