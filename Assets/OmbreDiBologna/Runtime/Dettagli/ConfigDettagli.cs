using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Costanti dei dettagli degli edifici (prompt 9.3): probabilità di muri, finestre, porte, portici e tetto,
    /// misure dei pezzi, distanza a cui spariscono e bilancio di triangoli.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config dettagli", fileName = "ConfigDettagli")]
    public sealed class ConfigDettagli : ScriptableObject
    {
        [Header("LOD e bilancio")]
        [Tooltip("I dettagli piccoli si vedono solo entro questa distanza (m).")]
        [Min(1f)] public float DistanzaDettagli = 70f;
        [Tooltip("Lato delle celle in cui si decidono i dettagli (m).")]
        [Min(1f)] public float LatoCella = 60f;
        [Tooltip("Tetto di triangoli per casa, dettagli compresi.")]
        [Min(1)] public int TriangoliPerCasa = 490;
        [Tooltip("Media massima dei triangoli dei dettagli per casa.")]
        [Min(1)] public int TriangoliDettagli = 240;
        [Tooltip("Massimo dei triangoli dei dettagli per una casa.")]
        [Min(1)] public int TriangoliDettagliMassimo = 400;

        [Header("Sporgenza")]
        [Tooltip("Sporgenza massima dei dettagli sulla strada (m).")]
        [Min(0.05f)] public float SporgenzaMassima = 0.6f;

        [Header("Probabilità dei muri")]
        [Range(0f, 1f)] public float ProbabilitaMattoneAVista = 0.25f;
        [Tooltip("Sulle case pari: così una casa su otto, mai due vicine sulla stessa via.")]
        [Range(0f, 1f)] public float ProbabilitaIntonacoScrostato = 0.25f;

        [Header("Probabilità delle finestre")]
        [Tooltip("Piano nobile: bifora, se no arco acuto.")]
        [Range(0f, 1f)] public float ProbabilitaBifora = 0.4f;
        [Tooltip("Piani alti: arco ribassato, se no scuri.")]
        [Range(0f, 1f)] public float ProbabilitaArcoRibassato = 0.65f;
        [Tooltip("Ultimo piano: scuri, se no arco ribassato basso.")]
        [Range(0f, 1f)] public float ProbabilitaScuriUltimoPiano = 0.7f;
        [Range(0.5f, 1f)] public float FattoreAltezzaUltimoPiano = 1f;

        [Header("Probabilità delle porte")]
        [Range(0f, 1f)] public float ProbabilitaBottega = 0.35f;
        [Range(0f, 1f)] public float ProbabilitaBottegaStradaMaggiore = 0.65f;
        [Range(0f, 1f)] public float ProbabilitaBottegaCentro = 0.45f;
        [Range(0f, 1f)] public float ProbabilitaBancoMuratura = 0.5f;
        [Range(0f, 1f)] public float ProbabilitaInsegna = 0.7f;

        [Header("Probabilità dei portici")]
        [Range(0f, 1f)] public float ProbabilitaVolte = 0.55f;
        [Range(0f, 1f)] public float ProbabilitaLegnoMaggiori = 0.15f;
        [Range(0f, 1f)] public float ProbabilitaLegnoMura = 0.7f;
        [Range(0f, 1f)] public float ProbabilitaLegnoCentro = 0.5f;
        [Range(0f, 1f)] public float ProbabilitaMacignoMaggiori = 0.4f;
        [Range(0f, 1f)] public float ProbabilitaMacignoMura = 0.35f;
        [Range(0f, 1f)] public float ProbabilitaMacignoCentro = 0.3f;

        [Header("Probabilità di sporto, buche, gronda e tetto")]
        [Range(0f, 1f)] public float ProbabilitaSporto = 0.4f;
        [Range(0f, 1f)] public float ProbabilitaBuchePontaie = 0.8f;
        [Range(0f, 1f)] public float ProbabilitaGrondaDentelli = 0.55f;
        [Range(0f, 1f)] public float ProbabilitaAbbaino = 0.25f;
        [Range(0f, 1f)] public float ProbabilitaCoppiRialzati = 0.65f;
        [Range(0f, 1f)] public float ProbabilitaComignoloADado = 0.4f;
        [Range(0f, 1f)] public float ProbabilitaComignoloATorretta = 0.25f;

        [Header("Misure delle finestre e cornici (m)")]
        [Min(0.01f)] public float SporgenzaDavanzale = 0.08f;
        [Min(0.01f)] public float SpessoreDavanzale = 0.07f;
        [Min(0.01f)] public float SporgenzaArchivolto = 0.05f;
        [Min(0.01f)] public float LarghezzaArchivolto = 0.12f;
        [Min(0.01f)] public float AltezzaArchivolto = 0.22f;
        [Range(4, 6)] public int SegmentiArchivolto = 4;
        [Min(0.01f)] public float LarghezzaScuro = 0.22f;
        [Min(0.005f)] public float SpessoreScuro = 0.025f;
        [Min(0f)] public float MarginePortaFinestra = 0.05f;
        [Tooltip("Quanto sporgono dal muro i pannelli di finestre e porte (m).")]
        [Min(0.001f)] public float RilievoPannello = 0.02f;

        [Header("Porta di bottega e insegna (m)")]
        [Min(0.1f)] public float LarghezzaBanco = 1.6f;
        [Min(0.1f)] public float AltezzaBanco = 0.9f;
        [Tooltip("Sporgenza del banco sulla strada: il passaggio resta libero, il banco no.")]
        [Min(0.05f)] public float ProfonditaBanco = 0.3f;
        [Tooltip("Dal suolo alla base dell'insegna: sopra l'architrave del portone e il passaggio.")]
        [Min(2.2f)] public float AltezzaInsegnaMinima = 2.9f;
        [Min(0.05f)] public float AltezzaInsegna = 0.3f;
        [Min(0.05f)] public float SporgenzaInsegna = 0.45f;
        [Min(0.01f)] public float SpessoreInsegna = 0.03f;

        [Header("Sporto su mensole e travetti (m)")]
        [Min(0.05f)] public float SporgenzaSporto = 0.2f;
        [Min(0.05f)] public float AltezzaMensola = 0.26f;
        [Min(0.05f)] public float LarghezzaMensola = 0.14f;
        [Min(0.3f)] public float PassoMensole = 1.8f;
        [Min(0.05f)] public float AltezzaFasciaTravetti = 0.12f;

        [Header("Buche pontaie (m)")]
        [Min(0.05f)] public float LatoBucaPontana = 0.24f;
        [Min(0.005f)] public float SporgenzaBucaPontana = 0.02f;
        [Min(0.5f)] public float PassoBuche = 2.4f;

        [Header("Gronda (m)")]
        [Min(0.05f)] public float AltezzaGronda = 0.16f;
        [Min(0.05f)] public float SporgenzaGronda = 0.35f;
        [Min(0.1f)] public float PassoDentelli = 0.6f;
        [Min(0.05f)] public float LarghezzaDente = 0.18f;
        [Min(0.5f)] public float PassoTravettiGronda = 2.4f;
        [Min(0.05f)] public float SpessoreTravetto = 0.1f;

        [Header("Soffitti dei portici (m)")]
        [Min(0.05f)] public float AltezzaTrave = 0.18f;
        [Min(0.05f)] public float LarghezzaTrave = 0.16f;
        [Min(0.5f)] public float PassoTraviSoffitto = 2.2f;
        [Min(0.05f)] public float AltezzaVolta = 0.25f;
        [Tooltip("Quanto la chiave della volta resta sotto il soffitto (m).")]
        [Min(0.001f)] public float QuotaChiaveVolta = 0.02f;
        [Min(0.1f)] public float SporgenzaSportoMassima = 0.05f;

        [Header("Sostegni dei portici (m)")]
        [Min(0.05f)] public float BaseSelenite = 0.5f;
        [Min(0.1f)] public float LatoPaloLegno = 0.55f;
        [Min(0.05f)] public float AltezzaArchitraveLegno = 0.18f;
        [Min(0.05f)] public float AltezzaCapitello = 0.22f;
        [Min(0.1f)] public float AltezzaCapitelloMacigno = 0.26f;
        [Tooltip("Sporgenza del collare di legno attorno al palo (m).")]
        [Min(0.005f)] public float SporgenzaCollareLegno = 0.04f;
        [Tooltip("Altezza del collare di legno al capitello (m).")]
        [Min(0.02f)] public float AltezzaCollareLegno = 0.1f;
        [Min(0.1f)] public float LunghezzaSaetta = 0.4f;

        [Header("Comignolo, abbaino e coppi (m)")]
        [Min(0.05f)] public float AltezzaCappello = 0.18f;
        [Min(0f)] public float AffondamentoComignolo = 0.1f;
        [Min(1f)] public float LarghezzaCappello = 1.15f;
        [Min(0.05f)] public float LatoApertura = 0.16f;
        [Min(0.05f)] public float AltezzaApertura = 0.2f;
        [Min(0.5f)] public float LarghezzaAbbaino = 1.2f;
        [Min(0.3f)] public float ProfonditaAbbaino = 0.8f;
        [Min(0.3f)] public float AltezzaAbbaino = 0.9f;
        [Min(0.05f)] public float LarghezzaCoppoRialzato = 0.14f;
        [Min(0.02f)] public float AltezzaCoppoRialzato = 0.05f;
        [Min(0.6f)] public float LarghezzaFinestraAbbaino = 0.6f;
        [Min(0.05f)] public float AltezzaColmoAbbaino = 0.22f;

        [Header("Cortile (m)")]
        [Range(0f, 1f)] public float ProbabilitaBallatoio = 0.3f;
        [Min(0.5f)] public float LarghezzaBallatoio = 2.4f;
        [Range(0f, 0.9f)] public float SporgenzaBallatoio = 0.85f;
        [Min(0.1f)] public float AltezzaRinghieraBallatoio = 0.9f;
        [Min(0.05f)] public float PassoPalettiBallatoio = 0.5f;
        [Min(0.05f)] public float SpessoreBallatoio = 0.1f;
        [Min(0.02f)] public float SpessorePalettoBallatoio = 0.05f;

        [Header("Cimasa dei muri (m)")]
        [Min(0.01f)] public float AltezzaCimasaCoppi = 0.06f;
        [Min(0.1f)] public float LarghezzaCimasaCoppi = 0.36f;
        [Range(1, 8)] public int CoppiRialzatiPerLato = 4;

        [Header("Pezzi comuni dei luoghi (m)")]
        [Min(0.5f)] public float PassoBeccatelli = 1.5f;
        [Min(0.1f)] public float LarghezzaBeccatello = 0.32f;
        [Min(0.1f)] public float AltezzaBeccatello = 0.26f;
        [Min(0.05f)] public float SporgenzaBeccatello = 0.35f;
        [Range(2, 6)] public int SegmentiArchetto = 2;
        [Min(0.05f)] public float SpessoreArchetto = 0.12f;
        [Min(0.05f)] public float SporgenzaArco = 0.06f;
        [Min(0.1f)] public float LarghezzaCrociata = 1.4f;
        [Min(0.2f)] public float AltezzaCrociata = 2.4f;
        [Min(0.05f)] public float SpessoreCroce = 0.16f;
        [Min(0.05f)] public float LarghezzaCorniceFinestra = 0.18f;
        [Min(0.05f)] public float SporgenzaCorniceFinestra = 0.07f;
        [Min(0.1f)] public float LarghezzaBifora = 1.6f;
        [Min(0.2f)] public float AltezzaBifora = 2.6f;
        [Min(0.1f)] public float LarghezzaMonofora = 0.5f;
        [Min(0.2f)] public float AltezzaMonofora = 1.6f;
        [Min(0.08f)] public float LarghezzaFeritoia = 0.22f;
        [Min(0.2f)] public float AltezzaFeritoia = 1.2f;
        [Min(0.05f)] public float LarghezzaGhiera = 0.28f;
        [Min(0.05f)] public float SporgenzaGhiera = 0.07f;
        [Range(4, 10)] public int SegmentiArco = 6;
        [Min(0.1f)] public float LarghezzaLesena = 0.38f;
        [Min(0.02f)] public float SporgenzaLesena = 0.12f;
        [Min(0.1f)] public float LatoBucaPontaiaLuogo = 0.24f;
        [Min(0.005f)] public float SporgenzaBucaPontaiaLuogo = 0.03f;
        [Min(0.5f)] public float PassoBuchePontaieLuogo = 2.6f;
        [Min(0.5f)] public float PassoRigheBuche = 2.4f;
        [Min(0.05f)] public float LarghezzaDenteAttesa = 0.28f;
        [Min(0.05f)] public float AltezzaDenteAttesa = 0.12f;
        [Min(0.02f)] public float SporgenzaDenteAttesa = 0.18f;
        [Min(0.2f)] public float PassoDentiAttesa = 0.7f;
        [Min(0.5f)] public float PassoFileDenti = 8f;
        [Min(0.2f)] public float RaggioOcchioTondo = 0.8f;
        [Min(0.01f)] public float SporgenzaOcchio = 0.05f;
        [Min(0.05f)] public float LarghezzaAnelloOcchio = 0.16f;
        [Range(6, 16)] public int SegmentiOcchio = 10;

        [Header("Palazzi, torri e cantiere (m)")]
        [Min(1f)] public float PassoFinestrePalazzo = 5.2f;
        [Min(1f)] public float QuotaPrimoPianoPalazzo = 6f;
        [Min(1f)] public float AltezzaPianoPalazzo = 4f;
        [Min(0.5f)] public float LarghezzaPortonePalazzo = 3.2f;
        [Min(1f)] public float AltezzaPortonePalazzo = 5f;
        [Min(0.1f)] public float LarghezzaGhieraPortone = 0.32f;
        [Range(4, 10)] public int SegmentiGhieraPortone = 6;
        [Min(0.5f)] public float LarghezzaBiforaPalazzo = 1.8f;
        [Min(1f)] public float AltezzaBiforaPalazzo = 3.2f;
        [Min(0.2f)] public float LarghezzaMonoforaPalazzo = 0.6f;
        [Min(0.5f)] public float AltezzaMonoforaPalazzo = 1.5f;
        [Min(0.5f)] public float LarghezzaCrociataPalazzo = 1.6f;
        [Min(1f)] public float AltezzaCrociataPalazzo = 2.8f;
        [Min(0f)] public float FasciaArcoPodesta = 0.3f;
        [Min(0.1f)] public float SpessoreArcoPodesta = 0.28f;
        [Min(0.02f)] public float SporgenzaArcoPodesta = 0.05f;
        [Min(0.5f)] public float LarghezzaFinestraPodesta = 1.3f;
        [Min(1f)] public float AltezzaFinestraPodesta = 2.6f;
        [Min(1f)] public float PassoFinestrePodesta = 4.5f;
        [Min(0.5f)] public float QuotaDavanzalePodesta = 1.2f;
        [Min(0.5f)] public float PassoMonoforaTorre = 8f;
        [Min(2f)] public float QuotaPrimaMonoforaTorre = 10f;
        [Min(0.1f)] public float LarghezzaMonoforaTorre = 0.55f;
        [Min(0.3f)] public float AltezzaMonoforaTorre = 1.5f;
        [Min(0.2f)] public float RaggioTaccheOrologio = 1.15f;
        [Min(0.05f)] public float LunghezzaLancettaOra = 0.75f;
        [Min(0.05f)] public float LunghezzaLancettaMinuti = 1.15f;
        [Min(0.02f)] public float SpessoreLancetta = 0.09f;
        [Min(0.02f)] public float LarghezzaTacca = 0.07f;
        [Min(0.05f)] public float AltezzaTacca = 0.24f;
        [Min(0.01f)] public float RilievoOrologio = 0.03f;
        [Min(1f)] public float QuotaCellaSottoCima = 4.5f;
        [Min(0.5f)] public float LarghezzaAperturaCella = 2.4f;
        [Min(1f)] public float AltezzaAperturaCella = 3.2f;
        [Min(0.05f)] public float SporgenzaContrafforte = 0.28f;
        [Min(0.2f)] public float LarghezzaContrafforte = 1.2f;
        [Min(2f)] public float PassoContrafforti = 9f;
        [Tooltip("I ponteggi del cantiere di San Petronio sporgono dal fianco al massimo 1,2 m.")]
        [Min(0.5f)] public float ProfonditaPonteggi = 1.2f;
        [Min(0.5f)] public float PassoPaloPonteggi = 2.2f;
        [Min(0.1f)] public float SpessorePaloPonteggi = 0.14f;
        [Min(0.1f)] public float LarghezzaTavolaPonteggi = 0.24f;
        [Min(0.5f)] public float AltezzaPonteggi = 12f;
        [Range(1, 3)] public int PontiPonteggi = 2;
        [Min(0.5f)] public float LatoRuotaArgano = 1.8f;
        [Min(0.5f)] public float AltezzaArgano = 2.2f;
        [Min(0.5f)] public float LunghezzaCatasta = 2.4f;
        [Min(0.5f)] public float LarghezzaCatasta = 1.2f;
        [Min(0.2f)] public float AltezzaCatasta = 1f;
        [Min(0.5f)] public float LarghezzaCapra = 2f;
        [Min(0.5f)] public float AltezzaCapra = 1.3f;
        [Min(0.5f)] public float LunghezzaCapra = 3f;
        [Tooltip("Nessun pezzo del cantiere sta a meno di questa distanza dai punti delle missioni.")]
        [Min(1f)] public float DistanzaMinimaCantiere = 25f;

        [Header("Seconda parte: mura, torri, chiese, stemmi (m)")]
        [Min(0.01f)] public float AltezzaCordoloMura = 0.25f;
        [Min(0.01f)] public float SporgenzaCordoloMura = 0.06f;
        [Min(1f)] public float PassoFeritoieMura = 6f;
        [Min(0.2f)] public float LarghezzaFeritoiaMura = 0.22f;
        [Min(0.5f)] public float AltezzaFeritoiaMura = 1.2f;
        [Min(0.05f)] public float SpessoreGrataVarco = 0.07f;
        [Min(0.2f)] public float PassoSbarreGrata = 0.36f;
        [Min(0.2f)] public float AltezzaGrataAlzata = 1.1f;
        [Min(0.05f)] public float SpessorePortoneAperto = 0.12f;
        [Min(0.5f)] public float LarghezzaPortoneAperto = 1.4f;
        [Min(1f)] public float AltezzaBasamentoTorre = 2f;
        [Min(0.01f)] public float SporgenzaBugnatoTorre = 0.08f;
        [Min(0.2f)] public float LarghezzaMonoforaCampanile = 0.75f;
        [Min(0.5f)] public float AltezzaMonoforaCampanile = 1.9f;
        [Min(0.5f)] public float AltezzaTettoCampanile = 2.2f;
        [Min(0.1f)] public float RaggioRosone = 1.2f;
        [Range(0.2f, 0.9f)] public float QuotaRosone = 0.62f;
        [Min(0.1f)] public float PassoMonoforaChiesa = 5f;
        [Min(0.2f)] public float LarghezzaMonoforaChiesa = 0.55f;
        [Min(0.5f)] public float AltezzaMonoforaChiesa = 1.8f;
        [Min(0.5f)] public float LunghezzaPortale = 2.6f;
        [Min(1f)] public float AltezzaPortale = 4.2f;
        [Min(0.1f)] public float SporgenzaCornicePortale = 0.3f;
        [Min(0.1f)] public float LarghezzaCornicePortale = 0.45f;
        [Min(0.5f)] public float RaggioRuotaMulino = 1.6f;
        [Min(0.1f)] public float LarghezzaRuotaMulino = 0.5f;
        [Min(0.05f)] public float SpessoreCerchione = 0.14f;
        [Range(4, 12)] public int RaggiRuota = 8;
        [Range(4, 16)] public int PaleRuota = 8;
        [Min(0.1f)] public float LarghezzaPala = 0.12f;
        [Min(0.1f)] public float AltezzaPala = 0.7f;
        [Min(0.1f)] public float SpessoreAsse = 0.08f;
        [Min(0.3f)] public float LarghezzaStemma = 1.1f;
        [Min(0.3f)] public float AltezzaStemma = 1.3f;
        [Min(0.01f)] public float SporgenzaStemma = 0.03f;
        [Min(0.2f)] public float AltezzaStemmaPodesta = 6.2f;
        [Min(0.2f)] public float LarghezzaStemmaCompagnia = 0.7f;
        [Min(0.2f)] public float AltezzaStemmaCompagnia = 0.8f;
        [Min(0.2f)] public float LarghezzaStemmaMestiere = 0.55f;
        [Min(0.2f)] public float AltezzaStemmaMestiere = 0.65f;
        [Min(0.5f)] public float LarghezzaScrostito = 3f;
        [Min(0.5f)] public float AltezzaScrostito = 2.4f;
        [Min(0.5f)] public float AltezzaPuntello = 3.6f;
        [Min(0.1f)] public float SpessorePuntello = 0.18f;
        [Min(0.1f)] public float SporgenzaPuntello = 0.9f;
        [Min(0.2f)] public float LunghezzaTraveSpezzata = 2.6f;
        [Min(0.05f)] public float SpessoreTraveSpezzata = 0.22f;
        [Min(0.05f)] public float LatoMattoneSpasso = 0.28f;
        [Min(0.5f)] public float LarghezzaMonconeGuasto = 2.6f;
        [Min(0.5f)] public float AltezzaMonconeGuasto = 2.8f;
        [Min(0.2f)] public float SpessoreMonconeGuasto = 0.5f;

        /// <summary>Una configurazione nuova con i valori predefiniti, per i test e il builder quando l'asset manca.</summary>
        public static ConfigDettagli Predefinita()
        {
            var config = CreateInstance<ConfigDettagli>();
            config.name = "ConfigDettagli";
            return config;
        }

        /// <summary>Errori della configurazione; vuoto se va bene.</summary>
        public List<string> Errori()
        {
            var errori = new List<string>();
            if (DistanzaDettagli <= 0f) errori.Add("la distanza dei dettagli dev'essere positiva");
            if (LatoCella <= 0f) errori.Add("il lato delle celle dev'essere positivo");
            if (TriangoliPerCasa <= 0 || TriangoliDettagli <= 0 || TriangoliDettagliMassimo <= 0)
                errori.Add("i limiti di triangoli devono essere positivi");
            if (TriangoliDettagli > TriangoliDettagliMassimo) errori.Add("la media dei triangoli supera il massimo");
            if (TriangoliDettagliMassimo > TriangoliPerCasa) errori.Add("i dettagli superano il tetto della casa");
            if (SporgenzaMassima <= 0f) errori.Add("la sporgenza massima dev'essere positiva");
            ControllaProbabilita(errori, ProbabilitaMattoneAVista, "mattone a vista");
            ControllaProbabilita(errori, ProbabilitaIntonacoScrostato, "intonaco scrostato");
            ControllaProbabilita(errori, ProbabilitaBifora, "bifora");
            ControllaProbabilita(errori, ProbabilitaArcoRibassato, "arco ribassato");
            ControllaProbabilita(errori, ProbabilitaScuriUltimoPiano, "scuri dell'ultimo piano");
            ControllaProbabilita(errori, ProbabilitaBottega, "bottega");
            ControllaProbabilita(errori, ProbabilitaBottegaStradaMaggiore, "bottega in strada maggiore");
            ControllaProbabilita(errori, ProbabilitaBottegaCentro, "bottega al centro");
            ControllaProbabilita(errori, ProbabilitaBancoMuratura, "banco in muratura");
            ControllaProbabilita(errori, ProbabilitaInsegna, "insegna");
            ControllaProbabilita(errori, ProbabilitaVolte, "volte");
            ControllaProbabilita(errori, ProbabilitaLegnoMaggiori, "legno sulle strade maggiori");
            ControllaProbabilita(errori, ProbabilitaLegnoMura, "legno vicino alle mura");
            ControllaProbabilita(errori, ProbabilitaLegnoCentro, "legno al centro");
            ControllaProbabilita(errori, ProbabilitaMacignoMaggiori, "macigno sulle strade maggiori");
            ControllaProbabilita(errori, ProbabilitaMacignoMura, "macigno vicino alle mura");
            ControllaProbabilita(errori, ProbabilitaMacignoCentro, "macigno al centro");
            ControllaProbabilita(errori, ProbabilitaSporto, "sporto");
            ControllaProbabilita(errori, ProbabilitaBuchePontaie, "buche pontaie");
            ControllaProbabilita(errori, ProbabilitaGrondaDentelli, "gronda a dentelli");
            ControllaProbabilita(errori, ProbabilitaAbbaino, "abbaino");
            ControllaProbabilita(errori, ProbabilitaCoppiRialzati, "coppi rialzati");
            ControllaProbabilita(errori, ProbabilitaComignoloADado, "comignolo a dado");
            ControllaProbabilita(errori, ProbabilitaComignoloATorretta, "comignolo a torretta");
            if (FattoreAltezzaUltimoPiano < 0.5f || FattoreAltezzaUltimoPiano > 1f) errori.Add("il fattore dell'ultimo piano va da 0,5 a 1");
            if (SegmentiArchivolto < 4 || SegmentiArchivolto > 6) errori.Add("l'archivolto va da 4 a 6 segmenti");
            if (ProfonditaBanco <= 0f || ProfonditaBanco > SporgenzaMassima) errori.Add("il banco sporge più della sporgenza massima o non sporge");
            if (ProfonditaBanco > 0.3f + 1e-4f) errori.Add("il banco della bottega non può superare 0,3 m");
            if (RilievoPannello <= 0f || RilievoPannello >= SporgenzaMassima) errori.Add("il rilievo dei pannelli dev'essere positivo e sotto la sporgenza massima");
            if (AltezzaVolta <= 0f || AltezzaVolta >= 1f) errori.Add("l'altezza della volta dev'essere fra 0 e 1 m");
            if (AffondamentoComignolo < 0f) errori.Add("l'affondamento del comignolo non può essere negativo");
            if (SporgenzaInsegna <= 0f || SporgenzaInsegna > SporgenzaMassima) errori.Add("l'insegna sporge più della sporgenza massima o non sporge");
            if (SporgenzaSporto <= 0f || SporgenzaSporto > SporgenzaMassima) errori.Add("lo sporto sporge più della sporgenza massima o non sporge");
            if (LarghezzaFinestraAbbaino < 0.6f) errori.Add("la finestra dell'abbaino dev'essere larga almeno 0,6 m");
            if (SporgenzaBeccatello <= 0f || SporgenzaBeccatello > SporgenzaMassima) errori.Add("i beccatelli sporgono troppo o non sporgono");
            if (SporgenzaContrafforte <= 0f || SporgenzaContrafforte > 0.3f + 1e-4f) errori.Add("i contrafforti sporgono più di 0,3 m");
            if (ProfonditaPonteggi <= 0f || ProfonditaPonteggi > 1.2f + 1e-4f) errori.Add("i ponteggi sono più profondi di 1,2 m");
            if (SporgenzaLesena <= 0f || SporgenzaLesena > SporgenzaMassima) errori.Add("le lesene sporgono troppo o non sporgono");
            if (SporgenzaGhiera <= 0f || SporgenzaGhiera > SporgenzaMassima) errori.Add("la ghiera d'arco sporge troppo o non sporge");
            if (SporgenzaOcchio <= 0f || SporgenzaOcchio > SporgenzaMassima) errori.Add("l'occhio tondo sporge troppo o non sporge");
            if (SegmentiArco < 4 || SegmentiArco > 10) errori.Add("l'arco va da 4 a 10 segmenti");
            if (SegmentiOcchio < 6 || SegmentiOcchio > 16) errori.Add("l'occhio tondo va da 6 a 16 segmenti");
            if (RaggioOcchioTondo <= 0f || LarghezzaAnelloOcchio <= 0f) errori.Add("misure dell'occhio tondo non positive");
            if (PassoFinestrePalazzo <= 0f || AltezzaPianoPalazzo <= 0f || PassoFinestrePodesta <= 0f || PassoContrafforti <= 0f)
                errori.Add("passi dei palazzi e dei contrafforti non positivi");
            if (DistanzaMinimaCantiere < 1f) errori.Add("la distanza minima del cantiere dev'essere almeno 1 m");
            if (SporgenzaBallatoio > 0.9f + 1e-4f) errori.Add("il ballatoio sporge più di 0,9 m");
            if (SporgenzaGronda <= 0f || SporgenzaGronda > SporgenzaMassima) errori.Add("la gronda sporge più della sporgenza massima o non sporge");
            if (SporgenzaDavanzale <= 0f || SporgenzaArchivolto <= 0f) errori.Add("davanzale e archivolto devono sporgere");
            if (AltezzaInsegnaMinima < 2.2f) errori.Add("l'insegna deve stare sopra i 2,2 m del passaggio");
            if (AltezzaInsegna <= 0f || AltezzaBanco <= 0f || LarghezzaBanco <= 0f) errori.Add("misure di banco e insegna non positive");
            if (LarghezzaScuro <= 0f || SpessoreScuro <= 0f || LarghezzaArchivolto <= 0f || AltezzaArchivolto <= 0f || SpessoreDavanzale <= 0f)
                errori.Add("misure di finestre e cornici non positive");
            if (AltezzaMensola <= 0f || LarghezzaMensola <= 0f || PassoMensole <= 0f || AltezzaFasciaTravetti <= 0f)
                errori.Add("misure dello sporto non positive");
            if (LatoBucaPontana <= 0f || SporgenzaBucaPontana <= 0f || PassoBuche <= 0f) errori.Add("misure delle buche pontaie non positive");
            if (AltezzaGronda <= 0f || PassoDentelli <= 0f || LarghezzaDente <= 0f || PassoTravettiGronda <= 0f || SpessoreTravetto <= 0f)
                errori.Add("misure della gronda non positive");
            if (AltezzaTrave <= 0f || LarghezzaTrave <= 0f || PassoTraviSoffitto <= 0f) errori.Add("misure delle travi non positive");
            if (BaseSelenite <= 0f || LatoPaloLegno <= 0f || LatoPaloLegno >= 1f || AltezzaArchitraveLegno <= 0f || AltezzaCapitello <= 0f ||
                AltezzaCapitelloMacigno <= 0f || SporgenzaCollareLegno <= 0f || AltezzaCollareLegno <= 0f) errori.Add("misure dei sostegni non valide");
            if (AltezzaCappello <= 0f || LarghezzaCappello < 1f || LatoApertura <= 0f || AltezzaApertura <= 0f)
                errori.Add("misure del comignolo non valide");
            if (LarghezzaAbbaino <= 0f || ProfonditaAbbaino <= 0f || AltezzaAbbaino <= 0f) errori.Add("misure dell'abbaino non positive");
            if (LarghezzaCoppoRialzato <= 0f || AltezzaCoppoRialzato <= 0f || CoppiRialzatiPerLato < 1) errori.Add("misure dei coppi rialzati non valide");
            return errori;
        }

        static void ControllaProbabilita(List<string> errori, float valore, string cosa)
        {
            if (valore < 0f || valore > 1f) errori.Add($"probabilità fuori da 0 a 1: {cosa}");
        }
    }
}
