using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Costanti del generatore di isolati: pianta, lotti, piani, portici, facciate, tetti e colori.</summary>
    [CreateAssetMenu(menuName = "Ombre/Config città", fileName = "ConfigCitta")]
    public sealed class ConfigCitta : ScriptableObject
    {
        [Header("Pianta (m)")]
        [Tooltip("Seme del generatore: lo stesso seme dà la stessa città.")]
        public int Seme = 1506;
        [Tooltip("Lato degli isolati agli angoli della griglia 3x3.")]
        [Min(1f)] public float LatoIsolato = 44f;
        [Tooltip("Lato della piazza al centro della griglia.")]
        [Min(1f)] public float LatoPiazza = 36f;
        [Tooltip("Da facciata a facciata, anche attorno alla città.")]
        [Min(1f)] public float LarghezzaStrada = 6f;

        [Header("Lotti (m)")]
        [Tooltip("Le larghezze dei lotti e i lati degli isolati sono multipli di questo passo.")]
        [Min(0.1f)] public float Modulo = 0.5f;
        [Min(1f)] public float LarghezzaLottoMinima = 5f;
        [Min(1f)] public float LarghezzaLottoMassima = 9f;
        [Tooltip("Dalla facciata sulla strada a quella sul cortile.")]
        [Min(1f)] public float ProfonditaCase = 10f;

        [Header("Piani")]
        [Tooltip("Piani contando il piano terra con il portico.")]
        [Min(1)] public int PianiMinimi = 2;
        [Min(1)] public int PianiMassimi = 4;
        [Tooltip("Di quanti piani al massimo differiscono due case vicine.")]
        [Min(0)] public int SaltoPianiMassimo = 1;
        [Tooltip("Altezza del piano terra, fino al soffitto del portico (m).")]
        [Min(1f)] public float AltezzaPortico = 4.2f;
        [Tooltip("Altezza dei piani sopra il portico (m).")]
        [Min(1f)] public float AltezzaPiano = 3.2f;
        [Tooltip("Muro del sottotetto fra l'ultimo piano e la gronda (m): in Bologna 1506 viene da altezze-1506.tsv.")]
        [Min(0f)] public float AltezzaSottotetto = 0f;

        [Header("Portico (m)")]
        [Tooltip("Dalla fila dei pilastri al muro del piano terra.")]
        [Min(0.5f)] public float ProfonditaPortico = 3.5f;
        [Tooltip("Distanza desiderata tra i centri di due pilastri.")]
        [Min(1f)] public float PassoArchi = 3.6f;
        [Min(0.1f)] public float LatoPilastro = 0.6f;
        [Tooltip("Muro tra la chiave degli archi e il soffitto del portico.")]
        [Min(0f)] public float FasciaSopraArchi = 0.4f;
        [Tooltip("Segmenti del semicerchio di un arco.")]
        [Min(2)] public int SegmentiArco = 12;

        [Header("Facciata (m)")]
        [Tooltip("Distanza desiderata tra i centri di due finestre.")]
        [Min(0.5f)] public float PassoFinestre = 3f;
        [Min(0.1f)] public float LarghezzaFinestra = 1f;
        [Tooltip("Dal pavimento del piano al davanzale.")]
        [Min(0f)] public float AltezzaDavanzale = 1f;
        [Min(0.1f)] public float AltezzaFinestra = 1.4f;
        [Min(0.1f)] public float LarghezzaPorta = 1.2f;
        [Min(0.1f)] public float AltezzaPorta = 2.2f;
        [Tooltip("Quanto sporgono dal muro cornici, davanzali e capitelli.")]
        [Min(0.01f)] public float SporgenzaCornice = 0.15f;
        [Min(0.01f)] public float SpessoreCornice = 0.12f;
        [Tooltip("Spazio tra le cornici di due case vicine: due appigli che si toccano non si raggiungono di lato.")]
        [Min(0f)] public float SpazioTraCornici = 0.2f;

        [Header("Tetti")]
        [Tooltip("Pendenza delle falde (gradi): sotto la pendenza di scivolata ci si cammina.")]
        [Range(5f, 60f)] public float PendenzaFalde = 28f;
        [Tooltip("Quanto la falda sporge oltre la facciata (m).")]
        [Min(0f)] public float Gronda = 0.6f;
        [Tooltip("Larghezza di una fila di coppi (m).")]
        [Min(0.05f)] public float PassoCoppi = 0.3f;
        [Tooltip("Lunghezza di un coppo lungo la falda (m).")]
        [Min(0.05f)] public float LunghezzaCoppo = 0.45f;

        [Header("Comignoli (m)")]
        [Range(0f, 1f)] public float ProbabilitaComignolo = 0.6f;
        [Min(0.1f)] public float LatoComignolo = 0.6f;
        [Tooltip("Dalla falda alla cima del comignolo, sul lato a valle.")]
        [Min(0.1f)] public float AltezzaComignolo = 1.2f;

        [Header("Altane (m)")]
        [Range(0f, 1f)] public float ProbabilitaAltana = 0.15f;
        [Min(0.5f)] public float LatoAltana = 3f;
        [Tooltip("Dal pavimento dell'altana al suo tetto.")]
        [Min(0.5f)] public float AltezzaAltana = 2.2f;
        [Tooltip("Quanto il pavimento dell'altana sta sopra il colmo.")]
        [Min(0f)] public float AltezzaPavimentoAltana = 0.3f;
        [Min(0.05f)] public float LatoPalo = 0.15f;
        [Min(0.02f)] public float SpessoreTavolato = 0.12f;
        [Tooltip("Spazio minimo tra l'altana e i fianchi della casa.")]
        [Min(0f)] public float MargineAltana = 0.5f;

        [Header("Colori")]
        [Tooltip("Tinte delle facciate: mattone rosso e ocra. Due case vicine hanno tinte diverse.")]
        public Color[] Tinte = PaletteStile.TinteFacciata;
        [Tooltip("Arenaria di cornici, davanzali e capitelli.")]
        public Color Pietra = new(0.8f, 0.74f, 0.62f);
        public Color Coppi = new(0.68f, 0.34f, 0.2f);
        public Color Legno = new(0.42f, 0.28f, 0.16f);
        public Color Finestre = new(0.12f, 0.1f, 0.09f);
        [Tooltip("Strade e cortili.")]
        public Color Selciato = new(0.45f, 0.42f, 0.38f);
        [Tooltip("Pavimento della piazza.")]
        public Color Lastricato = new(0.64f, 0.57f, 0.49f);

        /// <summary>Una configurazione nuova con i valori predefiniti, per i test e chi non ne ha una.</summary>
        public static ConfigCitta Predefinita()
        {
            var config = CreateInstance<ConfigCitta>();
            config.name = "ConfigCitta";
            return config;
        }
    }
}
