namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le scelte della build: dove finiscono le cartelle, come si chiama lo ZIP per itch.io e come si chiamano i file
    /// dentro lo ZIP. Lo ZIP non ha una cartella in mezzo: <c>index.html</c> e le cartelle di Unity stanno alla radice.
    /// </summary>
    public static class ImpostazioniBuild
    {
        public const string CartellaBuild = "Build";
        public const string CartellaWeb = CartellaBuild + "/Web";
        public const string CartellaLinux = CartellaBuild + "/Linux";
        public const string NomeZip = "OmbreDiBologna-Web.zip";
        public const string EseguibileLinux = CartellaLinux + "/OmbreDiBologna.x86_64";
        public const string Indice = "index.html";

        /// <summary>Il file d'avvio della build Web, nella cartella della build.</summary>
        public static string IndiceWeb => CartellaWeb + "/" + Indice;

        /// <summary>Lo ZIP da caricare su itch.io.</summary>
        public static string PercorsoZip => CartellaBuild + "/" + NomeZip;

        /// <summary>
        /// Il percorso di un file dentro lo ZIP, con le barre dritte: la radice sparisce (<c>Build/Web/index.html</c> è
        /// <c>index.html</c>) e le cartelle di Unity restano (<c>Build/Web/Build/x.wasm.gz</c> è <c>Build/x.wasm.gz</c>).
        /// </summary>
        public static string PercorsoNelloZip(string radice, string percorso)
        {
            var radicePulita = radice.Replace('\\', '/').TrimEnd('/');
            var percorsoPulito = percorso.Replace('\\', '/');
            var prefisso = radicePulita + "/";
            if (!percorsoPulito.StartsWith(prefisso, System.StringComparison.Ordinal))
                throw new System.ArgumentException($"il file non sta dentro {radice}: {percorso}", nameof(percorso));
            return percorsoPulito[prefisso.Length..];
        }
    }
}
