using System;

namespace LightWars.Backend
{
    /// <summary>Error de red o de Supabase. <see cref="MensajeJugador"/> es el texto para la interfaz.</summary>
    public sealed class SupabaseError : Exception
    {
        public const string SinConexion = "sin_conexion";
        public const string SinSesion = "sin_sesion";
        public const string DatoInvalido = "dato_invalido";
        public const string FuncionInexistente = "PGRST202";
        const string AvisoDelServidor = "P0001";

        public long Http { get; }
        public string Codigo { get; }

        public SupabaseError(long http, string codigo, string detalle)
            : base($"[{http} {codigo}] {detalle}")
        {
            Http = http;
            Codigo = codigo;
            this.detalle = detalle;
        }

        readonly string detalle;

        public string MensajeJugador => Codigo switch
        {
            DatoInvalido or AvisoDelServidor => detalle,
            SinConexion => "Sin conexión a Internet.",
            SinSesion => "Tu sesión terminó. Inicia sesión otra vez.",
            "invalid_credentials" => "Correo o contraseña incorrectos.",
            "email_not_confirmed" => "Primero confirma tu correo.",
            "user_already_exists" or "email_exists" => "Ese correo ya tiene cuenta.",
            "weak_password" => "La contraseña es muy débil.",
            "email_address_invalid" => "Ese correo no es válido.",
            "email_address_not_authorized" => "El servidor todavía no puede enviar correos a esa dirección.",
            "over_email_send_rate_limit" => "Se enviaron demasiados correos. Intenta en una hora.",
            "over_request_rate_limit" => "Demasiados intentos. Espera unos minutos.",
            "23505" => "Ya existe una solicitud o amistad con ese jugador.",
            "42501" or FuncionInexistente or "PGRST205" => "Falta actualizar Supabase con los archivos de la carpeta supabase.",
            _ => $"Algo falló en el servidor ({(string.IsNullOrEmpty(Codigo) ? Http.ToString() : Codigo)}). Intenta de nuevo."
        };
    }
}
