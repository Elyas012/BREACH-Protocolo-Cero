using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine.Networking;
using UnityEngine;
using UnityEngine.UI;

public sealed class StartScreen : MonoBehaviour
{
    UIManager ui;
    [SerializeField] Button btnLogin;
    TextMeshProUGUI feedback;

    internal void Build(UIManager ui)
    {
        this.ui = ui;
        Rect preview = UIManager.MapPreview;
        ui.Surface(transform, new Rect(0, 0, 1280, preview.y), UIManager.Ink);
        ui.Surface(transform, new Rect(0, preview.y, preview.x, preview.height), UIManager.Ink);
        ui.Surface(transform, new Rect(preview.xMax, preview.y, 1280 - preview.xMax, preview.height), UIManager.Ink);
        ui.Surface(transform, new Rect(0, preview.yMax, 1280, 720 - preview.yMax), UIManager.Ink);
        ui.Surface(transform, new Rect(62, 60, 42, 4), UIManager.Cyan);
        ui.Text(transform, new Rect(61, 73, 1155, 72), "BREACH / PROTOCOLO CERO", 55, UIManager.TextColor);
        ui.Text(transform, new Rect(63, 147, 1100, 34), "Simulación de ciberseguridad · Acceso de operador", 23, UIManager.Muted);
        ui.Surface(transform, new Rect(62, 188, 430, 408), UIManager.Panel);
        ui.Surface(transform, new Rect(62, 188, 430, 2), UIManager.Cyan);
        ui.Text(transform, new Rect(87, 213, 377, 42), "Acceso de operador", 31, UIManager.TextColor);
        ui.Text(transform, new Rect(87, 268, 378, 72),
            "Regístrate o inicia sesión en tu navegador. Después confirma el código del autenticador.", 19, UIManager.Muted);
        btnLogin = ui.ActionButton(transform, new Rect(87, 367, 378, 57), "ABRIR ACCESO SEGURO", UIManager.Cyan, Login);
        feedback = ui.Text(transform, new Rect(88, 450, 375, 113), "", 18, UIManager.Muted);
        ui.Surface(transform, new Rect(preview.x, preview.y - 2, preview.width, 2), UIManager.Cyan);
        ui.Surface(transform, new Rect(preview.x, preview.yMax, preview.width, 2), UIManager.Steel);
        ui.ActionButton(transform, new Rect(62, 618, 228, 42), "VOLVER A PORTADA", UIManager.Steel, ui.ShowTitleScreen);
        ui.Text(transform, new Rect(533, 609, 685, 43), "CENTRO DE DATOS / Vista de la instalación", 20, UIManager.Muted);
    }

    [Serializable] sealed class BrowserFlow { public string flow, proof, pin; }
    [Serializable] sealed class PollBody { public string flow, proof; }
    [Serializable] sealed class PollResult { public bool ready; public string alias; }

    void OnDisable()
    {
        StopAllCoroutines();
        if (btnLogin != null) btnLogin.interactable = true;
        if (feedback != null) feedback.text = "";
    }

    void Login()
    {
        var settings = Resources.Load<TextAsset>("Breach/AuthServer");
        if (settings == null || !Uri.TryCreate(settings.text.Trim(), UriKind.Absolute, out Uri endpoint)
            || endpoint.Scheme != Uri.UriSchemeHttps || endpoint.AbsolutePath != "/" || endpoint.UserInfo.Length != 0)
        {
            feedback.text = "Configura la dirección HTTPS del servidor de acceso.";
            return;
        }
        StartCoroutine(Authenticate(endpoint));
    }

    IEnumerator Authenticate(Uri endpoint)
    {
        btnLogin.interactable = false;
        feedback.text = "Conectando con el servidor…";
        BrowserFlow flow;
        using (var request = Post(new Uri(endpoint, "/device/start"), "{}"))
        {
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success)
            {
                Failed("No se pudo conectar. Comprueba el servidor HTTPS.");
                yield break;
            }
            flow = JsonUtility.FromJson<BrowserFlow>(request.downloadHandler.text);
        }

        if (flow?.flow == null || flow?.proof == null)
        {
            Failed("El servidor no devolvió un acceso válido.");
            yield break;
        }
        Application.OpenURL(new Uri(endpoint, "/access?flow=" + Uri.EscapeDataString(flow.flow)).AbsoluteUri);
        feedback.text = "Código de enlace: " + flow.pin + ". Úsalo en el navegador antes de verificar el TOTP.";
        string body = JsonUtility.ToJson(new PollBody { flow = flow.flow, proof = flow.proof });
        float deadline = Time.realtimeSinceStartup + 600;
        while (Time.realtimeSinceStartup < deadline)
        {
            yield return new WaitForSecondsRealtime(3);
            using var request = Post(new Uri(endpoint, "/device/poll"), body);
            yield return request.SendWebRequest();
            if (request.responseCode == 404)
            {
                Failed("El acceso caducó o agotó sus intentos. Ábrelo de nuevo.");
                yield break;
            }
            if (request.result != UnityWebRequest.Result.Success) continue;
            var result = JsonUtility.FromJson<PollResult>(request.downloadHandler.text);
            if (result == null || !result.ready || string.IsNullOrEmpty(result.alias)) continue;
            ui.SetOperator(result.alias);
            ui.ShowLobbyScreen();
            yield break;
        }

        Failed("Terminó el tiempo para completar el acceso.");
    }

    static UnityWebRequest Post(Uri endpoint, string payload)
    {
        var request = new UnityWebRequest(endpoint.AbsoluteUri, UnityWebRequest.kHttpVerbPOST);
        request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(payload));
        request.downloadHandler = new DownloadHandlerBuffer();
        request.SetRequestHeader("Content-Type", "application/json");
        request.timeout = 10;
        request.redirectLimit = 0;
        return request;
    }

    void Failed(string message)
    {
        feedback.text = message;
        btnLogin.interactable = true;
    }
}