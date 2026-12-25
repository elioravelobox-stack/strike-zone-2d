using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;

public class SupabaseAuth : MonoBehaviour
{
    [Header("Conexión Supabase (Ya configurada)")]
    private string supabaseUrl = "https://ipqalvtaahzzeisklqph.supabase.co";
    private string supabaseKey = "sb_publishable_7trakZkoWJ7agMYnxbR_Kw_mokAVGqv";

    [Header("Campos de la Pantalla")]
    public TMP_InputField inputCorreo;
    public TMP_InputField inputClave;
    public TMP_InputField inputGamertag;
    public TMP_Text textoEstado;

    [Header("Paneles")]
    public GameObject panelLogin;
    public GameObject panelAmigos;

    public static string miUserId;
    public static string miGamertag;

    public void BotonRegistrar()
    {
        if (string.IsNullOrEmpty(inputCorreo.text) || string.IsNullOrEmpty(inputClave.text) || string.IsNullOrEmpty(inputGamertag.text))
        {
            textoEstado.text = "Completa correo, clave y tu nombre de jugador.";
            return;
        }
        StartCoroutine(RegistrarUsuario(inputCorreo.text.Trim(), inputClave.text, inputGamertag.text.Trim()));
    }

    public void BotonEntrar()
    {
        if (string.IsNullOrEmpty(inputCorreo.text) || string.IsNullOrEmpty(inputClave.text))
        {
            textoEstado.text = "Escribe tu correo y clave.";
            return;
        }
        StartCoroutine(IniciarSesion(inputCorreo.text.Trim(), inputClave.text));
    }

    IEnumerator RegistrarUsuario(string email, string password, string gamertag)
    {
        textoEstado.text = "Creando cuenta...";
        string url = $"{supabaseUrl}/auth/v1/signup";
        string json = $"{{\"email\":\"{email}\",\"password\":\"{password}\"}}";

        using (UnityWebRequest req = new UnityWebRequest(url, "POST"))
        {
            byte[] body = Encoding.UTF8.GetBytes(json);
            req.uploadHandler = new UploadHandlerRaw(body);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("apikey", supabaseKey);
            req.SetRequestHeader("Content-Type", "application/json");

            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                AuthResponse resp = JsonUtility.FromJson<AuthResponse>(req.downloadHandler.text);
                string uid = (resp.user != null && !string.IsNullOrEmpty(resp.user.id)) ? resp.user.id : resp.id;
                string token = resp.access_token;

                if (!string.IsNullOrEmpty(uid))
                {
                    yield return StartCoroutine(GuardarPerfil(uid, gamertag, token));
                }
                else
                {
                    textoEstado.text = "Cuenta creada. Revisa tu correo e inicia sesión.";
                }
            }
            else
            {
                textoEstado.text = "Error al registrar: " + req.responseCode + " " + req.downloadHandler.text;
            }
        }
    }

    IEnumerator GuardarPerfil(string uid, string gamertag, string token)
    {
        string url = $"{supabaseUrl}/rest/v1/perfiles";
        string json = $"{{\"id\":\"{uid}\",\"gamertag\":\"{gamertag}\",\"estado_online\":true}}";

        using (UnityWebRequest req = new UnityWebRequest(url, "POST"))
        {
            byte[] body = Encoding.UTF8.GetBytes(json);
            req.uploadHandler = new UploadHandlerRaw(body);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("apikey", supabaseKey);
            if (!string.IsNullOrEmpty(token))
            {
                req.SetRequestHeader("Authorization", "Bearer " + token);
            }
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Prefer", "return=minimal");

            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                miUserId = uid;
                miGamertag = gamertag;
                textoEstado.text = "¡Cuenta creada! Bienvenido " + gamertag;
                if (panelLogin != null) panelLogin.SetActive(false);
                if (panelAmigos != null) panelAmigos.SetActive(true);
            }
            else
            {
                textoEstado.text = "Error perfil (" + req.responseCode + "): " + req.downloadHandler.text;
            }
        }
    }

    IEnumerator IniciarSesion(string email, string password)
    {
        textoEstado.text = "Entrando...";
        string url = $"{supabaseUrl}/auth/v1/token?grant_type=password";
        string json = $"{{\"email\":\"{email}\",\"password\":\"{password}\"}}";

        using (UnityWebRequest req = new UnityWebRequest(url, "POST"))
        {
            byte[] body = Encoding.UTF8.GetBytes(json);
            req.uploadHandler = new UploadHandlerRaw(body);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("apikey", supabaseKey);
            req.SetRequestHeader("Content-Type", "application/json");

            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                AuthResponse resp = JsonUtility.FromJson<AuthResponse>(req.downloadHandler.text);
                miUserId = (resp.user != null && !string.IsNullOrEmpty(resp.user.id)) ? resp.user.id : resp.id;
                textoEstado.text = "¡Conectado!";
                if (panelLogin != null) panelLogin.SetActive(false);
                if (panelAmigos != null) panelAmigos.SetActive(true);
            }
            else
            {
                textoEstado.text = "Correo o clave incorrectos.";
            }
        }
    }

    [System.Serializable]
    public class AuthResponse
    {
        public string id;
        public string access_token;
        public UserData user;
    }

    [System.Serializable]
    public class UserData
    {
        public string id;
    }
}
