using System;

namespace OmbreDiBologna
{
    /// <summary>
    /// I parametri nell'indirizzo della pagina, per le prove nel browser dove la riga di comando non c'è:
    /// <c>?missione=&lt;id&gt;&amp;misura=1</c>. Stessa forma della riga di comando, valori codificati compresi.
    /// </summary>
    public static class ParametriUrl
    {
        public const string ParametroMissione = "missione";
        public const string ParametroMisura = "misura";

        /// <summary>Il valore del parametro, decodificato, o null se non c'è (o l'indirizzo è vuoto).</summary>
        public static string Valore(string url, string nome)
        {
            if (string.IsNullOrEmpty(url) || string.IsNullOrEmpty(nome)) return null;
            var inizio = url.IndexOf('?');
            if (inizio < 0) return null;
            var query = url[(inizio + 1)..];
            var frammento = query.IndexOf('#');
            if (frammento >= 0) query = query[..frammento];
            foreach (var coppia in query.Split('&'))
            {
                if (coppia.Length == 0) continue;
                var uguale = coppia.IndexOf('=');
                var chiave = uguale >= 0 ? coppia[..uguale] : coppia;
                if (chiave != nome) continue;
                return uguale >= 0 ? Decodifica(coppia[(uguale + 1)..]) : "";
            }
            return null;
        }

        /// <summary>L'id della missione chiesto nell'indirizzo, o null.</summary>
        public static string Missione(string url)
        {
            var id = Valore(url, ParametroMissione);
            return string.IsNullOrWhiteSpace(id) ? null : id;
        }

        /// <summary>Vero con <c>misura=1</c>: la pagina è aperta per misurare, non per giocare.</summary>
        public static bool Misura(string url) => Valore(url, ParametroMisura) == "1";

        static string Decodifica(string valore)
        {
            try
            {
                return Uri.UnescapeDataString(valore.Replace('+', ' '));
            }
            catch (UriFormatException)
            {
                return valore;
            }
        }
    }
}
