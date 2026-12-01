// Codigo conservado del prototipo 2D; la version 3D usa sus propias implementaciones.
#if BREACH_PROTOTIPO_2D
using UnityEngine;

public partial class BreachGame
{
    void CompletarAuditoria(Node nodo)
    {
        if (!ReglasBreach.PuedeCompletarAuditoria(phase == Phase.Task, nodo.down, nodo.tasks, playerBlackhat)) return;
        ReproducirSonido(7);
        nodo.tasks++;
        tasksDone++;
        phase = Phase.Playing;
        Notify("Tarea completada: " + nodo.name + ".");
        CheckWin();
    }

    void DibujarMinijuego(Node nodo)
    {
        TaskKind tipo = (TaskKind)ReglasBreach.TipoAuditoria(selectedNode, nodo.tasks);
        string titulo = new[] { "BLINDAJE SQL", "ESCUDO FIREWALL", "CERTIFICADOS TLS", "LOGS EN VIVO", "INTEGRIDAD SHA-256", "AUTENTICACIÓN MULTIFACTOR" }[(int)tipo];
        Marco(new Rect(320, 195, 640, 48), colorCian, 1);
        Text(new Rect(338, 208, 600, 30), titulo, label);
        Marco(new Rect(320, 260, 640, 215), tipo == TaskKind.Sql ? colorRojo : colorCian, 1);

        DibujarIconoMinijuego(tipo);
        switch (tipo)
        {
            case TaskKind.Sql:
                Text(new Rect(340, 272, 590, 30), "CONSULTA VULNERABLE · SUSTITUYE LOS VALORES", small);
                Text(new Rect(350, 315, 580, 65), "SELECT * FROM usuarios\nWHERE usuario = " + (step > 0 ? "@usuario" : "[ ? ]") + " AND clave = " + (step > 1 ? "@clave" : "[ ? ]"), label);
                if (BotonColor(new Rect(350, 405, 230, 42), "@usuario", colorCian) && step == 0) step = 1;
                if (BotonColor(new Rect(600, 405, 230, 42), "@clave", colorCian) && step == 1) step = 2;
                break;
            case TaskKind.Firewall:
                Text(new Rect(340, 272, 590, 30), "TRÁFICO ENTRANTE · BLOQUEA LA FUENTE ANÓMALA", small);
                if (Btn(new Rect(350, 315, 580, 40), "192.168.1.8   ·   2 solicitudes / s")) taskFeedback = "Tráfico normal: no bloquees esta fuente.";
                if (Btn(new Rect(350, 360, 580, 40), "10.0.0.4   ·   1 solicitud / s")) taskFeedback = "Tráfico normal: no bloquees esta fuente.";
                if (BotonColor(new Rect(350, 405, 580, 42), "203.0.113.9   ·   9000 solicitudes / s", colorRojo)) step = 2;
                break;
            case TaskKind.Tls:
                Text(new Rect(340, 275, 590, 45), "ROTACIÓN TLS · ELIGE UN CERTIFICADO VIGENTE Y CONFIABLE", small);
                if (Btn(new Rect(350, 325, 580, 35), "CERTIFICADO REVOCADO")) taskFeedback = "Un certificado revocado no es válido.";
                if (BotonColor(new Rect(350, 365, 580, 35), "CERTIFICADO VÁLIDO Y CONFIABLE", colorVerde)) step = 2;
                if (Btn(new Rect(350, 405, 580, 35), "CERTIFICADO CADUCADO")) taskFeedback = "El certificado ha caducado.";
                break;
            case TaskKind.Logs:
                Text(new Rect(340, 275, 590, 40), "MARCA LA ANOMALÍA EN LOS REGISTROS", small);
                if (Btn(new Rect(350, 325, 580, 35), "LOGIN_SUCCESS    ·    1 intento")) taskFeedback = "Ese evento no muestra el pico sospechoso.";
                if (Btn(new Rect(350, 365, 580, 35), "FILE_READ    ·    usuario autorizado")) taskFeedback = "Ese evento no muestra el pico sospechoso.";
                if (BotonColor(new Rect(350, 405, 580, 35), "FAILED_LOGIN    ·    50 intentos", colorRojo)) step = 2;
                break;
            case TaskKind.Hash:
                Text(new Rect(340, 275, 590, 80), "COMPARA LAS HUELLAS\n\nORIGINAL: A7F3-8B12    /    ARCHIVO: A7F3-8B1F", label);
                if (Btn(new Rect(350, 390, 270, 48), "VALIDAR")) taskFeedback = "Las huellas no coinciden.";
                if (BotonColor(new Rect(640, 390, 290, 48), "CUARENTENA", colorRojo)) step = 2;
                break;
            default:
                Text(new Rect(340, 275, 590, 50), "ELIGE LA COMBINACIÓN QUE AÑADE UN SEGUNDO FACTOR", small);
                if (Btn(new Rect(350, 325, 580, 35), "OTRA CONTRASEÑA IGUAL")) taskFeedback = "Dos contraseñas siguen siendo el mismo tipo de factor.";
                if (BotonColor(new Rect(350, 365, 580, 35), "CONTRASEÑA + CÓDIGO TEMPORAL", colorVerde)) step = 2;
                if (Btn(new Rect(350, 405, 580, 35), "SOLO EL NOMBRE DE USUARIO")) taskFeedback = "El nombre no es un segundo factor.";
                break;
        }
        Text(new Rect(330, 480, 610, 36), taskFeedback, small);
        if (step >= 2 && BotonColor(new Rect(400, 515, 440, 40), tipo == TaskKind.Sql ? "VALIDAR CONSULTA" : "COMPLETAR AUDITORÍA", colorVerde)) CompletarAuditoria(nodo);
    }
}
#endif
