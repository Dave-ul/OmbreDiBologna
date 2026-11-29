using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il mercante che ricarica gli attrezzi: il prezzo è la somma dei pezzi mancanti per il prezzo unitario, e con i soldi
    /// che ci sono si riempie prima la scorta dei coltelli, poi quella del fumo, poi quella del rampino.
    /// </summary>
    public static class Bottega
    {
        /// <summary>Quanto costa portare la scorta al massimo.</summary>
        public static int CostoRicarica(ScortaAttrezzi scorta, ConfigAttrezzi config)
        {
            var costo = 0;
            foreach (var tipo in TipiAttrezzo.Tutti) costo += scorta.Mancanti(tipo) * config.Parametri(tipo).PrezzoUnita;
            return costo;
        }

        /// <summary>
        /// Compra quanti pezzi i soldi permettono, nell'ordine dei <see cref="TipiAttrezzo.Tutti"/>; restituisce il totale
        /// aggiunto e quanti soldi ha speso. Con zero soldi (o meno) non compra niente.
        /// </summary>
        public static int Ricarica(ScortaAttrezzi scorta, int soldiDisponibili, ConfigAttrezzi config, out int spesi)
        {
            spesi = 0;
            if (soldiDisponibili <= 0) return 0;
            var aggiunti = 0;
            foreach (var tipo in TipiAttrezzo.Tutti)
            {
                var mancanti = scorta.Mancanti(tipo);
                if (mancanti <= 0) continue;
                var prezzo = config.Parametri(tipo).PrezzoUnita;
                if (prezzo <= 0)
                {
                    aggiunti += scorta.Ricarica(tipo, mancanti);
                    continue;
                }
                var comprabili = Mathf.Min(mancanti, (soldiDisponibili - spesi) / prezzo);
                if (comprabili <= 0) continue;
                aggiunti += scorta.Ricarica(tipo, comprabili);
                spesi += comprabili * prezzo;
            }
            return aggiunti;
        }
    }
}
