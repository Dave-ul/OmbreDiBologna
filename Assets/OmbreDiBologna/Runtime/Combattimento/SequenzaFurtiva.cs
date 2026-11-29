using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Quello che succede in questo fotogramma di un attacco silenzioso.</summary>
    public enum EventoFurtivo { Nessuno, Colpisce, Finito }

    /// <summary>
    /// Lo scorrere di un attacco silenzioso: dall'alto prima la piombata, poi l'animazione comune a tutti e tre; il colpo
    /// che fa cadere la vittima arriva una volta sola, e una volta sola arriva la fine.
    /// </summary>
    public sealed class SequenzaFurtiva
    {
        readonly ConfigCombattimento config;
        bool colpito;
        bool finita;

        public SequenzaFurtiva(TipoAttaccoFurtivo tipo, ConfigCombattimento config)
        {
            if (tipo == TipoAttaccoFurtivo.Nessuno)
                throw new ArgumentException("Una sequenza furtiva vuole un tipo di attacco.", nameof(tipo));
            this.config = config != null ? config : throw new ArgumentNullException(nameof(config));
            Tipo = tipo;
        }

        public TipoAttaccoFurtivo Tipo { get; }
        public float Tempo { get; private set; }
        /// <summary>Dalla piombata (se c'è) alla fine dell'animazione (s).</summary>
        public float Durata => InizioAnimazione + config.DurataFurtivo;
        /// <summary>Solo dall'alto, prima della fine della piombata.</summary>
        public bool InPiombata => Tipo == TipoAttaccoFurtivo.DallAlto && Tempo < config.DurataPiombata;
        /// <summary>La piombata da 0 a 1; senza piombata vale 1, come se fosse già passata.</summary>
        public float ProgressoPiombata => Tipo != TipoAttaccoFurtivo.DallAlto || config.DurataPiombata <= 0f
            ? 1f
            : Mathf.Clamp01(Tempo / config.DurataPiombata);
        /// <summary>L'animazione comune, dopo la piombata, da 0 a 1.</summary>
        public float ProgressoColpo => config.DurataFurtivo > 0f
            ? Mathf.Clamp01((Tempo - InizioAnimazione) / config.DurataFurtivo)
            : 0f;
        public bool Colpito => colpito;
        public bool Finita => finita;

        /// <summary>Il momento in cui la vittima cade, dall'inizio della sequenza (s).</summary>
        public float MomentoColpo => InizioAnimazione + config.MomentoColpoFurtivo;

        /// <summary>
        /// Avanza il tempo. Colpisce una volta sola, nel fotogramma in cui il tempo passa il momento del colpo anche se un
        /// dt grande salta tutto; Finito una volta sola alla fine, in un fotogramma successivo.
        /// </summary>
        public EventoFurtivo Aggiorna(float dt)
        {
            Tempo = Mathf.Min(Durata, Tempo + Mathf.Max(0f, dt));
            if (!colpito && Tempo >= MomentoColpo)
            {
                colpito = true;
                return EventoFurtivo.Colpisce;
            }
            if (finita || Tempo < Durata) return EventoFurtivo.Nessuno;
            finita = true;
            return EventoFurtivo.Finito;
        }

        /// <summary>Dove comincia l'animazione comune: dopo la piombata, se c'è.</summary>
        float InizioAnimazione => Tipo == TipoAttaccoFurtivo.DallAlto ? config.DurataPiombata : 0f;
    }
}
