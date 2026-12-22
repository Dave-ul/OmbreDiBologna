using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Costanti delle figure del 9.4: tetti dei LOD (dagli stessi valori di ConfigMateriali), soglie del LODGroup,
    /// atlante, altezze e palette dei colori per zona (palette del 9.1 più le tre tinture dell'epoca).
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config figure", fileName = "ConfigFigure")]
    public sealed class ConfigFigure : ScriptableObject
    {
        [Header("LOD e atlante")]
        [Min(1)] public int TriangoliLod0 = 3000;
        [Min(1)] public int TriangoliLod1 = 800;
        [Min(1)] public int TriangoliLod2 = 150;
        [Range(0f, 1f)] public float SogliaLod0 = 0.3f;
        [Range(0f, 1f)] public float SogliaLod1 = 0.1f;
        [Range(0f, 1f)] public float SogliaLod2 = 0.02f;
        [Min(64)] public int LatoAtlante = 1024;
        [Min(64)] public int LatoAtlanteWeb = 512;
        [Tooltip("Tinta del materiale comune: abbassa le stoffe al tono dei muri dipinti.")]
        public Color TintaFigura = new Color(0.86f, 0.86f, 0.86f, 1f);
        [Tooltip("Luminanza minima e massima del dettaglio normalizzato attorno al bianco.")]
        [Min(0.01f)] public float DettaglioMinimo = 0.35f;
        [Min(1f)] public float DettaglioMassimo = 1.55f;
        [Tooltip("Distanza di LOD nel LODGroup per le figure ferme.")]
        [Min(0.001f)] public float TransizioneLod0 = 0.02f;

        [Header("Costruttore")]
        /// <summary>Versione del costruttore: i prefab con una versione diversa si rifanno. 2 = corpo vestito ricavato dal corpo (giro A3).</summary>
        public const int VersioneCorrente = 28;
        [Min(1)] public int VersioneCostruttore = VersioneCorrente;
        [Tooltip("Tetto dei triangoli delle parti Quaternius prima della semplificazione al LOD0.")]
        [Min(100)] public int TriangoliSorgente = 6000;
        [Tooltip("Penalità di costo per i collassi su un bordo di colore.")]
        [Min(0f)] public float PenalitaColore = 25f;
        [Tooltip("Penalità di costo per i collassi su un bordo aperto.")]
        [Min(0f)] public float PenalitaBordo = 60f;

        [Header("Vesti ricavate dal corpo (giro A3)")]
        [Tooltip("Fattore di snellimento in posa di riposo: i vertici si avvicinano all'asse dell'osso.")]
        [Range(0.5f, 1.2f)] public float SnellimentoBusto = 0.88f;
        [Range(0.5f, 1.2f)] public float SnellimentoBraccia = 0.82f;
        [Range(0.5f, 1.2f)] public float SnellimentoGambe = 0.90f;
        [Tooltip("Spessore dei tessuti fuori dal corpo (m).")]
        [Min(0f)] public float SpessoreVeste = 0.018f;
        [Min(0f)] public float SpessoreCalze = 0.006f;
        [Min(0f)] public float SpessoreScarpe = 0.014f;
        [Tooltip("Fasce di zona per ascissa sull'osso: ultima parte del polpaccio per la scarpa, base del collo per il colletto, punta dell'avambraccio per il polsino.")]
        [Range(0f, 1f)] public float FasciaScarpa = 0.18f;
        [Range(0f, 1f)] public float FasciaColletto = 0.30f;
        [Range(0f, 1f)] public float FasciaPolsino = 0.12f;
        [Header("Orli ad anello")]
        [Min(3)] public int LatiOrlo = 12;
        [Min(0.002f)] public float AltezzaOrlo = 0.016f;
        [Min(0.001f)] public float SpessoreOrlo = 0.010f;
        [Min(0.01f)] public float RaggioPolsino = 0.052f;
        [Min(0.01f)] public float RaggioScarpa = 0.062f;

        [Header("Vetrina: luce a tre quarti davanti")]
        [Range(5f, 89f)] public float LuceVetrinaAltezza = 38f;
        [Range(1f, 89f)] public float LuceVetrinaLato = 35f;
        [Range(0.2f, 1.5f)] public float LuceVetrinaIntensita = 0.85f;

        [Header("Misure")]
        [Min(0.5f)] public float AltezzaUomo = 1.74f;
        [Min(0.5f)] public float AltezzaDonna = 1.62f;
        [Min(0.5f)] public float AltezzaLucio = 1.75f;
        [Min(0.5f)] public float AltezzaNerina = 1.63f;
        [Min(0.5f)] public float AltezzaCapitano = 1.84f;
        [Min(0.5f)] public float AltezzaPapa = 1.70f;
        [Min(0.5f)] public float AltezzaMichelangelo = 1.72f;
        [Min(0.5f)] public float AltezzaAnziano = 1.69f;
        [Min(0.5f)] public float AltezzaAnziana = 1.58f;
        [Min(0.5f)] public float CorporaturaForte = 1.08f;
        [Min(0.5f)] public float CorporaturaSnella = 0.96f;

        [Header("Palette: pelle e capelli")]
        public Color32[] Pelli =
        {
            new Color32(212, 166, 130, 255), new Color32(196, 148, 110, 255),
            new Color32(174, 126, 90, 255), new Color32(142, 100, 70, 255),
            new Color32(220, 178, 146, 255),
        };
        public Color32[] Capelli =
        {
            new Color32(58, 42, 28, 255), new Color32(86, 58, 34, 255),
            new Color32(42, 34, 30, 255), new Color32(122, 78, 42, 255),
            new Color32(150, 110, 62, 255),
        };
        public Color32 CapelliGrigi = new Color32(180, 178, 170, 255);
        public Color32 BarbaScura = new Color32(48, 36, 28, 255);

        [Header("Palette: vesti (palette del 9.1 e tinture dell'epoca)")]
        public Color32[] Vesti =
        {
            new Color32(160, 42, 34, 255),   // robbia
            new Color32(58, 79, 122, 255),   // guado
            new Color32(201, 169, 58, 255),  // guaderella
            new Color32(217, 168, 92, 255),  // ocra
            new Color32(122, 98, 72, 255),   // terra
            new Color32(163, 74, 50, 255),   // mattone
            new Color32(107, 71, 41, 255),   // legno
            new Color32(201, 191, 168, 255), // malta
            new Color32(153, 148, 135, 255), // macigno
            new Color32(102, 108, 70, 255),  // verde oliva
            new Color32(70, 78, 88, 255),    // grigio azzurro
            new Color32(94, 48, 40, 255),    // rosso scuro
        };
        public Color32 Terra => Vesti[4];
        public Color32 Guado = new Color32(58, 79, 122, 255);
        public Color32 Robbia = new Color32(160, 42, 34, 255);
        public Color32 Guaderella = new Color32(201, 169, 58, 255);
        public Color32 BiancoSporco = new Color32(214, 206, 186, 255);
        public Color32 CalzeScure = new Color32(74, 62, 50, 255);
        public Color32 ScarpeMarrone = new Color32(72, 48, 30, 255);
        public Color32 Cuoio = new Color32(107, 71, 41, 255);
        public Color32 Oro = new Color32(206, 170, 76, 255);

        public Color32 VesteNerina = new Color32(62, 78, 104, 255);
        public Color32 CorpettoNerina = new Color32(94, 48, 40, 255);

        [Header("Divisa e stemmi (inventati)")]
        public Color32 DivisaPrima = new Color32(122, 40, 30, 255);
        public Color32 DivisaSeconda = new Color32(212, 170, 92, 255);
        public Color32 StemmaOrdine = new Color32(34, 34, 40, 255);

        [Header("Papa (novembre 1506)")]
        public Color32 BiancoPapa = new Color32(238, 234, 222, 255);
        public Color32 RossoPapa = new Color32(172, 36, 34, 255);

        [Header("Folle ferme")]
        [Tooltip("Lato dei blocchi in cui si fondono le folle ferme (m).")]
        [Min(2f)] public float LatoBloccoFolla = 10f;
        [Tooltip("Oltre questa distanza il blocco passa alle sagome lontane (m).")]
        [Min(2f)] public float DistanzaFollaSemplice = 18f;

        [Header("Cavalli")]
        [Tooltip("Altezza alla punta delle orecchie (m): al garrese circa due terzi.")]
        [Min(0.5f)] public float AltezzaCavallo = 2.3f;
        [Min(0.5f)] public float AltezzaMula = 2.0f;
        public Color32 CavalloBaio = new Color32(139, 86, 48, 255);
        public Color32 CavalloMulaChiara = new Color32(168, 160, 146, 255);
        public Color32 CavalloMulaBruna = new Color32(112, 82, 56, 255);
        public Color32 CrinieraScura = new Color32(48, 36, 28, 255);

        public static ConfigFigure Predefinita()
        {
            var config = CreateInstance<ConfigFigure>();
            config.name = "ConfigFigure";
            return config;
        }

        public float AltezzaDi(RuoloFigura ruolo) => ruolo switch
        {
            RuoloFigura.Lucio => AltezzaLucio,
            RuoloFigura.Nerina => AltezzaNerina,
            RuoloFigura.Capitano => AltezzaCapitano,
            RuoloFigura.Papa => AltezzaPapa,
            RuoloFigura.Michelangelo => AltezzaMichelangelo,
            RuoloFigura.Anziano => AltezzaAnziano,
            RuoloFigura.Anziana => AltezzaAnziana,
            RuoloFigura.Popolana or RuoloFigura.Serva => AltezzaDonna,
            _ => AltezzaUomo,
        };

        public int TettoLod(int livello) => livello switch
        {
            0 => TriangoliLod0,
            1 => TriangoliLod1,
            _ => TriangoliLod2,
        };
    }
}
