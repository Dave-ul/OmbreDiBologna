using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Costanti del ciclo giorno-notte: ritmo del tempo, sole e luna, luce ambiente, nebbia della pianura, lumi e fiaccole,
    /// post-processing del Volume. Gli angoli sono elevazioni del sole sull'orizzonte, in gradi.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config atmosfera", fileName = "ConfigAtmosfera")]
    public sealed class ConfigAtmosfera : ScriptableObject
    {
        [Header("Cielo")]
        [Tooltip("Inclinazione dell'asse terrestre: verso il 1500 era circa 23,49° (oggi 23,44°).")]
        [Range(22f, 25f)] public float ObliquitaEclittica = 23.49f;

        [Header("Ritmo del tempo")]
        [Tooltip("Minuti di gioco per secondo reale: con 1 un giorno dura 24 minuti.")]
        [Min(0f)] public float MinutiPerSecondo = 1f;
        [Tooltip("Ora solare vera (mezzogiorno con il sole a sud) da cui parte la scena.")]
        [Range(0f, 23.99f)] public float OraIniziale = 9f;

        [Header("Fasce del crepuscolo (gradi di elevazione)")]
        [Tooltip("Sotto questa elevazione è notte piena: il crepuscolo civile finisce a -6°.")]
        public float ElevazioneNotte = -6f;
        [Tooltip("Sopra questa elevazione la luce ambiente è quella del giorno pieno.")]
        public float ElevazioneGiornoPieno = 15f;

        [Header("Sole")]
        [Min(0f)] public float IntensitaSole = 1.4f;
        [Tooltip("Il sole cresce dall'orizzonte fino a questa elevazione.")]
        [Min(0.1f)] public float ElevazioneSolePieno = 10f;
        [Tooltip("Luce calda del mattone: il sole alto resta un po' dorato.")]
        public Color ColoreSoleAlto = new(1f, 0.95f, 0.86f);
        public Color ColoreSoleBasso = new(1f, 0.52f, 0.26f);
        [Tooltip("Sopra questa elevazione il sole ha il colore alto.")]
        [Min(0.1f)] public float ElevazioneSoleBianco = 30f;

        [Header("Luna (luce fissa, accesa quando il sole è sotto)")]
        [Min(0f)] public float IntensitaLuna = 0.9f;
        public Color ColoreLuna = new(0.62f, 0.7f, 0.95f);
        [Tooltip("Elevazione e azimut della luna (gradi).")]
        public Vector2 DirezioneLuna = new(48f, 200f);
        [Tooltip("La luna si spegne quando il sole supera questa elevazione.")]
        public float ElevazioneLunaSpenta = 2f;

        [Header("Luce ambiente (cielo, orizzonte, suolo)")]
        public Color CieloGiorno = new(0.56f, 0.62f, 0.72f);
        public Color OrizzonteGiorno = new(0.6f, 0.55f, 0.48f);
        public Color SuoloGiorno = new(0.4f, 0.3f, 0.22f);
        public Color CieloCrepuscolo = new(0.4f, 0.36f, 0.48f);
        public Color OrizzonteCrepuscolo = new(0.62f, 0.4f, 0.3f);
        public Color SuoloCrepuscolo = new(0.22f, 0.16f, 0.14f);
        public Color CieloNotte = new(0.18f, 0.22f, 0.34f);
        public Color OrizzonteNotte = new(0.13f, 0.15f, 0.22f);
        public Color SuoloNotte = new(0.09f, 0.09f, 0.11f);

        [Header("Nebbia (densità esponenziale al quadrato, per metro di gioco)")]
        [Min(0f)] public float NebbiaGiorno = 0.0012f;
        [Min(0f)] public float NebbiaNotte = 0.0018f;
        [Tooltip("Densità all'alba nella stagione più nebbiosa: circa 150 m di vista.")]
        [Min(0f)] public float NebbiaAlba = 0.009f;
        [Tooltip("La nebbia del mattino sale da questa elevazione...")]
        public float AlbaInizio = -6f;
        [Tooltip("...è piena da questa...")]
        public float AlbaPiena = 1f;
        [Tooltip("...comincia a sciogliersi da questa...")]
        public float AlbaCalo = 4f;
        [Tooltip("...ed è sciolta a questa.")]
        public float AlbaFine = 14f;
        [Tooltip("Quanta nebbia all'alba per stagione (0-1): inverno, primavera, estate, autunno.")]
        public Vector4 NebbiaPerStagione = new(1f, 0.55f, 0.2f, 0.9f);
        public Color NebbiaColoreGiorno = new(0.74f, 0.72f, 0.68f);
        public Color NebbiaColoreCrepuscolo = new(0.72f, 0.6f, 0.55f);
        public Color NebbiaColoreNotte = new(0.07f, 0.08f, 0.11f);

        [Header("Lumi e fiaccole: accensione")]
        [Tooltip("Sotto questa elevazione del sole i lumi cominciano ad accendersi.")]
        public float ElevazioneAccensione = 3f;
        [Tooltip("Sotto questa sono accesi del tutto.")]
        public float ElevazioneLuciPiene = -4f;

        [Header("Lumi votivi alle immagini sacre (nel 1506 non c'era illuminazione pubblica)")]
        [Min(0f)] public float IntensitaLume = 1.6f;
        [Min(0.1f)] public float RaggioLume = 7f;
        [Tooltip("Distanza minima tra due lumi (m di gioco).")]
        [Min(1f)] public float DistanzaLumi = 45f;
        [Min(0)] public int MassimoLumi = 220;
        [Tooltip("Altezza del lume sul muro (sotto i 4,2 m del portico).")]
        [Min(0.5f)] public float AltezzaLume = 2.6f;
        [Tooltip("Di quanto il lume sporge dal muro.")]
        [Min(0f)] public float SporgenzaLume = 0.12f;
        [Tooltip("Spostamento dal centro della facciata, in parti della larghezza: lascia libera la porta.")]
        [Range(0f, 0.5f)] public float LatoLume = 0.3f;
        [Range(0f, 1f)] public float TremolioLume = 0.12f;

        [Header("Fiaccole alle porte e ai palazzi pubblici")]
        [Min(0f)] public float IntensitaFiaccola = 4f;
        [Min(0.1f)] public float RaggioFiaccola = 11f;
        [Min(0.5f)] public float AltezzaFiaccola = 3.2f;
        [Min(0f)] public float SporgenzaFiaccola = 0.3f;
        [Tooltip("Distanza della fiaccola dal bordo del varco della porta (m).")]
        [Min(0f)] public float ScostamentoDalVarco = 0.9f;
        [Tooltip("Distanza delle fiaccole dal centro della facciata dei palazzi, ai lati del portone (m). Agli spigoli no: sull'angolo " +
                 "del Palazzo comunale c'è la torre dell'Orologio.")]
        [Min(0f)] public float ScostamentoDalPortone = 3.5f;
        [Tooltip("Luoghi di Dati/luoghi-1506.tsv con due fiaccole sulla facciata: le sedi del governo, con la guardia.")]
        public string[] LuoghiConFiaccole = { "Palazzo comunale", "Palazzo del Podestà" };
        [Range(0f, 1f)] public float TremolioFiaccola = 0.25f;

        [Header("Lanterne della missione 2")]
        [Tooltip("Poche lanterne calde: il cortile resta scuro e i nascondigli funzionano.")]
        [Min(0f)]         public float IntensitaLanterna = 4.5f;
        [Min(0.1f)] public float RaggioLanterna = 12f;
        [Min(0.5f)] public float AltezzaLanterna = 2.2f;
        [Range(0f, 1f)] public float TremolioLanterna = 0.18f;
        public Color ColoreFiamma = new(1f, 0.6f, 0.26f);
        [Tooltip("Luminosità della fiamma vista da lontano (emissione HDR, la raccoglie il bloom).")]
        [Min(0f)] public float EmissioneFiamma = 6f;

        [Header("Post-processing di base")]
        [Min(0f)] public float SogliaBloom = 1f;
        [Min(0f)] public float IntensitaBloom = 0.5f;
        [Range(0f, 1f)] public float DispersioneBloom = 0.65f;
        [Range(-100f, 100f)] public float Contrasto = 5f;
        [Range(-100f, 100f)] public float Saturazione = 0f;
        [Tooltip("Filtro caldo che fa vibrare il rosso del mattone.")]
        public Color FiltroColore = new(1f, 0.985f, 0.96f);
        [Range(0f, 1f)] public float Vignettatura = 0.18f;

        [Header("Post-processing di notte (pesato dal buio)")]
        [Range(-100f, 100f)] public float TemperaturaNotte = -20f;
        [Range(-100f, 100f)] public float SaturazioneNotte = -35f;
        public float EsposizioneNotte = 0.85f;

        [Header("Post-processing dell'alba (pesato dalla nebbia del mattino)")]
        [Range(-100f, 100f)] public float TemperaturaAlba = 14f;
        [Range(-100f, 100f)] public float ContrastoAlba = -12f;
    }
}
