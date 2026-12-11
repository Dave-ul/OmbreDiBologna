using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace OmbreDiBologna
{
    /// <summary>
    /// Legge il conto di Nerina da JSON e lo valida tutto prima della partita: missioni sconosciute, mancanti o doppie,
    /// momenti senza id o doppi, tipi sconosciuti, dialoghi e nodi che non esistono, facoltativi che la missione non ha,
    /// obiettivi fuori intervallo e battute vuote si fermano qui con un <see cref="FormatException"/> che dice dove.
    /// </summary>
    public static class LettoreConto
    {
        /// <summary>
        /// Il conto validato. I dialoghi si danno con una funzione id → dialogo (null se non c'è); le missioni con una funzione
        /// id → missione (senza, si usano quelle di <see cref="MissioniDelGioco"/>).
        /// </summary>
        public static RegoleConto Leggi(string json, Func<string, Dialogo> dialoghi, Func<string, Missione> missioni = null)
        {
            if (dialoghi == null) throw new ArgumentNullException(nameof(dialoghi));
            if (string.IsNullOrWhiteSpace(json)) throw new FormatException("il conto è vuoto");
            RegoleConto regole;
            try
            {
                regole = JsonConvert.DeserializeObject<RegoleConto>(json);
            }
            catch (JsonException errore)
            {
                throw new FormatException($"JSON non leggibile: {errore.Message}", errore);
            }
            if (regole?.Missioni == null || regole.Missioni.Count == 0)
                throw new FormatException("il conto non ha missioni");

            missioni ??= MissioniDelGioco.PerId;
            var viste = new HashSet<string>(StringComparer.Ordinal);
            foreach (var regola in regole.Missioni)
            {
                if (regola == null) throw new FormatException("una missione del conto è vuota");
                if (string.IsNullOrWhiteSpace(regola.Missione))
                    throw new FormatException("una missione del conto è senza l'id");
                var id = regola.Missione.Trim();
                regola.Missione = id;
                if (!NellOrdine(id))
                    throw new FormatException($"la missione \"{id}\" non è nell'ordine del gioco");
                if (!viste.Add(id))
                    throw new FormatException($"la missione \"{id}\" compare due volte");
                Valida(regola, missioni(id), dialoghi);
            }
            foreach (var id in MissioniDelGioco.Ordine)
                if (!viste.Contains(id))
                    throw new FormatException($"manca la missione \"{id}\" nel conto di Nerina");
            return regole;
        }

        static bool NellOrdine(string id)
        {
            foreach (var altro in MissioniDelGioco.Ordine)
                if (string.Equals(altro, id, StringComparison.Ordinal))
                    return true;
            return false;
        }

        static void Valida(RegolaMissione regola, Missione missione, Func<string, Dialogo> dialoghi)
        {
            var chi = regola.Missione;
            if (regola.Momenti == null || regola.Momenti.Count == 0)
                throw new FormatException($"la missione \"{chi}\" non ha momenti");

            var visti = new HashSet<string>(StringComparer.Ordinal);
            foreach (var momento in regola.Momenti)
            {
                if (momento == null) throw new FormatException($"la missione \"{chi}\": un momento è vuoto");
                if (string.IsNullOrWhiteSpace(momento.Id))
                    throw new FormatException($"la missione \"{chi}\": un momento è senza l'id");
                var id = momento.Id.Trim();
                momento.Id = id;
                if (!visti.Add(id))
                    throw new FormatException($"la missione \"{chi}\": il momento \"{id}\" è ripetuto");
                ValidaMomento(chi, momento, missione, dialoghi);
            }
            ValidaBattute(chi, regola.Battute);
        }

        static void ValidaMomento(string chi, MomentoConto momento, Missione missione, Func<string, Dialogo> dialoghi)
        {
            switch (momento.Tipo)
            {
                case TipoMomento.Scelta:
                    ValidaScelta(chi, momento, dialoghi);
                    break;
                case TipoMomento.Facoltativo:
                    ValidaFacoltativo(chi, momento, missione);
                    break;
                case TipoMomento.SenzaCaccia:
                    var obiettivi = missione?.Obiettivi?.Count ?? 0;
                    if (momento.IndiceObiettivo < 0 || momento.IndiceObiettivo >= obiettivi)
                        throw new FormatException(
                            $"la missione \"{chi}\": il momento \"{momento.Id}\" chiede l'obiettivo " +
                            $"{momento.IndiceObiettivo}, che non esiste (sono {obiettivi})");
                    break;
                case TipoMomento.SoloBersaglio:
                    break;
                default:
                    throw new FormatException(
                        $"la missione \"{chi}\": il momento \"{momento.Id}\" ha il tipo sconosciuto {momento.Tipo}");
            }
        }

        static void ValidaScelta(string chi, MomentoConto momento, Func<string, Dialogo> dialoghi)
        {
            if (string.IsNullOrWhiteSpace(momento.Dialogo))
                throw new FormatException($"la missione \"{chi}\": la scelta \"{momento.Id}\" non ha il dialogo");
            if (string.IsNullOrWhiteSpace(momento.Nodo))
                throw new FormatException($"la missione \"{chi}\": la scelta \"{momento.Id}\" non ha il nodo");
            momento.Dialogo = momento.Dialogo.Trim();
            momento.Nodo = momento.Nodo.Trim();
            var dialogo = dialoghi(momento.Dialogo);
            if (dialogo == null)
                throw new FormatException(
                    $"la missione \"{chi}\": il momento \"{momento.Id}\" cita il dialogo \"{momento.Dialogo}\", che non esiste");
            if (dialogo.Nodo(momento.Nodo) == null)
                throw new FormatException(
                    $"la missione \"{chi}\": il momento \"{momento.Id}\" cita il nodo \"{momento.Nodo}\" del dialogo " +
                    $"\"{momento.Dialogo}\", che non esiste");
        }

        static void ValidaFacoltativo(string chi, MomentoConto momento, Missione missione)
        {
            if (string.IsNullOrWhiteSpace(momento.Facoltativo))
                throw new FormatException(
                    $"la missione \"{chi}\": il momento \"{momento.Id}\" non dice quale facoltativo misura");
            momento.Facoltativo = momento.Facoltativo.Trim();
            var facoltativi = missione?.Facoltativi;
            if (facoltativi == null)
                throw new FormatException(
                    $"la missione \"{chi}\": il facoltativo \"{momento.Facoltativo}\" non esiste");
            foreach (var facoltativo in facoltativi)
                if (facoltativo != null && string.Equals(facoltativo.Id?.Trim(), momento.Facoltativo, StringComparison.Ordinal))
                    return;
            throw new FormatException(
                $"la missione \"{chi}\": il facoltativo \"{momento.Facoltativo}\" non esiste");
        }

        static void ValidaBattute(string chi, BattuteNerina battute)
        {
            if (battute == null)
                throw new FormatException($"la missione \"{chi}\" non ha le battute di Nerina");
            if (string.IsNullOrWhiteSpace(battute.Alto))
                throw new FormatException($"la missione \"{chi}\": la battuta alta è vuota");
            if (string.IsNullOrWhiteSpace(battute.Pari))
                throw new FormatException($"la missione \"{chi}\": la battuta pari è vuota");
            if (string.IsNullOrWhiteSpace(battute.Basso))
                throw new FormatException($"la missione \"{chi}\": la battuta bassa è vuota");
        }
    }
}
