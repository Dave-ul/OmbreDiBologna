using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// L'animazione di Lucio: legge i soli valori che servono dalle macchine pure e li dà a
    /// <see cref="SceltaAnimazioneLucio"/> a fine fotogramma, poi mostra il comando. Tiene l'ultima animazione di
    /// movimento fra due appigli e alza la sola figura quando è in acqua. Nessuna regola di gioco: solo lettura.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AnimaLucio : MonoBehaviour
    {
        const string IdLucio = "lucio";

        [SerializeField] ControlloreLucio lucio;
        [SerializeField] AnimatoreFigura animatore;
        [SerializeField] RegistaDialoghi regista;
        [Tooltip("La figura da alzare in acqua: se vuoto, questo oggetto.")]
        [SerializeField] Transform figura;

        readonly TenutaArrampicata tenuta = new();
        CombattimentoLucio combattimento;
        DistrazioniLucio distrazioni;
        AttrezziLucio attrezzi;
        float quotaFigura;

        public void Imposta(ControlloreLucio lucio, AnimatoreFigura animatore, RegistaDialoghi regista = null, Transform figura = null)
        {
            this.lucio = lucio;
            this.animatore = animatore;
            this.regista = regista;
            this.figura = figura;
        }

        void Awake()
        {
            if (lucio == null) lucio = GetComponentInParent<ControlloreLucio>();
            if (figura == null) figura = transform;
            if (lucio != null)
            {
                lucio.TryGetComponent(out combattimento);
                lucio.TryGetComponent(out distrazioni);
                lucio.TryGetComponent(out attrezzi);
            }
        }

        void LateUpdate()
        {
            if (lucio == null || animatore == null) return;
            var config = animatore.Config;
            if (config == null) return;
            var comando = SceltaAnimazioneLucio.Di(Stato(config));
            comando = tenuta.Applica(comando, config.TenutaArrampicata, Time.deltaTime);
            animatore.Mostra(comando);
            ApplicaQuota(config);
        }

        StatoFiguraLucio Stato(ConfigAnimazioni config)
        {
            var orizzontale = Orizzontale(lucio.Velocita).magnitude;
            var sequenza = combattimento != null ? combattimento.Sequenza : null;
            var combattente = combattimento != null ? combattimento.Combattente : null;
            var tempoUltimoLancio = Mathf.Min(TempoDaUltimoLancio(distrazioni), TempoDaUltimoLancio(attrezzi));
            var stato = new StatoFiguraLucio
            {
                Movimento = lucio.Stato,
                InAria = !lucio.ATerra && !lucio.InAcqua,
                VelocitaVerticale = lucio.VelocitaVerticale,
                Accovacciata = lucio.Accovacciato,
                VelocitaOrizzontale = orizzontale,
                Arrampicata = lucio.StatoArrampicata,
                RampinoInSalita = lucio.CordaTesa,
                VersoSommita = lucio.VersoSommita,
                DirezioneSpostamento = lucio.DirezioneSpostamento,
                ProgressoAppeso = lucio.ProgressoArrampicata,
                Parkour = lucio.StatoParkour,
                ProgressoParkour = lucio.ProgressoParkour,
                Fase = combattente != null ? combattente.Fase : FaseLucio.Pronto,
                ProgressoFase = combattente != null ? combattente.Progresso : 0f,
                Arma = combattente != null ? combattente.Arma : Arma.Pugnale,
                InGuardia = false,
                InAcqua = lucio.InAcqua,
                Immersa = lucio.Immersa,
                VelocitaAcqua = orizzontale,
                InTuffo = lucio.InTuffo,
                ProgressoTuffo = lucio.ProgressoTuffo,
                Atterraggio = RegoleAnimazioneFigura.Atterraggio(lucio.TempoDaAtterraggio, lucio.AltezzaAtterraggio,
                    orizzontale, config),
                ProgressoAtterraggio = config.DurataAtterraggio > 0f
                    ? Mathf.Clamp01(lucio.TempoDaAtterraggio / config.DurataAtterraggio)
                    : 0f,
                InAttaccoFurtivo = lucio.InAttaccoFurtivo,
                FurtivoPiombata = sequenza != null && sequenza.InPiombata,
                ProgressoFurtivo = sequenza != null ? sequenza.ProgressoColpo : 0f,
                Parla = Regista() != null && Regista().Parla(IdLucio),
                ProgressoLancio = Mathf.Clamp01(tempoUltimoLancio / config.DurataLancio),
                Lancio = RegoleAnimazioneFigura.Lancio(tempoUltimoLancio, orizzontale, config),
            };
            return stato;
        }

        /// <summary>Alza o abbassa solo la figura in acqua, senza toccare il collider.</summary>
        void ApplicaQuota(ConfigAnimazioni config)
        {
            if (figura == null) return;
            var velocita = Orizzontale(lucio.Velocita).magnitude;
            var quota = RegoleAnimazioneFigura.ScostamentoAcqua(lucio.InAcqua, lucio.Immersa, velocita, config);
            quotaFigura = Mathf.MoveTowards(quotaFigura, quota, config.VelocitaQuota * Time.deltaTime);
            figura.localPosition = Vector3.up * quotaFigura;
        }

        RegistaDialoghi Regista() => regista != null ? regista : RegistaDialoghi.Attivo;

        static Vector3 Orizzontale(Vector3 v) => new(v.x, 0f, v.z);

        static float TempoDaUltimoLancio(DistrazioniLucio distrazioni) =>
            distrazioni != null ? distrazioni.TempoDaUltimoLancio : float.PositiveInfinity;

        static float TempoDaUltimoLancio(AttrezziLucio attrezzi) =>
            attrezzi != null ? attrezzi.TempoDaUltimoLancio : float.PositiveInfinity;
    }
}
