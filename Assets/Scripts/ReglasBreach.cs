using System;

// Reglas sin dependencias de Unity para poder verificarlas de forma aislada.
public static class ReglasBreach
{
    public static float ActualizarPanico(float acumulado, int nodosCaidos, float segundos)
    {
        return nodosCaidos >= 3 ? acumulado + Math.Max(0, segundos) : 0;
    }

    public static float ActualizarReparacion(float progreso, float segundos, bool presionado)
    {
        float delta = Math.Max(0, segundos);
        return Math.Max(0, Math.Min(12, progreso + (presionado ? delta : -delta * .3f)));
    }

    public static bool PuedeCompletarAuditoria(bool tareaAbierta, bool nodoCaido, int completadas, bool esBlackHat)
    {
        return tareaAbierta && !nodoCaido && completadas >= 0 && completadas < 3 && !esBlackHat;
    }
    // Cada fila corresponde a un nodo; los valores son los tipos de minijuego.
    public static int TipoAuditoria(int nodo, int etapa)
    {
        int[,] misiones = { { 0, 4, 3 }, { 1, 3, 4 }, { 5, 2, 3 }, { 2, 1, 4 } };
        if (nodo < 0 || nodo >= 4 || etapa < 0 || etapa >= 3) throw new ArgumentOutOfRangeException();
        return misiones[nodo, etapa];
    }
    public static int Ganador(int analistas, int infiltrados, int tareasCompletadas)
    {
        if (infiltrados <= 0) return 1;
        if (infiltrados >= analistas) return 2;
        return tareasCompletadas >= 12 ? 1 : 0;
    }

    // -1 representa empate, abstencion mayoritaria o ausencia de votos.
    public static int ResolverVotacion(int[] votos, int abstenciones)
    {
        int elegido = -1, maximo = 0;
        bool empate = false;
        for (int i = 0; i < votos.Length; i++)
        {
            if (votos[i] > maximo) { maximo = votos[i]; elegido = i; empate = false; }
            else if (votos[i] == maximo && maximo > 0) empate = true;
        }
        return maximo == 0 || empate || abstenciones >= maximo ? -1 : elegido;
    }
}
