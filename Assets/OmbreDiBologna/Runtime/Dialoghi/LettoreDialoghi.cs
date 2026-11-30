using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace OmbreDiBologna
{
    /// <summary>
    /// Legge un dialogo da JSON e lo valida tutto prima della partita: id mancanti o doppi, personaggi sconosciuti, uscite che
    /// non portano a nessun nodo, nodi irraggiungibili, più di tre scelte, testi vuoti o secondi non positivi si fermano qui con
    /// un <see cref="FormatException"/> che dice quale nodo non va.
    /// </summary>
    public static class LettoreDialoghi
    {
        public const int MassimoScelte = 3;

        public static Dialogo Leggi(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new FormatException("il dialogo è vuoto");
            Dialogo dialogo;
            try
            {
                dialogo = JsonConvert.DeserializeObject<Dialogo>(json);
            }
            catch (JsonException errore)
            {
                throw new FormatException($"JSON non leggibile: {errore.Message}", errore);
            }
            if (dialogo == null) throw new FormatException("il dialogo è vuoto");

            if (string.IsNullOrWhiteSpace(dialogo.Id)) throw new FormatException("manca l'id del dialogo");
            if (dialogo.Nodi == null || dialogo.Nodi.Count == 0)
                throw new FormatException($"il dialogo \"{dialogo.Id}\" non ha nodi");
            if (string.IsNullOrWhiteSpace(dialogo.Iniziale))
                throw new FormatException($"il dialogo \"{dialogo.Id}\" non ha il nodo iniziale");
            dialogo.Personaggi ??= new Dictionary<string, string>();

            var nodi = Indice(dialogo);
            foreach (var nodo in dialogo.Nodi) ValidaNodo(dialogo, nodo);
            foreach (var nodo in dialogo.Nodi) ValidaUscite(dialogo, nodo, nodi);
            if (!nodi.Contains(dialogo.Iniziale))
                throw new FormatException($"il dialogo \"{dialogo.Id}\": il nodo iniziale \"{dialogo.Iniziale}\" non esiste");
            ValidaRaggiungibili(dialogo, nodi);
            return dialogo;
        }

        /// <summary>Gli id dei nodi già visti: un id doppio renderebbe ambigua ogni uscita.</summary>
        static HashSet<string> Indice(Dialogo dialogo)
        {
            var nodi = new HashSet<string>(StringComparer.Ordinal);
            foreach (var nodo in dialogo.Nodi)
            {
                if (nodo == null) throw new FormatException($"il dialogo \"{dialogo.Id}\": un nodo è vuoto");
                if (string.IsNullOrWhiteSpace(nodo.Id))
                    throw new FormatException($"il dialogo \"{dialogo.Id}\": un nodo è senza l'id");
                if (!nodi.Add(nodo.Id))
                    throw new FormatException($"il dialogo \"{dialogo.Id}\": l'id \"{nodo.Id}\" è ripetuto");
            }
            return nodi;
        }

        static void ValidaNodo(Dialogo dialogo, BattutaDialogo nodo)
        {
            if (string.IsNullOrWhiteSpace(nodo.Testo))
                throw new FormatException($"il nodo \"{nodo.Id}\" non ha testo");
            if (nodo.Secondi <= 0f)
                throw new FormatException($"il nodo \"{nodo.Id}\": i secondi devono essere maggiore di zero");
            if (string.IsNullOrWhiteSpace(nodo.Chi) || !dialogo.Personaggi.ContainsKey(nodo.Chi))
                throw new FormatException($"il nodo \"{nodo.Id}\" parla con \"{nodo.Chi}\", che non è fra i personaggi");
            nodo.Scelte ??= new List<SceltaDialogo>();
            if (nodo.Scelte.Count > MassimoScelte)
                throw new FormatException($"il nodo \"{nodo.Id}\" ha {nodo.Scelte.Count} scelte: al massimo {MassimoScelte}");
            foreach (var scelta in nodo.Scelte)
            {
                if (scelta == null) throw new FormatException($"il nodo \"{nodo.Id}\": una scelta è vuota");
                if (string.IsNullOrWhiteSpace(scelta.Testo))
                    throw new FormatException($"il nodo \"{nodo.Id}\": una scelta non ha testo");
                if (string.IsNullOrWhiteSpace(scelta.Prossimo))
                    throw new FormatException($"il nodo \"{nodo.Id}\": la scelta \"{scelta.Testo}\" non porta a nessun nodo");
            }
        }

        static void ValidaUscite(Dialogo dialogo, BattutaDialogo nodo, HashSet<string> nodi)
        {
            if (!string.IsNullOrWhiteSpace(nodo.Prossimo) && !nodi.Contains(nodo.Prossimo))
                throw new FormatException($"il nodo \"{nodo.Id}\" manda a \"{nodo.Prossimo}\", che non esiste");
            foreach (var scelta in nodo.Scelte)
                if (!nodi.Contains(scelta.Prossimo))
                    throw new FormatException(
                        $"il nodo \"{nodo.Id}\": la scelta \"{scelta.Testo}\" manda a \"{scelta.Prossimo}\", che non esiste");
        }

        /// <summary>Ogni nodo si deve poter raggiungere dal primo: un nodo orfano è un testo che nessuno leggerà mai.</summary>
        static void ValidaRaggiungibili(Dialogo dialogo, HashSet<string> nodi)
        {
            var visti = new HashSet<string>(StringComparer.Ordinal) { dialogo.Iniziale };
            var coda = new Queue<string>();
            coda.Enqueue(dialogo.Iniziale);
            while (coda.Count > 0)
            {
                var nodo = dialogo.Nodo(coda.Dequeue());
                if (nodo == null) continue;
                foreach (var prossimo in Uscite(nodo))
                    if (!string.IsNullOrWhiteSpace(prossimo) && visti.Add(prossimo))
                        coda.Enqueue(prossimo);
            }
            foreach (var nodo in dialogo.Nodi)
                if (!visti.Contains(nodo.Id))
                    throw new FormatException($"il nodo \"{nodo.Id}\" non si raggiunge da \"{dialogo.Iniziale}\"");
        }

        static IEnumerable<string> Uscite(BattutaDialogo nodo)
        {
            yield return nodo.Prossimo;
            foreach (var scelta in nodo.Scelte) yield return scelta.Prossimo;
        }
    }
}
