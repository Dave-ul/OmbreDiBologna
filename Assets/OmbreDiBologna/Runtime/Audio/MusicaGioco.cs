using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// La musica a due dimensioni: di giorno l'esplorazione (Tmeiskin), di notte la Pavana, in allerta e in caccia il
    /// Saltarello, nel menu El Grillo. Il brano viene da <see cref="MusicaPerStato"/> (isteresi) e cambia in
    /// <see cref="ConfigAudio.DissolvenzaMusica"/> fra due sorgenti, mentre la caccia comune conta come caccia.
    /// </summary>
    public sealed class MusicaGioco : MonoBehaviour
    {
        [SerializeField] ConfigAudio config;
        [SerializeField] BancaAudio banca;
        [SerializeField] bool menu;

        AudioSource primo;
        AudioSource secondo;
        AudioSource attivo;
        AudioSource uscente;
        MusicaPerStato musica;
        GestoreCaccia caccia;
        BranoMusica brano = BranoMusica.Nessuno;

        public BranoMusica Brano => brano;
        /// <summary>La sorgente che sta suonando, per le prove.</summary>
        public AudioSource Sorgente => attivo;

        public void Imposta(ConfigAudio config, BancaAudio banca, bool menu)
        {
            this.config = config;
            this.banca = banca;
            this.menu = menu;
        }

        void Awake()
        {
            primo = Crea("Musica A");
            secondo = Crea("Musica B");
            caccia = FindAnyObjectByType<GestoreCaccia>();
        }

        AudioSource Crea(string nome)
        {
            var oggetto = new GameObject(nome);
            oggetto.transform.SetParent(transform, false);
            var sorgente = oggetto.AddComponent<AudioSource>();
            sorgente.loop = true;
            sorgente.playOnAwake = false;
            sorgente.spatialBlend = 0f;
            sorgente.volume = 0f;
            return sorgente;
        }

        void Start()
        {
            if (config == null || banca == null) return;
            if (!menu) musica = new MusicaPerStato(config, StatoTranquillo(), Notte());
            Cambia(menu ? BranoMusica.Menu : musica.Brano);
        }

        void Update()
        {
            if (config == null || banca == null) return;
            var voluto = menu ? BranoMusica.Menu : musica.Aggiorna(StatoPeggiore(), Notte(), Time.unscaledDeltaTime);
            if (voluto != brano) Cambia(voluto);
            Dissolvi();
        }

        /// <summary>Il peso della notte dell'atmosfera: senza ciclo (menu, prove) è giorno.</summary>
        bool Notte() => CicloGiornoNotte.Corrente != null && CicloGiornoNotte.Corrente.Stato.PesoNotte >= config.SogliaNotteMusica;

        /// <summary>Lo stato peggiore fra le guardie attive; una caccia comune in corso vale come caccia.</summary>
        StatoGuardia StatoPeggiore()
        {
            var stato = StatoGuardia.Tranquilla;
            foreach (var guardia in Guardia.Attive)
            {
                if (guardia == null) continue;
                if (guardia.Stato > stato) stato = guardia.Stato;
            }
            if (stato < StatoGuardia.InCaccia && caccia != null && caccia.Caccia != null && caccia.Caccia.InCorso)
                stato = StatoGuardia.InCaccia;
            return stato;
        }

        StatoGuardia StatoTranquillo()
        {
            if (caccia != null && caccia.Caccia != null && caccia.Caccia.InCorso) return StatoGuardia.InCaccia;
            return StatoGuardia.Tranquilla;
        }

        void Cambia(BranoMusica nuovo)
        {
            var clip = banca.MusicaDi(nuovo);
            if (clip == null) return;
            uscente = attivo;
            attivo = attivo == primo ? secondo : primo;
            attivo.clip = clip;
            attivo.volume = 0f;
            attivo.Play();
            brano = nuovo;
        }

        void Dissolvi()
        {
            var passo = Time.unscaledDeltaTime / Mathf.Max(0.01f, config.DissolvenzaMusica);
            if (attivo != null)
                attivo.volume = Mathf.MoveTowards(attivo.volume, config.VolumeMusica * config.VolumeDi(brano), passo);
            if (uscente == null) return;
            uscente.volume = Mathf.MoveTowards(uscente.volume, 0f, passo);
            if (uscente.volume > 0f) return;
            uscente.Stop();
            uscente.clip = null;
            uscente = null;
        }
    }
}
