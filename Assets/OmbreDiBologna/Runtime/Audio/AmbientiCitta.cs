using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// I quattro ambienti della città, a due dimensioni: la voce della folla (popolani vicini), l'acqua del canale o del
    /// fiume più vicino, la ruota del mulino più vicina e i grilli di notte. I pesi vengono da
    /// <see cref="MiscelaAmbienti"/> e le sorgenti si avvicinano al loro volume in <see cref="ConfigAudio.DissolvenzaAmbienti"/>.
    /// </summary>
    public sealed class AmbientiCitta : MonoBehaviour
    {
        [SerializeField] ConfigAudio config;
        [SerializeField] BancaAudio banca;
        [Tooltip("Le ruote dei mulini: bastano i centri, per la distanza.")]
        [SerializeField] Vector3[] mulini = Array.Empty<Vector3>();

        ControlloreLucio lucio;
        AudioSource folla;
        AudioSource acqua;
        AudioSource mulino;
        AudioSource grilli;
        float acquaPiuVicina;
        float mulinoPiuVicino;

        /// <summary>I pesi dell'ultimo fotogramma, per le prove.</summary>
        public PesiAmbienti Pesi { get; private set; }
        public int PopolaniVicini { get; private set; }

        public void Imposta(ConfigAudio config, BancaAudio banca, Vector3[] mulini)
        {
            this.config = config;
            this.banca = banca;
            this.mulini = mulini ?? Array.Empty<Vector3>();
        }

        void Awake()
        {
            lucio = FindAnyObjectByType<ControlloreLucio>();
            folla = Crea("Folla", banca?.FollaMercato);
            acqua = Crea("Acqua", banca?.AcquaFiume);
            mulino = Crea("Mulino", banca?.MulinoRuota);
            grilli = Crea("Grilli", banca?.GrilliNotte);
        }

        AudioSource Crea(string nome, AudioClip clip)
        {
            var oggetto = new GameObject(nome);
            oggetto.transform.SetParent(transform, false);
            var sorgente = oggetto.AddComponent<AudioSource>();
            sorgente.clip = clip;
            sorgente.loop = true;
            sorgente.playOnAwake = false;
            sorgente.spatialBlend = 0f;
            sorgente.volume = 0f;
            if (clip != null) sorgente.Play();
            return sorgente;
        }

        void Update()
        {
            if (config == null || lucio == null) return;
            PopolaniVicini = ContaPopolani();
            acquaPiuVicina = DistanzaAcqua();
            mulinoPiuVicino = DistanzaMulino();
            var notte = CicloGiornoNotte.Corrente != null ? CicloGiornoNotte.Corrente.Stato.PesoNotte : 0f;
            Pesi = MiscelaAmbienti.Calcola(PopolaniVicini, acquaPiuVicina, mulinoPiuVicino, notte, config);
            Avvicina(folla, Pesi.Folla * config.VolumeFolla);
            Avvicina(acqua, Pesi.Acqua * config.VolumeAcqua);
            Avvicina(mulino, Pesi.Mulino * config.VolumeMulino);
            Avvicina(grilli, Pesi.Grilli * config.VolumeGrilli);
        }

        /// <summary>I popolani entro <see cref="ConfigAudio.RaggioFolla"/> in pianta, come li conta l'occultamento nella folla.</summary>
        int ContaPopolani()
        {
            var vicini = 0;
            var piedi = lucio.transform.position;
            var raggio = config.RaggioFolla * config.RaggioFolla;
            foreach (var popolano in Popolano.Attivi)
            {
                if (popolano == null) continue;
                var punto = popolano.transform.position;
                var dx = punto.x - piedi.x;
                var dz = punto.z - piedi.z;
                if (dx * dx + dz * dz <= raggio) vicini++;
            }
            return vicini;
        }

        float DistanzaAcqua()
        {
            var piedi = lucio.transform.position;
            var migliore = float.PositiveInfinity;
            foreach (var specchio in Acqua.Attive)
            {
                if (specchio == null) continue;
                var punto = specchio.transform.position;
                var distanza = new Vector2(punto.x - piedi.x, punto.z - piedi.z).magnitude;
                if (distanza < migliore) migliore = distanza;
            }
            return migliore;
        }

        float DistanzaMulino()
        {
            var piedi = lucio.transform.position;
            var migliore = float.PositiveInfinity;
            foreach (var mulinoVicino in mulini)
            {
                var distanza = new Vector2(mulinoVicino.x - piedi.x, mulinoVicino.z - piedi.z).magnitude;
                if (distanza < migliore) migliore = distanza;
            }
            return migliore;
        }

        void Avvicina(AudioSource sorgente, float bersaglio)
        {
            if (sorgente == null) return;
            var passo = Time.unscaledDeltaTime / Mathf.Max(0.01f, config.DissolvenzaAmbienti);
            sorgente.volume = Mathf.MoveTowards(sorgente.volume, bersaglio, passo);
        }

        void OnDrawGizmosSelected()
        {
            if (config == null) return;
            Gizmos.color = new Color(0.3f, 0.7f, 0.9f, 0.4f);
            Gizmos.DrawWireSphere(transform.position, config.RaggioFolla);
        }
    }
}
