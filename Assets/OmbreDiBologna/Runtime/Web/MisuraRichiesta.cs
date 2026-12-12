using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// La misura delle prestazioni si chiede con <c>?misura=1</c> nell'indirizzo della pagina (browser) oppure con
    /// <c>-misura</c> negli argomenti (desktop e prove in batchmode). Con <c>missione=menu</c> si misura il menu invece di
    /// una missione.
    /// </summary>
    public static class MisuraRichiesta
    {
        public const string Argomento = "-misura";

        /// <summary>L'id che al posto della missione misura il menu, dove non c'è Lucio né telecamera da girare.</summary>
        public const string IdMenu = "menu";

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

        /// <summary>Vero se la misura vuole il menu: allora resta lì invece di avviare la prima missione.</summary>
        public static bool Menu => ChiedeMenu(Application.absoluteURL, Environment.GetCommandLineArgs());

        /// <summary><c>?missione=menu</c> nell'indirizzo o <c>-missione menu</c> negli argomenti.</summary>
        public static bool ChiedeMenu(string url, string[] argomenti)
        {
            var daUrl = ParametriUrl.Missione(url);
            if (daUrl != null) return daUrl == IdMenu;
            return MissioneDaArgomenti(argomenti) == IdMenu;
        }

        static string MissioneDaArgomenti(string[] argomenti)
        {
            if (argomenti == null) return null;
            for (var i = 0; i < argomenti.Length; i++)
            {
                var argomento = argomenti[i];
                if (argomento.StartsWith(AvvioMissione.ArgomentoMissione + ":", StringComparison.Ordinal))
                    return argomento[(AvvioMissione.ArgomentoMissione.Length + 1)..];
                if (argomento == AvvioMissione.ArgomentoMissione && i + 1 < argomenti.Length) return argomenti[i + 1];
            }
            return null;
        }
    }
}
