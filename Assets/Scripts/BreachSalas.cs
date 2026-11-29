using UnityEngine;
using UnityEngine.SceneManagement;

public partial class BreachGame
{
    static readonly string[] escenasSalas = { "ModuloOperaciones", "ModuloBaseDatos", "ModuloFirewall", "ModuloAutenticacion", "ModuloEnergia", "ModuloMonitoreo" };
    static readonly string[] nombresSalas = { "OPERACIONES", "BASE DE DATOS", "FIREWALL", "AUTENTICACIÓN", "ENERGÍA Y RED", "MONITOREO" };
    static readonly Vector2 puertaSala = new Vector2(500, 535);
    int salaPendiente = -1;
    bool selectorSalas;
    BreachModulo moduloActual;

    static int SalaDelNodo(int nodo) { return nodo + 1; }
    static int NodoDeSala(int sala) { return sala >= 1 && sala <= 4 ? sala - 1 : -1; }
    static string NombreSala(int sala) { return sala >= 0 && sala < nombresSalas.Length ? nombresSalas[sala] : "SALA"; }

    void SolicitarSala(int destino)
    {
        if (destino < 0 || destino >= escenasSalas.Length) return;
        selectorSalas = false;
        salaPendiente = destino;
    }

    bool ProcesarCambioDeSala()
    {
        if (salaPendiente < 0) return false;
        int destino = salaPendiente;
        salaPendiente = -1;
        if (!Application.CanStreamedLevelBeLoaded(escenasSalas[destino]))
        {
            Notify("No se encuentra la escena " + escenasSalas[destino] + ".", 6);
            return false;
        }
        SceneManager.LoadScene(escenasSalas[destino], LoadSceneMode.Single);
        moduloActual = FindAnyObjectByType<BreachModulo>();
        player.sala = destino;
        player.pos = new Vector2(500, 450);
        Notify("SALA: " + NombreSala(destino), 3);
        return true;
    }

    void DibujarSalaActual()
    {
        if (moduloActual == null || moduloActual.indice != player.sala)
            moduloActual = FindAnyObjectByType<BreachModulo>();
        Texture2D fondo = moduloActual != null ? moduloActual.fondo : null;
        int nodo = NodoDeSala(player.sala);
        if (moduloActual != null && nodo >= 0 && nodes[nodo].down && moduloActual.fondoCaido != null)
            fondo = moduloActual.fondoCaido;
        if (fondo != null) GUI.DrawTexture(new Rect(0, 0, 1000, 620), fondo, ScaleMode.StretchToFill);
        else DrawRect(new Rect(0, 0, 1000, 620), new Color(.025f, .055f, .1f));
        Text(new Rect(30, 25, 400, 35), NombreSala(player.sala), label);
    }

    void DibujarSelectorSalas()
    {
        DrawRect(new Rect(0, 0, 1280, 720), new Color(0, 0, 0, .8f));
        Marco(new Rect(300, 120, 680, 470), colorCian, 2);
        Text(new Rect(335, 150, 610, 45), "SELECCIONA UN MÓDULO", title);
        Text(new Rect(335, 205, 610, 40), "Los operadores de otras salas no son visibles.", small);
        for (int i = 0; i < escenasSalas.Length; i++)
        {
            int x = 335 + (i % 2) * 305;
            int y = 255 + (i / 2) * 75;
            if (i == player.sala) Text(new Rect(x, y, 270, 50), NombreSala(i) + " (ACTUAL)", center);
            else if (Btn(new Rect(x, y, 270, 50), NombreSala(i))) SolicitarSala(i);
        }
        if (Btn(new Rect(465, 515, 350, 42), "CANCELAR")) selectorSalas = false;
    }
}
