// Codigo conservado del prototipo 2D; la version 3D usa sus propias implementaciones.
#if BREACH_PROTOTIPO_2D
using UnityEngine;
using UnityEngine.SceneManagement;

public partial class BreachGame
{
    static readonly string[] escenasSalas = { "ModuloOperaciones", "ModuloBaseDatos", "ModuloFirewall", "ModuloAutenticacion", "ModuloEnergia", "ModuloMonitoreo" };
    static readonly string[] nombresSalas = { "OPERACIONES", "BASE DE DATOS", "FIREWALL", "AUTENTICACIÓN", "ENERGÍA Y RED", "MONITOREO" };
    Vector2 puertaSala = new Vector2(500, 535);
    Vector2 puntoReunion = new Vector2(460, 300);
    int salaPendiente = -1;
    bool selectorSalas;
    BreachModulo moduloActual;
    SpriteRenderer fondoEscena;
    Transform puertaEscena, consolaEscena, reunionEscena;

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
        moduloActual = null; fondoEscena = null; puertaEscena=null; consolaEscena=null; reunionEscena=null;
        player.sala = destino;
        player.pos = new Vector2(500, 450);
        Notify("SALA: " + NombreSala(destino), 3);
        return true;
    }

    bool PrepararVistaSala()
    {
        if (player == null) return false;
        if (moduloActual == null || moduloActual.indice != player.sala) {
            moduloActual = FindAnyObjectByType<BreachModulo>();
            fondoEscena = null; puertaEscena=null; consolaEscena=null; reunionEscena=null;
        }
        if (moduloActual == null || moduloActual.indice != player.sala) return false;
        if (fondoEscena == null) {
            foreach (GameObject raiz in moduloActual.gameObject.scene.GetRootGameObjects()) {
                if (raiz.name == "FondoModulo") fondoEscena = raiz.GetComponent<SpriteRenderer>();
                else if (raiz.name == "PuntoPuerta") puertaEscena=raiz.transform;
                else if (raiz.name == "PuntoConsola") consolaEscena=raiz.transform;
                else if (raiz.name == "PuntoReunion") reunionEscena=raiz.transform;
            }
        }
        if (puertaEscena != null) puertaSala=CoordenadaInterfaz(puertaEscena.position);
        if (reunionEscena != null) puntoReunion=CoordenadaInterfaz(reunionEscena.position);
        int indiceNodo=NodoDeSala(player.sala);
        if (consolaEscena != null && indiceNodo>=0 && indiceNodo<nodes.Count) nodes[indiceNodo].pos=CoordenadaInterfaz(consolaEscena.position);
        Camera camara = Camera.main;
        if (fondoEscena == null || fondoEscena.sprite == null || !fondoEscena.enabled || camara == null) return false;
        float escala=Mathf.Min(Screen.width/1280f,Screen.height/720f);
        if (escala <= 0) return false;
        float margenX=(Screen.width-1280*escala)/2f;
        float margenY=(Screen.height-720*escala)/2f;
        camara.rect=new Rect((margenX+10*escala)/Screen.width,(margenY+30*escala)/Screen.height,1000*escala/Screen.width,620*escala/Screen.height);
        camara.orthographic=true; camara.orthographicSize=3.1f;
        return true;
    }

    static Vector2 CoordenadaInterfaz(Vector3 posicion)
    {
        return new Vector2((posicion.x+5f)*100f,(3.1f-posicion.y)*100f);
    }

    void DibujarSalaActual()
    {
        bool fondoNativo=PrepararVistaSala();
        Texture2D fondo = moduloActual != null ? moduloActual.fondo : null;
        int nodo = NodoDeSala(player.sala);
        bool mostrarCaida=moduloActual != null && nodo >= 0 && nodes[nodo].down && moduloActual.fondoCaido != null;
        if (mostrarCaida) fondo=moduloActual.fondoCaido;
        if (fondo != null && (!fondoNativo || mostrarCaida)) GUI.DrawTexture(new Rect(0, 0, 1000, 620), fondo, ScaleMode.StretchToFill);
        else if (!fondoNativo) DrawRect(new Rect(0, 0, 1000, 620), new Color(.025f, .055f, .1f));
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
#endif
