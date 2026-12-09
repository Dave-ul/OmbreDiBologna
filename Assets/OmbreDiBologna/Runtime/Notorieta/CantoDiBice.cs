using System;
using System.Collections.Generic;

namespace OmbreDiBologna
{
    /// <summary>
    /// Segue un <see cref="AvanzamentoMissione"/>: quando finisce l'obiettivo che ha <see cref="ObiettivoMissione.CantoDiBice"/>,
    /// la notorietà cala come pagando un cantastorie, ma senza soldi. Lo stesso obiettivo canta una volta sola, anche dopo un
    /// Riprova o una ripresa da quel punto, perché l'indice già cantato resta segnato.
    /// </summary>
    public sealed class CantoDiBice
    {
        readonly AvanzamentoMissione avanzamento;
        readonly Notorieta notorieta;
        readonly HashSet<int> cantati = new();

        public CantoDiBice(AvanzamentoMissione avanzamento, Notorieta notorieta)
        {
            this.avanzamento = avanzamento ?? throw new ArgumentNullException(nameof(avanzamento));
            this.notorieta = notorieta ?? throw new ArgumentNullException(nameof(notorieta));
            avanzamento.ObiettivoCompletato += SuObiettivo;
        }

        /// <summary>Quanti obiettivi hanno già fatto cantare Bice.</summary>
        public int Cantati => cantati.Count;

        /// <summary>Smetti di seguire l'avanzamento.</summary>
        public void Stacca() => avanzamento.ObiettivoCompletato -= SuObiettivo;

        void SuObiettivo(int indice)
        {
            var obiettivi = avanzamento.Missione.Obiettivi;
            if (obiettivi == null || indice < 0 || indice >= obiettivi.Count) return;
            var obiettivo = obiettivi[indice];
            if (obiettivo == null || !obiettivo.CantoDiBice || !cantati.Add(indice)) return;
            notorieta.CantoDiBice();
        }
    }
}
