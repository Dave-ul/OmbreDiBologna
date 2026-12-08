using System.Collections;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Le campane della città: una sorgente nello spazio in cima alla torre, che suona l'ora piena del
    /// <see cref="CicloGiornoNotte"/> secondo <see cref="RintocchiCampane"/> (1-12 rintocchi, uno ogni
    /// <see cref="ConfigAudio.RitardoTraRintocchi"/>). Un'ora suona una volta sola, anche con il tempo accelerato; il
    /// rintocco non riparte finché quelli dell'ora prima non sono finiti.
    /// </summary>
    public sealed class CampaneCitta : MonoBehaviour
    {
        [SerializeField] ConfigAudio config;
        [SerializeField] BancaAudio banca;

        readonly SceltaClip rintocco = new(7307);

        AudioSource voce;
        RintocchiCampane campane;
        bool inCorso;

        /// <summary>Rintocchi suonati dall'avvio, per le prove.</summary>
        public int RintocchiSuonati { get; private set; }
        public int UltimaOra { get; private set; }

        public void Imposta(ConfigAudio config, BancaAudio banca)
        {
            this.config = config;
            this.banca = banca;
            if (voce != null) AdattaVoce();
        }

        void Awake()
        {
            voce = gameObject.AddComponent<AudioSource>();
            voce.playOnAwake = false;
            voce.loop = false;
            voce.spatialBlend = 1f;
            voce.rolloffMode = AudioRolloffMode.Logarithmic;
            AdattaVoce();
        }

        void AdattaVoce()
        {
            if (voce == null) return;
            voce.minDistance = config != null ? config.DistanzaMinima : 3f;
            voce.maxDistance = config != null ? config.RaggioCampane : 240f;
        }

        void Update()
        {
            if (config == null || banca == null) return;
            var ciclo = CicloGiornoNotte.Corrente;
            if (ciclo == null) return;
            campane ??= new RintocchiCampane(ciclo.Ora);
            if (!campane.Aggiorna(ciclo.Ora, out var quanti) || inCorso) return;
            UltimaOra = campane.OraAnnunciata;
            StartCoroutine(Suona(quanti));
        }

        IEnumerator Suona(int quanti)
        {
            inCorso = true;
            for (var i = 0; i < quanti; i++)
            {
                SuonaRintocco();
                RintocchiSuonati++;
                yield return new WaitForSeconds(config.RitardoTraRintocchi);
            }
            inCorso = false;
        }

        void SuonaRintocco()
        {
            var clip = rintocco.Scegli(2) == 0 && banca.CampanaOra != null ? banca.CampanaOra : banca.CampanaLontana;
            if (clip == null) return;
            voce.pitch = Random.Range(0.97f, 1.03f);
            voce.PlayOneShot(clip, config.VolumeCampane);
        }
    }
}
