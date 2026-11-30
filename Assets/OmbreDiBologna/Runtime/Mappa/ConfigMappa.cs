using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Costanti della mappa: risoluzione della tela, colori da stampa del Cinquecento, spessori delle penne, cornice, rosa dei
    /// venti e nebbia delle zone non scoperte. Le regolazioni fatte a mano restano: l'asset si crea solo se manca.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config mappa", fileName = "ConfigMappa")]
    public sealed class ConfigMappa : ScriptableObject
    {
        [Header("Tela e disegno")]
        [Tooltip("Lato del PNG della pianta, in pixel; la tela è quadrata.")]
        [Range(256, 4096)] public int LatoPianta = 1600;
        [Tooltip("Campagna disegnata attorno alle mura (metri di gioco).")]
        [Min(0f)] public float MargineMondo = 140f;
        [Tooltip("Seme delle macchie di carta: lo stesso seme dà sempre lo stesso disegno.")]
        public int SemeMacchie = 1506;
        [Min(0)] public int NumeroMacchie = 180;
        [Min(1f)] public float RaggioMacchieMinimo = 6f;
        [Min(1f)] public float RaggioMacchieMassimo = 30f;
        [Tooltip("Di quanto rientrano gli isolati verso il loro centro, per lasciare vedere le strade (metri).")]
        [Min(0f)] public float RientroIsolati = 3f;

        [Header("Colori")]
        public Color Carta = new Color32(0xe8, 0xdc, 0xc0, 0xff);
        public Color CartaMacchia = new Color32(0xd9, 0xcb, 0xaa, 0xff);
        public Color Campagna = new Color32(0x98, 0xa6, 0x7e, 0xff);
        public Color CampagnaTratteggio = new Color32(0x7d, 0x8b, 0x66, 0xff);
        public Color IsolatoCoppo = new Color32(0xb5, 0x71, 0x4e, 0xff);
        public Color IsolatoOcra = new Color32(0xc3, 0x9a, 0x62, 0xff);
        public Color IsolatoTratteggio = new Color32(0x6e, 0x4a, 0x35, 0xff);
        public Color Inchiostro = new Color32(0x2b, 0x21, 0x18, 0xff);
        [Tooltip("Rosso della rubrica, per le punte alterne della rosa dei venti.")]
        public Color Rubrica = new Color32(0x8b, 0x1e, 0x1e, 0xff);
        public Color Canale = new Color32(0x4a, 0x7d, 0x78, 0xff);
        public Color Mura = new Color32(0x24, 0x1a, 0x13, 0xff);

        [Header("Spessori (pixel)")]
        [Min(0.5f)] public float SpessoreContorno = 1.5f;
        [Min(0.5f)] public float SpessoreCanale = 6f;
        [Min(1f)] public float SpessoreMura = 14f;
        [Min(1f)] public float LatoPorta = 16f;
        public float PassoTratteggioIsolati = 10f;
        public float SpessoreTratteggioIsolati = 1.4f;
        public float PassoTratteggioCampagna = 26f;
        public float SpessoreTratteggioCampagna = 2.4f;

        [Header("Cornice")]
        [Min(2f)] public float DistanzaCornice = 18f;
        [Min(0.5f)] public float SpessoreCornice = 3f;
        [Min(2f)] public float DistanzaCorniceInterna = 28f;
        [Min(0.5f)] public float SpessoreCorniceInterna = 1.5f;

        [Header("Rosa dei venti")]
        [Tooltip("Raggio esterno della rosa, in pixel, e posizione in frazione della tela (0,0 in basso a sinistra).")]
        [Min(10f)] public float RaggioRosa = 110f;
        [Tooltip("In alto a sinistra la rosa sta sulla campagna, lontana dalle mura.")]
        public Vector2 PosizioneRosa = new(0.12f, 0.88f);
        [Min(1f)] public float RaggioCentroRosa = 10f;

        [Header("Nomi dei punti")]
        [Tooltip("Quanto è largo un carattere di un nome, in frazione della tela: serve a sapere dove finisce un nome.")]
        [Range(0.001f, 0.05f)] public float LarghezzaCarattereSegni = 0.011f;
        [Tooltip("Altezza di un nome con il suo riquadro, in frazione della tela.")]
        [Range(0.005f, 0.1f)] public float AltezzaSegni = 0.036f;
        [Tooltip("File su cui si alternano i nomi, per non sovrapporsi in verticale.")]
        [Range(1, 4)] public int RigheSegni = 2;
        [Tooltip("Di quanto scende ogni fila di nomi (frazione dell'altezza della mappa); più dell'altezza di un nome, se no si toccano.")]
        [Range(0f, 0.1f)] public float SfalsamentoSegni = 0.042f;

        [Header("Nebbia")]
        [Tooltip("Celle del lato della griglia di copertura.")]
        [Range(16, 512)] public int LatoNebbia = 128;
        [Tooltip("Lato della texture della nebbia, in pixel.")]
        [Range(32, 2048)] public int LatoTessituraNebbia = 512;
        [Tooltip("Larghezza del bordo sfumato attorno a ciò che una torre scopre (metri).")]
        [Min(0f)] public float SfumaturaNebbia = 45f;
        [Tooltip("Raggio di scoperta per le torri di cui non si conosce l'altezza (metri).")]
        [Min(1f)] public float RaggioScoperta = 300f;
        [Range(0f, 1f)] public float OpacitaNebbia = 0.88f;
        public Color ColoreNebbia = new Color32(0xe8, 0xdc, 0xc0, 0xff);
    }
}
