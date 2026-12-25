namespace LightWars.Backend
{
    public static class SupabaseConfig
    {
        public const string Url = "https://ipqalvtaahzzeisklqph.supabase.co";

        // Clave publicable: está hecha para ir dentro de la app. La que protege los datos es RLS.
        // La clave "sb_secret_..." nunca debe aparecer en Unity.
        public const string ClavePublicable = "sb_publishable_7trakZkoWJ7agMYnxbR_Kw_mokAVGqv";
    }
}
