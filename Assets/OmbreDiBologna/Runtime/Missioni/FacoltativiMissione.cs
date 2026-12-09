using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Le tappe facoltative di una missione: valgono solo mentre l'obiettivo principale indicato è attivo, si prendono in
    /// qualsiasi ordine e non fanno mai fallire niente. Quelle non prese quando l'intervallo finisce restano perse; i nomi
    /// dei presi si salvano per il conto di Nerina.
    /// </summary>
    public sealed class FacoltativiMissione
    {
        readonly HashSet<string> compiuti = new(StringComparer.Ordinal);
        readonly List<string> ordine = new();

        public FacoltativiMissione(Missione missione) =>
            Missione = missione != null ? missione : throw new ArgumentNullException(nameof(missione));

        public Missione Missione { get; }

        /// <summary>Gli id dei facoltativi presi, nell'ordine in cui sono stati presi.</summary>
        public IReadOnlyList<string> Compiuti => ordine;

        public event Action<string> Completato;

        /// <summary>Vero se la tappa vale mentre è attivo l'obiettivo principale con quell'indice.</summary>
        public static bool Attivo(ObiettivoMissione facoltativo, int indiceObiettivo) =>
            facoltativo != null && indiceObiettivo >= facoltativo.DaObiettivo &&
            indiceObiettivo <= facoltativo.AObiettivo;

        public bool Fatto(string id) => !string.IsNullOrWhiteSpace(id) && compiuti.Contains(id.Trim());

        /// <summary>Rimette i facoltativi di un salvataggio: quelli che la missione non ha si scartano.</summary>
        public void Riprendi(IEnumerable<string> salvati)
        {
            if (salvati == null) return;
            foreach (var id in salvati)
            {
                var pulito = id?.Trim();
                if (string.IsNullOrEmpty(pulito) || compiuti.Contains(pulito)) continue;
                if (Cerca(pulito) == null) continue;
                compiuti.Add(pulito);
                ordine.Add(pulito);
            }
        }

        /// <summary>
        /// Un passo: prende i facoltativi attivi il cui oggetto è appena stato raccolto, o il cui luogo è stato raggiunto.
        /// Lo stesso id non si segna due volte.
        /// </summary>
        public void Aggiorna(int indiceObiettivo, in StatoMondoMissione mondo)
        {
            if (Missione.Facoltativi == null) return;
            foreach (var facoltativo in Missione.Facoltativi)
            {
                if (!Attivo(facoltativo, indiceObiettivo) || Fatto(facoltativo.Id)) continue;
                if (!Preso(facoltativo, mondo)) continue;
                var id = facoltativo.Id.Trim();
                compiuti.Add(id);
                ordine.Add(id);
                Completato?.Invoke(id);
            }
        }

        static bool Preso(ObiettivoMissione facoltativo, in StatoMondoMissione mondo) => facoltativo.Tipo switch
        {
            TipoObiettivo.Ruba => string.Equals(mondo.OggettoRubato, facoltativo.IdBersaglio, StringComparison.Ordinal),
            TipoObiettivo.Raggiungi => DistanzaInPianta(mondo.PosizioneLucio, mondo.PosizioneBersaglio) <= facoltativo.Raggio,
            TipoObiettivo.Elimina => Abbattuto(mondo.BersagliAbbattuti, facoltativo.IdBersaglio),
            _ => false,
        };

        static bool Abbattuto(IReadOnlyCollection<string> abbattuti, string id)
        {
            if (abbattuti == null || string.IsNullOrWhiteSpace(id)) return false;
            foreach (var altro in abbattuti)
                if (string.Equals(altro, id, StringComparison.Ordinal)) return true;
            return false;
        }

        ObiettivoMissione Cerca(string id)
        {
            if (Missione.Facoltativi == null) return null;
            foreach (var facoltativo in Missione.Facoltativi)
                if (facoltativo != null && string.Equals(facoltativo.Id?.Trim(), id, StringComparison.Ordinal))
                    return facoltativo;
            return null;
        }

        static float DistanzaInPianta(Vector3 a, Vector3 b)
        {
            var dx = a.x - b.x;
            var dz = a.z - b.z;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }
    }
}
