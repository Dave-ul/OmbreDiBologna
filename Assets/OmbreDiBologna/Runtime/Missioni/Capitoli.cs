using System;
using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>
    /// I capitoli del menu: le missioni di <see cref="MissioniDelGioco.Ordine"/> si sbloccano in ordine giocando, la prima
    /// c'è sempre, e "sblocca tutto" le dà tutte per la giuria. Uno sblocco non si toglie mai: rigiocare un capitolo vecchio
    /// non richiude quelli dopo.
    /// </summary>
    public static class Capitoli
    {
        /// <summary>
        /// Gli id dei capitoli scegliibili, nell'ordine di gioco: tutti con <paramref name="sbloccaTutto"/>; senza salvataggio
        /// solo la prima missione; altrimenti quelle del campo salvato più tutte quelle fino alla missione in corso.
        /// </summary>
        public static List<string> Sbloccate(DatiSalvataggio dati, bool sbloccaTutto)
        {
            var ordine = MissioniDelGioco.Ordine;
            if (sbloccaTutto) return new List<string>(ordine);
            var sbloccate = new HashSet<string>(StringComparer.Ordinal);
            if (ordine.Count > 0) sbloccate.Add(ordine[0]);
            if (dati != null)
            {
                foreach (var id in FinoAlla(dati.MissioneId)) sbloccate.Add(id);
                foreach (var id in dati.MissioniSbloccate ?? new List<string>())
                    if (Conosciuta(id)) sbloccate.Add(id);
            }
            var risultato = new List<string>();
            foreach (var id in ordine)
                if (sbloccate.Contains(id))
                    risultato.Add(id);
            return risultato;
        }

        /// <summary>
        /// Aggiunge il capitolo e tutti i precedenti al salvataggio, senza doppioni; falso se non c'era niente da aggiungere
        /// (id sconosciuto o capitolo già sbloccato). Non toglie mai niente.
        /// </summary>
        public static bool Sblocca(DatiSalvataggio dati, string id)
        {
            if (dati == null || !Conosciuta(id)) return false;
            dati.MissioniSbloccate ??= new List<string>();
            var cambiato = false;
            foreach (var capitolo in FinoAlla(id))
            {
                if (dati.MissioniSbloccate.Contains(capitolo)) continue;
                dati.MissioniSbloccate.Add(capitolo);
                cambiato = true;
            }
            return cambiato;
        }

        /// <summary>
        /// Da quale obiettivo parte la missione: zero quando si sceglie il capitolo dal menu (anche se il salvataggio ha la
        /// stessa missione a metà), altrimenti l'indice salvato se il salvataggio è proprio di quella missione.
        /// </summary>
        public static int IndiceDiPartenza(DatiSalvataggio dati, string id, bool dallInizio)
        {
            if (dallInizio || dati == null) return 0;
            if (!string.Equals((dati.MissioneId ?? "").Trim(), (id ?? "").Trim(), StringComparison.Ordinal)) return 0;
            return Math.Max(0, dati.IndiceObiettivo);
        }

        /// <summary>Il titolo da mostrare; vuoto se l'id non è una missione del gioco.</summary>
        public static string Titolo(string id) => MissioniDelGioco.PerId(id)?.Titolo ?? "";

        /// <summary>La data da mostrare accanto al titolo; vuota se l'id non è una missione del gioco.</summary>
        public static string Data(string id) => MissioniDelGioco.PerId(id)?.Data ?? "";

        /// <summary>I capitoli dall'inizio fino a quello dato compreso; vuoto se l'id non è nell'ordine (o è vuoto).</summary>
        static List<string> FinoAlla(string id)
        {
            var fino = new List<string>();
            if (string.IsNullOrWhiteSpace(id)) return fino;
            foreach (var capitolo in MissioniDelGioco.Ordine)
            {
                fino.Add(capitolo);
                if (string.Equals(capitolo, id.Trim(), StringComparison.Ordinal)) return fino;
            }
            fino.Clear();
            return fino;
        }

        static bool Conosciuta(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            foreach (var capitolo in MissioniDelGioco.Ordine)
                if (string.Equals(capitolo, id.Trim(), StringComparison.Ordinal))
                    return true;
            return false;
        }
    }
}
