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

        /// <summary>La notorietà pura, per chi deve seguirla da fuori (il canto di Bice in scena).</summary>
        public Notorieta Notorieta
        {
            get
            {
                if (notorieta == null) notorieta = new Notorieta(config);
                return notorieta;
            }
        }
        public float Punti => notorieta.Punti;
        public int Livello => notorieta.Livello;
        public int BandiDaAffiggere => notorieta.BandiDaAffiggere;
        public int Soldi => borsa != null ? borsa.Soldi : config != null ? config.SoldiIniziali : 0;
        /// <summary>I reati visti, per le prove.</summary>
        public int ReatiVisti { get; private set; }

        public void Imposta(ConfigNotorieta config) => this.config = config;

        void Awake()
        {
            notorieta = new Notorieta(config);
            borsa = new Borsa(config.SoldiIniziali);
        }

        /// <summary>Per le prove: parte con tanti punti, senza cambiare la notorietà che altri stanno seguendo (il canto di Bice).</summary>
        public void ImpostaPunti(float punti)
        {
            if (notorieta == null) notorieta = new Notorieta(config);
            notorieta.ImpostaPunti(punti);
        }

        /// <summary>Per le prove: la borsa parte con tanti soldi.</summary>
        public void ImpostaSoldi(int soldi) => borsa = new Borsa(soldi);

        /// <summary>La città intera lo sa: la notorietà va al massimo (la fuga del Guasto).</summary>
        public void PortaAlMassimo() => notorieta.PortaAlMassimo();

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

        public bool PagaCantastorie()
        {
            AssicuraBorsa();
            return notorieta.PagaCantastorie(borsa);
        }

        /// <summary>Il canto di Bice in piazza, senza soldi: abbassa la notorietà come un cantastorie pagato.</summary>
        public bool CantoDiBice()
        {
            if (notorieta == null) notorieta = new Notorieta(config);
            return notorieta.CantoDiBice();
        }

        /// <summary>Spende i soldi al mercante; falso se non bastano o la cifra non vale.</summary>
        public bool Spendi(int soldi)
        {
            AssicuraBorsa();
            return borsa.Spendi(soldi);
        }

        /// <summary>La borsa c'è anche fuori dal Play mode, quando Awake non è ancora passato (prove EditMode).</summary>
        void AssicuraBorsa()
        {
            if (borsa == null) borsa = new Borsa(config.SoldiIniziali);
        }
    }
}
