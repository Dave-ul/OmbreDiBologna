using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Come stanno le guardie in questo fotogramma, viste tutte insieme.</summary>
    public struct SituazioneCaccia
    {
        /// <summary>Almeno una guardia è in caccia.</summary>
        public bool QualcunaInCaccia;
        /// <summary>Almeno una guardia è in caccia o lo sta cercando.</summary>
        public bool QualcunaCoinvolta;
        /// <summary>Almeno una guardia in caccia lo vede.</summary>
        public bool QualcunaLoVede;
        public Vector3 PosizioneLucio;
    }

    public enum EsitoCaccia { Niente, Iniziata, Chiusa }

    /// <summary>
    /// La caccia di tutte le guardie insieme: comincia quando la prima è in caccia e si chiude quando Lucio resta fuori dalla vista
    /// delle guardie in caccia per <see cref="ConfigNotorieta.TempoFuga"/> (la fuga riesce), o quando nessuna lo cerca più.
    /// </summary>
    public sealed class CacciaComune
    {
        readonly ConfigNotorieta config;

        public CacciaComune(ConfigNotorieta config) => this.config = config;

        public bool InCorso { get; private set; }
        /// <summary>Secondi passati dall'ultima volta che una guardia in caccia l'ha visto.</summary>
        public float FuoriVista { get; private set; }
        public Vector3 UltimoAvvistamento { get; private set; }
        public int Cacce { get; private set; }
        public int FugheRiuscite { get; private set; }

        public EsitoCaccia Aggiorna(in SituazioneCaccia situazione, float dt)
        {
            if (!InCorso)
            {
                if (!situazione.QualcunaInCaccia) return EsitoCaccia.Niente;
                InCorso = true;
                Cacce++;
                Avvistato(situazione.PosizioneLucio);
                return EsitoCaccia.Iniziata;
            }
            if (situazione.QualcunaLoVede) Avvistato(situazione.PosizioneLucio);
            else FuoriVista += dt;
            if (situazione.QualcunaCoinvolta && FuoriVista < config.TempoFuga) return EsitoCaccia.Niente;
            InCorso = false;
            FugheRiuscite++;
            return EsitoCaccia.Chiusa;
        }

        void Avvistato(Vector3 dove)
        {
            UltimoAvvistamento = dove;
            FuoriVista = 0f;
        }
    }
}
