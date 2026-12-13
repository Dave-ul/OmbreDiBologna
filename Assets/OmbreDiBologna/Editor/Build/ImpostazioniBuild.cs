using UnityEditor;
using UnityEditor.Build;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le scelte della build: dove finiscono le cartelle, come si chiama lo ZIP per itch.io e come si chiamano i file
    /// dentro lo ZIP. Lo ZIP non ha una cartella in mezzo: <c>index.html</c> e le cartelle di Unity stanno alla radice.
    /// Qui stanno anche le impostazioni del Web che contano per il peso (prompt 8.2).
    /// </summary>
    public static class ImpostazioniBuild
    {
        public const string CartellaBuild = "Build";
        public const string CartellaWeb = CartellaBuild + "/Web";
        public const string CartellaLinux = CartellaBuild + "/Linux";
        public const string NomeZip = "OmbreDiBologna-Web.zip";
        public const string EseguibileLinux = CartellaLinux + "/OmbreDiBologna.x86_64";

        public const string Indice = "index.html";

        /// <summary>Le regole di stripping gestito: la lista dice al linker cosa non togliere.</summary>
        public const string PercorsoLinkXml = "Assets/OmbreDiBologna/link.xml";

        /// <summary>La pagina Web del gioco (carta, titolo, barra del caricamento), nel formato che vuole Unity.</summary>
        public const string ModelloWeb = "PROJECT:OmbreDiBologna";
        public const string CartellaModelloWeb = "Assets/WebGLTemplates/OmbreDiBologna";
        public const string PercorsoModelloWeb = CartellaModelloWeb + "/index.html";

        // Impostazioni del peso (prompt 8.2): Brotli comprime meglio di Gzip sul data e sul wasm, e il fallback di
        // decompressione serve perché itch.io non manda gli header di compressione (i file restano .unityweb).
        public const WebGLCompressionFormat CompressioneWeb = WebGLCompressionFormat.Brotli;
        public const bool FallbackDecompressione = true;
        public const bool CacheDatiWeb = true;
        /// <summary>Nel 1506 niente eccezioni a runtime: restano solo quelle lanciate a mano dal codice.</summary>
        public const WebGLExceptionSupport EccezioniWeb = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
        /// <summary>Stripping alto: si toglie tutto il codice non raggiungibile, con <see cref="PercorsoLinkXml"/> a proteggere i DTO.</summary>
        public const ManagedStrippingLevel StrippingWeb = ManagedStrippingLevel.High;
        /// <summary>IL2CPP per la dimensione: si perde poco in velocità e il wasm scende.</summary>
        public const Il2CppCodeGeneration GenerazioneCodiceWeb = Il2CppCodeGeneration.OptimizeSize;
        public const bool StrippingMotore = true;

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
