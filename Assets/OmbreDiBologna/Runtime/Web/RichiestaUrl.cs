namespace OmbreDiBologna
{
    /// <summary>
    /// Il parametro <c>?missione=</c> vale una volta sola, al caricamento della pagina: dopo una missione riuscita la
    /// scena si ricarica e l'indirizzo è lo stesso, quindi senza consumo si ripartirebbe sempre da lì invece di passare
    /// alla successiva.
    /// </summary>
    public static class RichiestaUrl
    {
        static bool letta;

        /// <summary>La missione chiesta nell'indirizzo alla prima lettura, poi null; il caricamento conta anche senza parametro.</summary>
        public static string MissioneIniziale(string url)
        {
            if (letta) return null;
            letta = true;
            return ParametriUrl.Missione(url);
        }

        /// <summary>Torna come al primo caricamento: serve alle prove.</summary>
        public static void Dimentica() => letta = false;
    }
}
