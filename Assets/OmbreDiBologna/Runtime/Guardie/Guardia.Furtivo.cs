using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// L'attacco silenzioso subito da una guardia: mentre la sequenza scorre resta ferma e non percepisce, al colpo cade
    /// qualunque sia la salute e il suo corpo resta a terra, dove le compagne possono trovarlo e mettersi a cercare.
    /// </summary>
    public sealed partial class Guardia
    {
        static readonly List<Guardia> corpi = new();

        /// <summary>La sequenza dell'attacco silenzioso che sta subendo, o null (resta anche da caduta, per la posa prona).</summary>
        public SequenzaFurtiva SequenzaSubita { get; private set; }
        /// <summary>Sta subendo un attacco silenzioso: non percepisce e non si muove.</summary>
        public bool Afferrata => SequenzaSubita != null;
        /// <summary>Il suo corpo è già stato trovato da una compagna.</summary>
        public bool CorpoTrovato { get; private set; }
        /// <summary>Quanti corpi di compagne ha trovato.</summary>
        public int CorpiTrovati { get; private set; }
        /// <summary>Le guardie abbattute, i cui corpi restano a terra.</summary>
        public static IReadOnlyList<Guardia> Corpi => corpi;

        /// <summary>Lucio l'ha afferrata: resta ferma dove sta finché la sequenza non la fa cadere.</summary>
        public void Afferra(SequenzaFurtiva sequenza)
        {
            SequenzaSubita = sequenza;
            InCombattimento = false;
            Ferma();
        }

        /// <summary>La vittima di un attacco silenzioso cade qualunque sia la salute; il corpo resta a terra.</summary>
        public void AbbattiInSilenzio()
        {
            if (combattente != null) combattente.AbbattiSubito();
            Abbatti();
        }

        /// <summary>Come vede Lucio e la vittima in questo fotogramma, per <see cref="ChiHaVisto"/>.</summary>
        public Osservatore ComeOsservatore(Vector3 piediLucio, float altezzaLucio, Vector3 piediVittima, float altezzaVittima)
        {
            var occhi = Occhi();
            return new Osservatore
            {
                Occhi = occhi,
                Avanti = transform.forward,
                Attenta = macchina.Attenta,
                ScopertaLucio = ParteScoperta(occhi, piediLucio, altezzaLucio),
                ScopertaVittima = ParteScoperta(occhi, piediVittima, altezzaVittima),
            };
        }

        /// <summary>
        /// I corpi delle compagne non ancora trovati: chi ne vede uno (prima con il campo visivo, poi con un raggio libero
        /// fino al punto a terra) va a cercare attorno a lui. Un corpo per fotogramma basta.
        /// </summary>
        void CercaCorpi()
        {
            if (configCombattimento == null) return;
            var occhi = Occhi();
            for (var i = 0; i < corpi.Count; i++)
            {
                var corpo = corpi[i];
                if (corpo == this || corpo.CorpoTrovato) continue;
                var punto = corpo.transform.position + Vector3.up * configCombattimento.AltezzaCorpoATerra;
                if (CampoVisivo.Visibilita(occhi, transform.forward, punto, 1f, false, macchina.Attenta, config)
                    < configCombattimento.VisibilitaCorpo) continue;
                if (Physics.Linecast(occhi, punto, ostacoli, QueryTriggerInteraction.Ignore)) continue;
                if (!macchina.TrovaCorpo(punto)) continue;
                corpo.SegnaTrovato();
                CorpiTrovati++;
                return;
            }
        }

        void SegnaTrovato() => CorpoTrovato = true;

        void OnDestroy()
        {
            corpi.Remove(this);
            attive.Remove(this);
        }
    }
}
