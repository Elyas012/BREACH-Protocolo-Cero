using System;

static class Programa
{
    static int verificaciones;
    static void Comprobar(bool condicion, string caso)
    {
        verificaciones++;
        if (!condicion) throw new Exception("Fallo: " + caso);
    }
    static void Main()
    {
        Comprobar(ReglasBreach.ActualizarPanico(9, 3, 1) == 10, "tres nodos acumulan tiempo");
        Comprobar(ReglasBreach.ActualizarPanico(9, 2, 1) == 0, "reparar detiene el panico");
        Comprobar(ReglasBreach.ActualizarPanico(9, 3, -1) == 9, "tiempo negativo no retrocede");
        Comprobar(ReglasBreach.ActualizarReparacion(0, 1, true) == 1, "reparar avanza por tiempo");
        Comprobar(ReglasBreach.ActualizarReparacion(11.5f, 1, true) == 12, "reparacion limitada a doce segundos");
        Comprobar(Math.Abs(ReglasBreach.ActualizarReparacion(1, 1, false)-.7f) < .001f, "soltar retrocede progreso");
        Comprobar(ReglasBreach.ActualizarReparacion(0, 1, false) == 0, "progreso no negativo");
        Comprobar(ReglasBreach.PuedeCompletarAuditoria(true, false, 2, false), "auditoria valida");
        Comprobar(!ReglasBreach.PuedeCompletarAuditoria(false, false, 2, false), "tarea cerrada");
        Comprobar(!ReglasBreach.PuedeCompletarAuditoria(true, true, 2, false), "nodo caido");
        Comprobar(!ReglasBreach.PuedeCompletarAuditoria(true, false, 3, false), "limite de tareas");
        Comprobar(!ReglasBreach.PuedeCompletarAuditoria(true, false, 2, true), "black hat");
        Comprobar(ReglasBreach.TipoAuditoria(0, 0) == 0, "base de datos inicia con SQL");
        Comprobar(ReglasBreach.TipoAuditoria(1, 0) == 1, "firewall inicia con paquetes");
        Comprobar(ReglasBreach.TipoAuditoria(2, 0) == 5, "autenticacion inicia con multifactor");
        for (int nodo = 0; nodo < 4; nodo++)
            for (int etapa = 0; etapa < 3; etapa++)
                Comprobar(ReglasBreach.TipoAuditoria(nodo, etapa) >= 0 && ReglasBreach.TipoAuditoria(nodo, etapa) <= 5, "mision valida para nodo y etapa");
        Comprobar(ReglasBreach.Ganador(3, 0, 0) == 1, "expulsar infiltrados");
        Comprobar(ReglasBreach.Ganador(2, 2, 0) == 2, "paridad");
        Comprobar(ReglasBreach.Ganador(3, 1, 12) == 1, "auditoria completa");
        Comprobar(ReglasBreach.Ganador(3, 1, 11) == 0, "partida en curso");
        Comprobar(ReglasBreach.ResolverVotacion(new[] { 0, 3, 1 }, 1) == 1, "mayoria unica");
        Comprobar(ReglasBreach.ResolverVotacion(new[] { 0, 2, 2 }, 0) == -1, "empate");
        Comprobar(ReglasBreach.ResolverVotacion(new[] { 0, 2, 1 }, 2) == -1, "abstencion empatada");
        Comprobar(ReglasBreach.ResolverVotacion(new[] { 0, 0 }, 2) == -1, "sin votos");
        Console.WriteLine("Correctas: " + verificaciones + " verificaciones.");
    }
}
