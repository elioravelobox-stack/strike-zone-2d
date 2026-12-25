using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using TMPro;

public class SupabaseAmigos : MonoBehaviour
{
    private string supabaseUrl = "https://ipqalvtaahzzeisklqph.supabase.co";
    private string supabaseKey = "sb_publishable_7trakZkoWJ7agMYnxbR_Kw_mokAVGqv";

    [Header("Campos de Amigos")]
    public TMP_InputField inputBuscarGamertag;
    public TMP_Text textoListaAmigos;
    public TMP_Text textoNotificacion;

    private void OnEnable()
    {
        if (!string.IsNullOrEmpty(SupabaseAuth.miUserId))
        {
            StartCoroutine(CargarMisAmigos());
        }
    }

    public void BotonAgregarAmigo()
    {
        string gamertagBuscado = inputBuscarGamertag.text.Trim();
        if (string.IsNullOrEmpty(gamertagBuscado))
        {
            textoNotificacion.text = "Escribe el nombre de jugador de tu amigo.";
            return;
        }
        StartCoroutine(BuscarYAgregar(gamertagBuscado));
    }

    IEnumerator BuscarYAgregar(string gamertag)
    {
        textoNotificacion.text = "Buscando a " + gamertag + "...";
        string url = $"{supabaseUrl}/rest/v1/perfiles?gamertag=eq.{UnityWebRequest.EscapeURL(gamertag)}&select=id,gamertag";

        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.SetRequestHeader("apikey", supabaseKey);
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                string json = "{\"items\":" + req.downloadHandler.text + "}";
                PerfilList lista = JsonUtility.FromJson<PerfilList>(json);

                if (lista.items != null && lista.items.Length > 0)
                {
                    string amigoId = lista.items[0].id;
                    if (amigoId == SupabaseAuth.miUserId)
                    {
                        textoNotificacion.text = "No puedes agregarte a ti mismo.";
                        yield break;
                    }
                    yield return StartCoroutine(EnviarSolicitud(amigoId, lista.items[0].gamertag));
                }
                else
                {
                    textoNotificacion.text = "No existe ningún jugador con ese nombre.";
                }
            }
            else
            {
                textoNotificacion.text = "Error al buscar (" + req.responseCode + "): " + req.downloadHandler.text;
            }
        }
    }

    IEnumerator EnviarSolicitud(string amigoId, string amigoTag)
    {
        string url = $"{supabaseUrl}/rest/v1/amigos";
        string json = $"{{\"usuario_id\":\"{SupabaseAuth.miUserId}\",\"amigo_id\":\"{amigoId}\",\"estado\":\"aceptado\"}}";

        using (UnityWebRequest req = new UnityWebRequest(url, "POST"))
        {
            byte[] body = Encoding.UTF8.GetBytes(json);
            req.uploadHandler = new UploadHandlerRaw(body);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("apikey", supabaseKey);
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Prefer", "return=minimal");

            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                textoNotificacion.text = "¡" + amigoTag + " agregado a tus amigos!";
                inputBuscarGamertag.text = "";
                yield return StartCoroutine(CargarMisAmigos());
            }
            else
            {
                textoNotificacion.text = "Error al agregar (" + req.responseCode + "): " + req.downloadHandler.text;
            }
        }
    }

    public IEnumerator CargarMisAmigos()
    {
        textoListaAmigos.text = "Cargando amigos...";
        string url = $"{supabaseUrl}/rest/v1/amigos?or=(usuario_id.eq.{SupabaseAuth.miUserId},amigo_id.eq.{SupabaseAuth.miUserId})&select=usuario_id,amigo_id,estado";

        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.SetRequestHeader("apikey", supabaseKey);
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                string json = "{\"items\":" + req.downloadHandler.text + "}";
                AmistadList lista = JsonUtility.FromJson<AmistadList>(json);

                if (lista.items == null || lista.items.Length == 0)
                {
                    textoListaAmigos.text = "Aún no tienes amigos agregados.";
                    yield break;
                }

                textoListaAmigos.text = "";
                foreach (var item in lista.items)
                {
                    string otroId = item.usuario_id == SupabaseAuth.miUserId ? item.amigo_id : item.usuario_id;
                    yield return StartCoroutine(ObtenerNombreAmigo(otroId));
                }
            }
            else
            {
                textoListaAmigos.text = "Error lista (" + req.responseCode + "): " + req.downloadHandler.text;
            }
        }
    }

    IEnumerator ObtenerNombreAmigo(string idAmigo)
    {
        string url = $"{supabaseUrl}/rest/v1/perfiles?id=eq.{idAmigo}&select=id,gamertag,estado_online";
        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.SetRequestHeader("apikey", supabaseKey);
            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                string json = "{\"items\":" + req.downloadHandler.text + "}";
                PerfilList p = JsonUtility.FromJson<PerfilList>(json);
                if (p.items != null && p.items.Length > 0)
                {
                    string estado = p.items[0].estado_online ? "En línea" : "Desconectado";
                    textoListaAmigos.text += $"• {p.items[0].gamertag} ({estado})\n";
                }
            }
        }
    }

    [System.Serializable]
    public class PerfilData { public string id; public string gamertag; public bool estado_online; }
    [System.Serializable]
    public class PerfilList { public PerfilData[] items; }
    [System.Serializable]
    public class AmistadData { public string usuario_id; public string amigo_id; public string estado; }
    [System.Serializable]
    public class AmistadList { public AmistadData[] items; }
}
