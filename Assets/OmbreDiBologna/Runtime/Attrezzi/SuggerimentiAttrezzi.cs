using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Il suggerimento dei tasti: quale attrezzo usare, o che conviene cambiarlo.</summary>
    public enum SuggerimentoAttrezzo
    {
        /// <summary>Niente da dire.</summary>
        Nessuno = 0,
        Coltelli = 1,
        Fumo = 2,
        Rampino = 3,
        CambioAttrezzo = 4,
    }

    /// <summary>
    /// I suggerimenti dei tasti: ognuno si mostra la prima volta che serve e mai più. La maschera dice quali sono
    /// già stati visti; si salva in un intero e si rilegge per non ripetere la lezione dopo un caricamento.
    /// </summary>
    public sealed class SuggerimentiAttrezzi
    {
        public const int Quanti = 5;

        readonly bool[] visti = new bool[Quanti];

        /// <summary>Vero se quel suggerimento è già stato mostrato almeno una volta.</summary>
        public bool Visto(SuggerimentoAttrezzo suggerimento)
        {
            var indice = Indice(suggerimento);
            return indice >= 0 && visti[indice];
        }

        /// <summary>
        /// Il suggerimento da mostrare per questo bisogno: lui stesso la prima volta, poi <see cref="SuggerimentoAttrezzo.Nessuno"/>.
        /// </summary>
        public SuggerimentoAttrezzo Suggerisci(SuggerimentoAttrezzo bisogno)
        {
            var indice = Indice(bisogno);
            if (indice < 0 || visti[indice]) return SuggerimentoAttrezzo.Nessuno;
            visti[indice] = true;
            return bisogno;
        }

        /// <summary>Quali suggerimenti sono già stati visti, per il salvataggio; 0 vuol dire nessuno.</summary>
        public int Maschera
        {
            get
            {
                var maschera = 0;
                for (var i = 1; i < Quanti; i++)
                    if (visti[i])
                        maschera |= 1 << i;
                return maschera;
            }
        }

        /// <summary>Rilegge la maschera salvata; i bit dei suggerimenti che non esistono si ignorano.</summary>
        public void Imposta(int maschera)
        {
            if (maschera <= 0) return;
            for (var i = 1; i < Quanti; i++) visti[i] = (maschera & (1 << i)) != 0;
        }

        static int Indice(SuggerimentoAttrezzo suggerimento)
        {
            var indice = (int)suggerimento;
            return indice > 0 && indice < Quanti ? indice : -1;
        }
    }
}
