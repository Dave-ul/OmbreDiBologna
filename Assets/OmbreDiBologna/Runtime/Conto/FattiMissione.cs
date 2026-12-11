using System;
using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>
    /// Che cosa è successo in una missione, per il conto di Nerina: i nodi di dialogo raggiunti, i facoltativi presi, gli
    /// obiettivi durante i quali una guardia è stata in caccia e le guardie abbattute che non erano bersagli. Ogni fatto
    /// ricorda l'obiettivo in cui è successo, così dopo un Riprova o un Riprendi si tengono solo quelli già chiusi.
    /// </summary>
    public sealed class FattiMissione
    {
        readonly Dictionary<string, int> nodi = new(StringComparer.Ordinal);
        readonly Dictionary<string, int> facoltativi = new(StringComparer.Ordinal);
        readonly HashSet<int> obiettiviConCaccia = new();
        readonly List<GuardiaCaduta> abbattute = new();

        readonly struct GuardiaCaduta
        {
            public GuardiaCaduta(int indice, bool bersaglio)
            {
                Indice = indice;
                Bersaglio = bersaglio;
            }

            public int Indice { get; }

            public bool Bersaglio { get; }
        }

        public int GuardieAbbattuteNonBersaglio
        {
            get
            {
                var quante = 0;
                foreach (var caduta in abbattute)
                    if (!caduta.Bersaglio) quante++;
                return quante;
            }
        }

        public int GuardieBersaglio
        {
            get
            {
                var quante = 0;
                foreach (var caduta in abbattute)
                    if (caduta.Bersaglio) quante++;
                return quante;
            }
        }

        public IReadOnlyCollection<string> Nodi => nodi.Keys;

        public IReadOnlyCollection<string> Facoltativi => facoltativi.Keys;

        public IReadOnlyCollection<int> ObiettiviConCaccia => obiettiviConCaccia;

        /// <summary>Segna che Lucio ha raggiunto quel nodo del dialogo; niente se il dialogo o il nodo è vuoto.</summary>
        public void SegnaNodo(string dialogo, string nodo, int indiceObiettivo = 0)
        {
            if (string.IsNullOrWhiteSpace(dialogo) || string.IsNullOrWhiteSpace(nodo)) return;
            var chiave = Chiave(dialogo, nodo);
            var indice = Math.Max(0, indiceObiettivo);
            if (nodi.TryGetValue(chiave, out var primo)) nodi[chiave] = Math.Min(primo, indice);
            else nodi[chiave] = indice;
        }

        public void SegnaFacoltativo(string id, int indiceObiettivo = 0)
        {
            if (string.IsNullOrWhiteSpace(id)) return;
            var chiave = id.Trim();
            var indice = Math.Max(0, indiceObiettivo);
            if (facoltativi.TryGetValue(chiave, out var primo)) facoltativi[chiave] = Math.Min(primo, indice);
            else facoltativi[chiave] = indice;
        }

        /// <summary>Segna che durante l'obiettivo (indice da zero) almeno una guardia è stata in caccia.</summary>
        public void SegnaCaccia(int indiceObiettivo)
        {
            if (indiceObiettivo >= 0) obiettiviConCaccia.Add(indiceObiettivo);
        }

        /// <summary>Una guardia abbattuta: il bersaglio della missione non pesa, le altre sì.</summary>
        public void GuardiaAbbattuta(bool eraBersaglio, int indiceObiettivo = 0) =>
            abbattute.Add(new GuardiaCaduta(Math.Max(0, indiceObiettivo), eraBersaglio));

        /// <summary>
        /// Dopo un Riprova o un Riprendi restano i fatti degli obiettivi chiusi (indice minore di quello da cui si riparte):
        /// quelli dell'obiettivo ripreso si rifanno da capo, e non si sommano due volte al conto.
        /// </summary>
        public void TieniFinoA(int indiceObiettivo)
        {
            var confine = Math.Max(0, indiceObiettivo);
            TieniSotto(nodi, confine);
            TieniSotto(facoltativi, confine);
            obiettiviConCaccia.RemoveWhere(indice => indice >= confine);
            abbattute.RemoveAll(caduta => caduta.Indice >= confine);
        }

        static void TieniSotto(Dictionary<string, int> fatti, int confine)
        {
            var daTogliere = new List<string>();
            foreach (var coppia in fatti)
                if (coppia.Value >= confine)
                    daTogliere.Add(coppia.Key);
            foreach (var chiave in daTogliere) fatti.Remove(chiave);
        }

        public bool NodoRaggiunto(string dialogo, string nodo) =>
            !string.IsNullOrWhiteSpace(dialogo) && !string.IsNullOrWhiteSpace(nodo) &&
            nodi.ContainsKey(Chiave(dialogo, nodo));

        public bool FacoltativoPreso(string id) =>
            !string.IsNullOrWhiteSpace(id) && facoltativi.ContainsKey(id.Trim());

        public bool ObiettivoConCaccia(int indiceObiettivo) => obiettiviConCaccia.Contains(indiceObiettivo);

        static string Chiave(string dialogo, string nodo) => dialogo.Trim() + "/" + nodo.Trim();
    }

    /// <summary>Quanto vale ogni momento di una missione e il totale della missione.</summary>
    public sealed class ValutazioneMissione
    {
        readonly Dictionary<string, int> momenti;

        public ValutazioneMissione(string missione, Dictionary<string, int> momenti)
        {
            Missione = missione;
            this.momenti = momenti ?? new Dictionary<string, int>(StringComparer.Ordinal);
            var totale = 0;
            foreach (var valore in this.momenti.Values) totale += valore;
            Totale = totale;
        }

        public string Missione { get; }

        public IReadOnlyDictionary<string, int> Momenti => momenti;

        public int Totale { get; }

        /// <summary>Il valore del momento con quell'id; zero se non c'è o non ha regola.</summary>
        public int Valore(string idMomento) =>
            !string.IsNullOrWhiteSpace(idMomento) && momenti.TryGetValue(idMomento, out var valore) ? valore : 0;
    }
}
