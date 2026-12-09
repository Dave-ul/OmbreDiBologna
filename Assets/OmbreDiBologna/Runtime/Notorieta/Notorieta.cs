using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Le cose illegali che, viste da una guardia, alzano la notorietà.</summary>
    public enum Reato { Avvistato, Lancio, TaglioPanni, StrappoBando, Aggressione, Uccisione }

    /// <summary>
    /// Quanto Lucio è noto alle guardie, da 0 a <see cref="ConfigNotorieta.Massimo"/>: sale coi reati visti, scende strappando bandi
    /// senza testimoni o pagando un cantastorie. Il livello conta le soglie superate e dice quante guardie lo cercano
    /// (<see cref="Rinforzi"/>); sui muri c'è un bando per ogni strappo che serve per tornare a zero.
    /// </summary>
    public sealed class Notorieta
    {
        /// <summary>Contro gli arrotondamenti: 30 punti con 15 a bando sono due bandi, non tre.</summary>
        const float Margine = 1e-4f;

        readonly ConfigNotorieta config;

        public Notorieta(ConfigNotorieta config, float punti = 0f)
        {
            this.config = config;
            Punti = Mathf.Clamp(punti, 0f, config.Massimo);
        }

        public float Punti { get; private set; }

        public int Livello
        {
            get
            {
                var livello = 0;
                foreach (var soglia in config.Soglie)
                    if (Punti >= soglia) livello++;
                return livello;
            }
        }

        public int BandiDaAffiggere => Punti <= 0f ? 0 : Mathf.CeilToInt(Punti / config.RiduzioneBando - Margine);

        public static int LivelloMassimo(ConfigNotorieta config) => config.Soglie.Length;

        /// <summary>Vero se almeno una guardia lo vede abbastanza da fare da testimone.</summary>
        public static bool Visto(IEnumerable<float> visibilita, float soglia)
        {
            foreach (var v in visibilita)
                if (v > 0f && v >= soglia) return true;
            return false;
        }

        public void Commetti(Reato reato) => Punti = Mathf.Min(config.Massimo, Punti + config.Punti(reato));

        /// <summary>Per le prove: riporta i punti a un valore, dentro i limiti.</summary>
        public void ImpostaPunti(float punti) => Punti = Mathf.Clamp(punti, 0f, config.Massimo);

        /// <summary>La città intera lo sa (la fuga del Guasto): si sale al massimo, a qualunque punto si fosse.</summary>
        public void PortaAlMassimo() => Punti = config.Massimo;

        /// <summary>Senza testimoni abbassa la notorietà e restituisce vero; visto, è un reato.</summary>
        public bool StrappaBando(bool visto)
        {
            if (visto)
            {
                Commetti(Reato.StrappoBando);
                return false;
            }
            Riduci(config.RiduzioneBando);
            return true;
        }

        /// <summary>
        /// Il canto di Bice in piazza: come un cantastorie pagato, ma senza borsa. Chi non è noto non canta e non si tocca
        /// niente; restituisce vero se la notorietà è scesa.
        /// </summary>
        public bool CantoDiBice()
        {
            if (Punti <= 0f) return false;
            Riduci(config.RiduzioneCantastorie);
            return true;
        }

        /// <summary>Paga il cantastorie, che canta un'altra storia e fa dimenticare Lucio; chi non è noto non paga.</summary>
        public bool PagaCantastorie(Borsa borsa)
        {
            if (Punti <= 0f || !borsa.Spendi(config.CostoCantastorie)) return false;
            Riduci(config.RiduzioneCantastorie);
            return true;
        }

        void Riduci(float punti) => Punti = Mathf.Max(0f, Punti - punti);
    }
}
