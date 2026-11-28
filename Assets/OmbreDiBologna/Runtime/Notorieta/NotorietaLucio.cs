using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Su Lucio: la sua <see cref="Notorieta"/> e la <see cref="Borsa"/>. Un reato conta solo se una guardia lo vede abbastanza
    /// (<see cref="ConfigNotorieta.VisibilitaTestimone"/>, nascondigli compresi); l'avvistamento lo segna il <see cref="GestoreCaccia"/>.
    /// </summary>
    public sealed class NotorietaLucio : MonoBehaviour
    {
        [SerializeField] ConfigNotorieta config;

        Notorieta notorieta;
        Borsa borsa;

        public ConfigNotorieta Config => config;
        public float Punti => notorieta.Punti;
        public int Livello => notorieta.Livello;
        public int BandiDaAffiggere => notorieta.BandiDaAffiggere;
        public int Soldi => borsa.Soldi;
        /// <summary>I reati visti, per le prove.</summary>
        public int ReatiVisti { get; private set; }

        public void Imposta(ConfigNotorieta config) => this.config = config;

        void Awake()
        {
            notorieta = new Notorieta(config);
            borsa = new Borsa(config.SoldiIniziali);
        }

        /// <summary>Per le prove: parte con tanti punti.</summary>
        public void ImpostaPunti(float punti) => notorieta = new Notorieta(config, punti);

        /// <summary>Vero se una guardia lo vede abbastanza da fare da testimone.</summary>
        public bool Visto() => Notorieta.Visto(Guardia.Attive.Select(g => g.UltimaVisibilita), config.VisibilitaTestimone);

        /// <summary>Un reato appena fatto: alza la notorietà se qualcuno l'ha visto.</summary>
        public bool Segnala(Reato reato)
        {
            if (!Visto()) return false;
            Commetti(reato);
            return true;
        }

        /// <summary>Un reato già visto, come l'avvistamento che fa cominciare la caccia.</summary>
        public void Commetti(Reato reato)
        {
            notorieta.Commetti(reato);
            ReatiVisti++;
        }

        public bool StrappaBando()
        {
            var visto = Visto();
            if (visto) ReatiVisti++;
            return notorieta.StrappaBando(visto);
        }

        public bool PagaCantastorie() => notorieta.PagaCantastorie(borsa);
    }
}
