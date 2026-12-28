using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace LightWars.Backend
{
    /// <summary>
    /// Envía peticiones a Supabase con UnityWebRequest y mantiene viva la sesión.
    /// Usar solo desde el hilo principal de Unity.
    /// </summary>
    public sealed class SupabaseCliente
    {
        const string PrefRefresh = "lightwars_refresh_token";
        const int SegundosDeEspera = 15;

        readonly string url;
        readonly string clave;

        string accessToken;
        string refreshToken;
        DateTime venceUtc;
        Task refrescoEnCurso;

        public string UsuarioId { get; private set; }
        public string Correo { get; private set; }
        public bool HaySesion => accessToken != null;

        public SupabaseCliente(string url, string clavePublicable)
        {
            this.url = url.TrimEnd('/');
            clave = clavePublicable;
        }

        /// <summary>Petición sin sesión: registro, login y consulta de gamertag.</summary>
        public Task<string> EnviarPublicoAsync(string metodo, string ruta, string json = null) =>
            EnviarAsync(metodo, ruta, json, null, null);

        /// <summary>Petición como el jugador conectado. Renueva el token cuando hace falta.</summary>
        public async Task<string> EnviarConSesionAsync(string metodo, string ruta, string json = null, string prefer = null)
        {
            if (!HaySesion)
                throw new SupabaseError(0, SupabaseError.SinSesion, "No hay sesión iniciada.");

            if (DateTime.UtcNow >= venceUtc)
                await RefrescarAsync();

            try
            {
                return await EnviarAsync(metodo, ruta, json, prefer, accessToken);
            }
            catch (SupabaseError e) when (e.Http == 401 && e.Codigo != "42501")
            {
                // El servidor rechazó el token antes de lo previsto (por ejemplo, reloj del teléfono mal puesto).
                await RefrescarAsync();
                return await EnviarAsync(metodo, ruta, json, prefer, accessToken);
            }
        }

        public void GuardarSesion(string jsonSesion)
        {
            var s = JsonUtility.FromJson<SesionJson>(jsonSesion);
            accessToken = s.access_token;
            refreshToken = s.refresh_token;
            UsuarioId = s.user.id;
            Correo = s.user.email;
            venceUtc = DateTime.UtcNow.AddSeconds(s.expires_in - 60);

            PlayerPrefs.SetString(PrefRefresh, refreshToken);
            PlayerPrefs.Save();
        }

        public void BorrarSesion()
        {
            accessToken = null;
            refreshToken = null;
            UsuarioId = null;
            Correo = null;
            PlayerPrefs.DeleteKey(PrefRefresh);
            PlayerPrefs.Save();
        }

        /// <summary>Recupera la sesión guardada en el teléfono. Devuelve false si no hay o ya no sirve.</summary>
        public async Task<bool> RestaurarSesionAsync()
        {
            refreshToken = PlayerPrefs.GetString(PrefRefresh, null);
            if (string.IsNullOrEmpty(refreshToken))
                return false;

            try
            {
                await RefrescarAsync();
                return true;
            }
            catch (SupabaseError e) when (e.Codigo == SupabaseError.SinSesion)
            {
                return false;
            }
        }

        // Cada refresh token sirve una sola vez, así que las peticiones simultáneas comparten la renovación.
        async Task RefrescarAsync()
        {
            refrescoEnCurso ??= RefrescarUnaVezAsync();
            try
            {
                await refrescoEnCurso;
            }
            finally
            {
                refrescoEnCurso = null;
            }
        }

        async Task RefrescarUnaVezAsync()
        {
            try
            {
                var cuerpo = JsonUtility.ToJson(new RefrescoJson { refresh_token = refreshToken });
                GuardarSesion(await EnviarPublicoAsync("POST", "/auth/v1/token?grant_type=refresh_token", cuerpo));
            }
            catch (SupabaseError e) when (e.Http is 400 or 401 or 403)
            {
                BorrarSesion();
                throw new SupabaseError(e.Http, SupabaseError.SinSesion, e.Message);
            }
        }

        async Task<string> EnviarAsync(string metodo, string ruta, string json, string prefer, string token)
        {
            using var peticion = new UnityWebRequest(url + ruta, metodo);
            peticion.downloadHandler = new DownloadHandlerBuffer();
            peticion.timeout = SegundosDeEspera;

            // Las claves sb_publishable_ no son JWT: van en "apikey", nunca en "Authorization".
            peticion.SetRequestHeader("apikey", clave);
            // Con esta versión, Auth devuelve los errores como { code, message }, igual que la API de datos.
            peticion.SetRequestHeader("X-Supabase-Api-Version", "2024-01-01");
            if (token != null)
                peticion.SetRequestHeader("Authorization", "Bearer " + token);
            if (prefer != null)
                peticion.SetRequestHeader("Prefer", prefer);
            if (json != null)
            {
                peticion.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                peticion.SetRequestHeader("Content-Type", "application/json");
            }

            await peticion.SendWebRequest();

            var respuesta = peticion.downloadHandler.text;
            if (peticion.result == UnityWebRequest.Result.Success)
                return respuesta;

            if (peticion.result != UnityWebRequest.Result.ProtocolError)
                throw new SupabaseError(0, SupabaseError.SinConexion, peticion.error);

            throw LeerError(peticion.responseCode, respuesta);
        }

        static SupabaseError LeerError(long http, string respuesta)
        {
            ErrorJson error = null;
            try
            {
                error = JsonUtility.FromJson<ErrorJson>(respuesta);
            }
            catch (ArgumentException)
            {
                // Un proxy o un proyecto pausado puede responder HTML en vez de JSON.
            }

            return new SupabaseError(http, error?.code ?? "", error?.message ?? respuesta);
        }

        [Serializable]
        class SesionJson
        {
            public string access_token;
            public string refresh_token;
            public int expires_in;
            public UsuarioJson user;
        }

        [Serializable]
        class UsuarioJson
        {
            public string id;
            public string email;
        }

        [Serializable]
        class RefrescoJson
        {
            public string refresh_token;
        }

        [Serializable]
        class ErrorJson
        {
            public string code;
            public string message;
        }
    }
}
