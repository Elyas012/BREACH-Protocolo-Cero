// Codigo conservado del prototipo 2D; la version 3D usa sus propias implementaciones.
#if BREACH_PROTOTIPO_2D
using UnityEngine;

public partial class BreachGame
{
    BreachRecursos recursos;
    AudioSource reproductor;
    int indiceEfecto = -1, nodoEfecto = -1;
    float efectoHasta;

    void CargarRecursos()
    {
        recursos = Resources.Load<BreachRecursos>("BreachRecursos");
        reproductor = gameObject.AddComponent<AudioSource>();
        reproductor.playOnAwake = false;
        reproductor.spatialBlend = 0;
        if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
        if (recursos == null) Debug.LogWarning("No se encontro el catalogo visual BreachRecursos.");
    }

    void ReproducirSonido(int indice)
    {
        if (recursos != null && recursos.sonidos != null && indice >= 0 && indice < recursos.sonidos.Length && recursos.sonidos[indice] != null && reproductor != null)
            reproductor.PlayOneShot(recursos.sonidos[indice], .6f);
    }

    bool DibujarPanelRecurso(Rect zona, Color color)
    {
        if (recursos == null) return false;
        Texture2D textura = color == colorRojo ? recursos.panelRojo : color == colorVerde ? recursos.panelVerde : recursos.panelCian;
        if (textura == null) return false;
        GUI.DrawTexture(zona, textura, ScaleMode.StretchToFill);
        return true;
    }

    bool DibujarBotonRecurso(Rect zona, Color color)
    {
        if (recursos == null) return false;
        Texture2D textura = color == colorRojo ? recursos.botonRojo : color == colorVerde ? recursos.botonVerde : recursos.botonCian;
        if (textura == null) return false;
        GUI.DrawTexture(zona, textura, ScaleMode.StretchToFill);
        return true;
    }

    int IndiceColor(Color color)
    {
        int indice = 0;
        float distancia = .18f;
        for (int i = 0; i < colors.Length; i++)
        {
            float d = Mathf.Pow(color.r-colors[i].r,2) + Mathf.Pow(color.g-colors[i].g,2) + Mathf.Pow(color.b-colors[i].b,2);
            if (d < distancia) { distancia = d; indice = i; }
        }
        return indice;
    }

    void ActualizarDireccion(Actor actor, Vector2 desplazamiento)
    {
        if (desplazamiento.sqrMagnitude < 1f) return;
        actor.direccion = Mathf.Abs(desplazamiento.x) > Mathf.Abs(desplazamiento.y)
            ? (desplazamiento.x < 0 ? 1 : 2) : (desplazamiento.y < 0 ? 3 : 0);
        actor.caminandoHasta = Time.time + .12f;
    }

    void DibujarPersonaje(Rect zona, int indice, Actor actor)
    {
        if (recursos == null || recursos.personajes == null || indice < 0 || indice >= recursos.personajes.Length || recursos.personajes[indice] == null)
        {
            DrawRect(zona, colors[Mathf.Clamp(indice,0,colors.Length-1)]);
            return;
        }
        Texture2D textura = recursos.personajes[indice];
        if (actor != null && !actor.alive)
        {
            Texture2D[] estados = actor == player ? recursos.fantasmas : recursos.eliminados;
            if (estados != null && indice < estados.Length && estados[indice] != null) textura = estados[indice];
            GUI.DrawTexture(zona, textura, ScaleMode.ScaleToFit);
        }
        else if (actor != null && actor.caminandoHasta > Time.time && recursos.caminar != null && indice < recursos.caminar.Length && recursos.caminar[indice] != null)
        {
            int fotograma = Mathf.FloorToInt(Time.time * 7f) % 4;
            GUI.DrawTextureWithTexCoords(zona, recursos.caminar[indice], new Rect(fotograma * .25f, (3-actor.direccion) * .25f, .25f, .25f));
        }
        else GUI.DrawTexture(zona, textura, ScaleMode.ScaleToFit);
    }

    void DibujarCuerpo(Rect zona, int indice)
    {
        if (recursos != null && recursos.eliminados != null && indice >= 0 && indice < recursos.eliminados.Length && recursos.eliminados[indice] != null)
            GUI.DrawTexture(zona, recursos.eliminados[indice], ScaleMode.ScaleToFit);
        else DrawRect(zona, colors[Mathf.Clamp(indice, 0, colors.Length - 1)]);
    }

    void ActivarEfecto(int tipo, int nodo)
    {
        indiceEfecto = tipo;
        nodoEfecto = nodo;
        efectoHasta = Time.time + .8f;
    }

    void DibujarEfecto(int nodo)
    {
        if (nodo != nodoEfecto || Time.time >= efectoHasta || recursos == null || recursos.efectos == null || indiceEfecto < 0 || indiceEfecto >= recursos.efectos.Length || recursos.efectos[indiceEfecto] == null) return;
        int cuadro = Mathf.Clamp(Mathf.FloorToInt((.8f - (efectoHasta - Time.time)) * 5f), 0, 3);
        Vector2 posicion = nodes[nodo].pos;
        GUI.DrawTextureWithTexCoords(new Rect(posicion.x - 35, posicion.y - 35, 70, 70), recursos.efectos[indiceEfecto], new Rect(cuadro * .25f, 0, .25f, 1));
    }

    void DibujarIconoMinijuego(TaskKind tipo)
    {
        int indice = tipo == TaskKind.Sql ? 0 : tipo == TaskKind.Firewall ? 1 : tipo == TaskKind.Tls ? 2 : tipo == TaskKind.Logs ? 3 : -1;
        if (indice >= 0 && recursos != null && recursos.minijuegos != null && indice < recursos.minijuegos.Length && recursos.minijuegos[indice] != null)
            GUI.DrawTexture(new Rect(900, 202, 44, 32), recursos.minijuegos[indice], ScaleMode.ScaleToFit);
    }
}
#endif
