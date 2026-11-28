using UnityEngine;
using UnityEngine.Rendering;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il giorno e la notte sulla città: fa scorrere l'ora (<see cref="OrologioGiorno"/>), mette sole e luna, luce ambiente,
    /// nebbia, pesi dei Volume e lumi secondo <see cref="CalcoloAtmosfera"/>. Il giorno dell'anno, e quindi la stagione, viene da
    /// <see cref="CalendarioCitta"/>: il sistema delle missioni (prompt 5.3) cambierà data e ora.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CicloGiornoNotte : MonoBehaviour
    {
        [SerializeField] ConfigAtmosfera config;
        [Tooltip("Latitudine di Bologna (gradi), dalla ConfigPianta.")]
        [SerializeField] float latitudine = 44.49375f;
        [SerializeField] Light sole;
        [SerializeField] Light luna;
        [SerializeField] Volume notte;
        [SerializeField] Volume alba;
        [SerializeField] bool fermo;

        OrologioGiorno orologio;
        LuceNotturna[] luci;
        DataStorica dataFissa;

        public static CicloGiornoNotte Corrente { get; private set; }

        public float Ora => Orologio.Ora;
        /// <summary>Moltiplica il ritmo della ConfigAtmosfera senza toccarla (prove, sonno, attese).</summary>
        public float Accelerazione { get; set; } = 1f;
        public StatoAtmosfera Stato { get; private set; }
        public PosizioneSole Sole { get; private set; }

        OrologioGiorno Orologio => orologio ??= new OrologioGiorno(config != null ? config.OraIniziale : 0f);

        public void Imposta(ConfigAtmosfera nuova, float nuovaLatitudine, Light nuovoSole, Light nuovaLuna, Volume volumeNotte, Volume volumeAlba)
        {
            config = nuova;
            latitudine = nuovaLatitudine;
            sole = nuovoSole;
            luna = nuovaLuna;
            notte = volumeNotte;
            alba = volumeAlba;
            orologio = null;
        }

        /// <summary>Porta la città all'ora data (anche in Edit mode, per le fotografie) e la ferma lì se <paramref name="ferma"/>.</summary>
        public void PortaAllOra(float ora, bool ferma = false) => PortaAl(DataStorica.Nessuna, ora, ferma);

        /// <summary>Come <see cref="PortaAllOra"/>, ma nel giorno dato invece di quello del <see cref="CalendarioCitta"/> (se non è vuoto).</summary>
        public void PortaAl(DataStorica data, float ora, bool ferma)
        {
            dataFissa = data;
            Orologio.Imposta(ora);
            fermo = ferma;
            luci = null;
            Applica();
        }

        void OnEnable()
        {
            Corrente = this;
            Applica();
        }

        void OnDisable()
        {
            if (Corrente == this) Corrente = null;
        }

        void Update()
        {
            if (config == null) return;
            if (!fermo) Orologio.Avanza(Time.deltaTime * Accelerazione, config.MinutiPerSecondo);
            Applica();
        }

        public void Applica()
        {
            if (config == null) return;
            var data = !dataFissa.Vuota ? dataFissa : CalendarioCitta.Corrente != null ? CalendarioCitta.Corrente.Data : Missioni.Di(1).Data;
            Sole = PosizioneSole.Calcola(CalendarioSolare.GiornoDellAnno(data), Ora, latitudine, config.ObliquitaEclittica);
            Stato = CalcoloAtmosfera.Calcola(Sole, Ora, CalendarioSolare.StagioneDi(data), config);
            ApplicaLuci();
            ApplicaAmbiente();
            if (notte != null) notte.weight = Stato.PesoNotte;
            if (alba != null) alba.weight = Stato.PesoAlba;
            luci ??= FindObjectsByType<LuceNotturna>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var luce in luci)
                if (luce != null) luce.Accendi(Stato.LuciNotturne);
        }

        void ApplicaLuci()
        {
            if (sole != null)
            {
                // La luce va dal sole verso la città.
                sole.transform.rotation = Quaternion.LookRotation(-Sole.Direzione);
                sole.intensity = Stato.IntensitaSole;
                sole.color = Stato.ColoreSole;
                sole.enabled = Stato.IntensitaSole > 0f;
            }
            if (luna == null) return;
            luna.transform.rotation = Quaternion.Euler(config.DirezioneLuna.x, config.DirezioneLuna.y + 180f, 0f);
            luna.intensity = Stato.IntensitaLuna;
            luna.color = config.ColoreLuna;
            luna.enabled = Stato.IntensitaLuna > 0f;
        }

        void ApplicaAmbiente()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Stato.AmbienteCielo;
            RenderSettings.ambientEquatorColor = Stato.AmbienteOrizzonte;
            RenderSettings.ambientGroundColor = Stato.AmbienteSuolo;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = Stato.DensitaNebbia;
            RenderSettings.fogColor = Stato.ColoreNebbia;
        }
    }
}
