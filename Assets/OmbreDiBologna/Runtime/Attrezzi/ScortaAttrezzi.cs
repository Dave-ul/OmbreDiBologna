using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Quanti coltelli, bombe di fumo e tiri di rampino ha Lucio: ogni uso ne scala uno e rispetta l'intervallo del tipo,
    /// la ricarica dal mercante non supera il massimo.
    /// </summary>
    public sealed class ScortaAttrezzi
    {
        readonly ConfigAttrezzi config;
        readonly int[] quanti = new int[TipiAttrezzo.Tutti.Length];
        readonly float[] prossimoUso = new float[TipiAttrezzo.Tutti.Length];

        public ScortaAttrezzi(ConfigAttrezzi config)
        {
            this.config = config;
            for (var i = 0; i < TipiAttrezzo.Tutti.Length; i++)
            {
                quanti[i] = config.Parametri(TipiAttrezzo.Tutti[i]).Iniziali;
                prossimoUso[i] = float.NegativeInfinity;
            }
        }

        public int Quanti(TipoAttrezzo tipo) => quanti[(int)tipo];

        /// <summary>Ce n'è almeno uno e è passato l'intervallo dall'ultimo uso dello stesso tipo.</summary>
        public bool PuoUsare(TipoAttrezzo tipo, float ora) => Quanti(tipo) > 0 && ora >= prossimoUso[(int)tipo];

        /// <summary>Toglie un pezzo se si può usarlo; falso (senza consumare) a scorta zero o dentro l'intervallo.</summary>
        public bool Usa(TipoAttrezzo tipo, float ora)
        {
            if (!PuoUsare(tipo, ora)) return false;
            quanti[(int)tipo]--;
            prossimoUso[(int)tipo] = ora + config.Parametri(tipo).IntervalloUso;
            return true;
        }

        /// <summary>Porta la scorta a un valore letto dal salvataggio, dentro i limiti della config.</summary>
        public void Imposta(TipoAttrezzo tipo, int quanti) =>
            this.quanti[(int)tipo] = Mathf.Clamp(quanti, 0, config.Parametri(tipo).Massimi);

        /// <summary>Quanti pezzi mancano al massimo.</summary>
        public int Mancanti(TipoAttrezzo tipo) => Mathf.Max(0, config.Parametri(tipo).Massimi - Quanti(tipo));

        /// <summary>Aggiunge fino al massimo; restituisce quanti pezzi ha aggiunto davvero.</summary>
        public int Ricarica(TipoAttrezzo tipo, int quante)
        {
            if (quante <= 0) return 0;
            var aggiunti = Mathf.Min(quante, Mancanti(tipo));
            quanti[(int)tipo] += aggiunti;
            return aggiunti;
        }
    }
}
