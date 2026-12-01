using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>
    /// Quale missione parte: prima l'id chiesto (menu o riga di comando), poi quello del salvataggio se è nell'elenco,
    /// altrimenti la prima. Un id sconosciuto non fa mai partire una missione che non esiste.
    /// </summary>
    public static class SceltaMissione
    {
        public static string Scegli(string richiesta, string dalSalvataggio, IReadOnlyList<string> ordine)
        {
            if (!string.IsNullOrWhiteSpace(richiesta) && Contiene(ordine, richiesta)) return richiesta;
            if (!string.IsNullOrWhiteSpace(dalSalvataggio) && Contiene(ordine, dalSalvataggio)) return dalSalvataggio;
            return ordine != null && ordine.Count > 0 ? ordine[0] : MissioniDelGioco.IdIlBando;
        }

        static bool Contiene(IReadOnlyList<string> ordine, string id)
        {
            if (ordine == null) return false;
            for (var i = 0; i < ordine.Count; i++)
                if (ordine[i] == id) return true;
            return false;
        }
    }
}
