using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// La misura delle prestazioni si chiede con <c>?misura=1</c> nell'indirizzo della pagina (browser) oppure con
    /// <c>-misura</c> negli argomenti (desktop e prove in batchmode).
    /// </summary>
    public static class MisuraRichiesta
    {
        public const string Argomento = "-misura";

        /// <summary>Vero se la pagina o la riga di comando chiedono la misura.</summary>
        public static bool Attiva(string url, string[] argomenti)
        {
            if (ParametriUrl.Misura(url)) return true;
            if (argomenti == null) return false;
            foreach (var argomento in argomenti)
                if (argomento == Argomento) return true;
            return false;
        }

        /// <summary>La misura chiesta a questo avvio del gioco.</summary>
        public static bool InCorso => Attiva(Application.absoluteURL, Environment.GetCommandLineArgs());
    }
}
