using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;

namespace LightWars.Backend
{
    public enum ResultadoRegistro
    {
        SesionIniciada,
        FaltaConfirmarCorreo
    }

    /// <summary>Registro, inicio y cierre de sesión.</summary>
    public sealed class ServicioCuenta
    {
        // Debe coincidir con la restricción perfiles_gamertag_formato del SQL.
        static readonly Regex FormatoGamertag = new("^[A-Za-z0-9_]{3,16}$");

        readonly SupabaseCliente cliente;

        public string Gamertag { get; private set; }
        public string Correo => cliente.Correo;

        public ServicioCuenta(SupabaseCliente cliente) => this.cliente = cliente;

        public async Task<ResultadoRegistro> RegistrarAsync(string correo, string contrasena, string gamertag)
        {
            gamertag = gamertag.Trim();
            if (!FormatoGamertag.IsMatch(gamertag))
                throw new SupabaseError(0, SupabaseError.DatoInvalido,
                    "El gamertag lleva de 3 a 16 letras, números o guion bajo.");

            var disponible = await cliente.EnviarPublicoAsync("POST", "/rest/v1/rpc/gamertag_disponible",
                JsonUtility.ToJson(new NombreJson { nombre = gamertag }));
            if (disponible.Trim() != "true")
                throw new SupabaseError(0, SupabaseError.DatoInvalido, "Ese gamertag ya está en uso.");

            var respuesta = await cliente.EnviarPublicoAsync("POST", "/auth/v1/signup",
                JsonUtility.ToJson(new RegistroJson
                {
                    email = correo.Trim(),
                    password = contrasena,
                    data = new MetadatosJson { gamertag = gamertag }
                }));

            // Si el proyecto exige confirmar el correo, Supabase responde sin tokens.
            if (!respuesta.Contains("\"access_token\""))
                return ResultadoRegistro.FaltaConfirmarCorreo;

            cliente.GuardarSesion(respuesta);
            await CargarPerfilAsync();
            return ResultadoRegistro.SesionIniciada;
        }

        public async Task IniciarSesionAsync(string correo, string contrasena)
        {
            var respuesta = await cliente.EnviarPublicoAsync("POST", "/auth/v1/token?grant_type=password",
                JsonUtility.ToJson(new LoginJson { email = correo.Trim(), password = contrasena }));
            cliente.GuardarSesion(respuesta);
            await CargarPerfilAsync();
        }

        public async Task<bool> RestaurarSesionAsync()
        {
            if (!await cliente.RestaurarSesionAsync())
                return false;
            await CargarPerfilAsync();
            return true;
        }

        public async Task CerrarSesionAsync()
        {
            try
            {
                await cliente.EnviarConSesionAsync("POST", "/auth/v1/logout?scope=local");
            }
            catch (SupabaseError e)
            {
                // Sin red también se cierra en el teléfono.
                Debug.LogWarning("No se pudo cerrar la sesión en el servidor: " + e.Message);
            }

            cliente.BorrarSesion();
            Gamertag = null;
        }

        async Task CargarPerfilAsync()
        {
            var json = await cliente.EnviarConSesionAsync("GET",
                $"/rest/v1/perfiles?select=gamertag&id=eq.{cliente.UsuarioId}");
            var perfiles = JsonLista.Leer<PerfilJson>(json);
            if (perfiles.Length == 0)
                throw new SupabaseError(0, SupabaseError.DatoInvalido, "Tu cuenta no tiene perfil de jugador.");
            Gamertag = perfiles[0].gamertag;
        }

        [Serializable]
        class NombreJson
        {
            public string nombre;
        }

        [Serializable]
        class LoginJson
        {
            public string email;
            public string password;
        }

        [Serializable]
        class RegistroJson
        {
            public string email;
            public string password;
            public MetadatosJson data;
        }

        [Serializable]
        class MetadatosJson
        {
            public string gamertag;
        }

        [Serializable]
        class PerfilJson
        {
            public string gamertag;
        }
    }
}
