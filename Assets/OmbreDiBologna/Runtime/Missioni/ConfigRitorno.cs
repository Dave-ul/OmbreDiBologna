using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Costanti della missione 7 "Il ritorno": il duello di Ferracane tra le rovine della rocca di Galliera, la caduta della
    /// statua di Giulio II davanti a San Petronio e i posti delle due parti sulla pianta. L'asset lo crea il builder del passo B
    /// in Generati/Config; qui ci sono solo le costanti, senza numeri magici sparsi.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config ritorno", fileName = "ConfigRitorno")]
    public sealed class ConfigRitorno : ScriptableObject
    {
        [Header("Duello di Ferracane")]
        [Tooltip("Salute del capitano: più di una guardia sana, perché è un duellante.")]
        [Min(1f)] public float SaluteDuellante = 120f;
        [Tooltip("Contrattacchi che servono a Lucio per abbatterlo: è sempre in guardia e li para tutti gli altri colpi.")]
        [Min(1)] public int ContrattacchiPerVincerlo = 3;
        [Tooltip("Secondi in cui Ferracane resta scoperto dopo che Lucio gli ha parato un colpo (s).")]
        [Min(0.05f)] public float AperturaDuellante = 1.2f;

        [Header("Caduta della statua")]
        [Tooltip("Secondi di oscillazione prima che la statua si stacchi dalla facciata (s).")]
        [Min(0.01f)] public float OscillazioneStatua = 2.5f;
        [Tooltip("Secondi della caduta vera e propria, dal distacco all'impatto (s).")]
        [Min(0.1f)] public float CadutaStatua = 1.8f;
        [Tooltip("Ampiezza dell'oscillazione attorno alla verticale, da un lato all'altro (gradi).")]
        [Min(0f)] public float AmpiezzaOscillazione = 3f;

        [Header("Rocca di Galliera")]
        [Tooltip("Quanto davanti alla facciata in rovina si raduna la folla (m).")]
        [Min(0f)] public float DistanzaFollaDaiRuderi = 12f;
        [Tooltip("Dove comincia Lucio, davanti ai ruderi (m).")]
        [Min(1f)] public float DistanzaPartenzaDaiRuderi = 22f;
        [Tooltip("Quanto la partenza sta di lato rispetto all'asse della facciata (m).")]
        [Min(0f)] public float ScostamentoPartenza = 4f;
        [Tooltip("Quanto Ferracane sta di lato dal centro delle rovine (m).")]
        [Min(0f)] public float ScostamentoFerracane = 5f;
        [Tooltip("Quanto il capopopolo sta di lato nella folla (m).")]
        [Min(0f)] public float ScostamentoCapopopolo = 2f;
        [Tooltip("Oltre la partenza, quanto corre la fuga dai ruderi (m).")]
        [Min(1f)] public float DistanzaFuga = 25f;
        [Tooltip("Distanza minima della partenza da Ferracane (m): il duello non si apre di sorpresa.")]
        [Min(1f)] public float DistanzaMinimaPartenzaRocca = 20f;
        [Tooltip("Quanto Nerina sta di lato dal colmo del tetto vicino (m).")]
        [Min(0f)] public float ScostamentoNerina = 1.2f;

        [Header("Ponteggi di San Petronio")]
        [Tooltip("Distanza verticale tra un pianerottolo e l'altro dei ponteggi (m).")]
        [Min(0.5f)] public float PassoPonteggi = 4f;
        [Tooltip("Quanto i ponteggi stanno davanti alla facciata (m).")]
        [Min(0.1f)] public float DistanzaPonteggiDallaFacciata = 1.2f;
        [Tooltip("Larghezza del varco fra le assi davanti alla statua: la statua cade attraverso, senza toccarle (m).")]
        [Min(0.5f)] public float LarghezzaVarcoPonteggi = 2.4f;
        [Tooltip("Larghezza delle assi e degli appigli dei pianerottoli (m).")]
        [Min(1f)] public float LarghezzaPonteggi = 8f;
        [Tooltip("Larghezza delle traverse a metà fra un pianerottolo e l'altro (m).")]
        [Min(0.5f)] public float LarghezzaTraversa = 1.4f;
        [Tooltip("Distanza massima tra due appigli dei ponteggi (m): oltre, il salto non arriva.")]
        [Min(0.5f)] public float PassoMassimoAppigli = 2.2f;
        [Tooltip("Spazio minimo tra due appigli contigui (m): due bordi che si toccano non si raggiungono di lato.")]
        [Min(0.05f)] public float SpazioMinimoTraAppigli = 0.5f;
        [Tooltip("Lato dei pali diritti dei ponteggi (m).")]
        [Min(0.02f)] public float LatoPalo = 0.14f;
        [Tooltip("Spessore delle assi dei pianerottoli (m).")]
        [Min(0.01f)] public float SpessoreAsse = 0.08f;
        [Tooltip("Quanto Torrani sta di lato in cima ai ponteggi (m).")]
        [Min(0f)] public float ScostamentoTorrani = 1.5f;
        [Tooltip("Quanto il perno della statua sporge dalla facciata (m): da lì ruota e cade.")]
        [Min(0f)] public float SporgenzaBaseStatua = 0.3f;
        [Tooltip("La statua deve cadere almeno tanto lontano dalla folla (m).")]
        [Min(0f)] public float MargineCadutaDallaFolla = 6f;
        [Tooltip("Distanza minima della partenza dai ponteggi (m).")]
        [Min(1f)] public float DistanzaMinimaPartenzaStatua = 20f;
        [Tooltip("Quanto vicino deve arrivare Lucio perché Ferracane lo provochi a duello (m).")]
        [Min(1f)] public float DistanzaProvocazione = 10f;

        [Header("Folla delle due parti")]
        [Tooltip("Figure ferme davanti ai ruderi della rocca, in poche mesh (ogni figura costa come nel Guasto).")]
        [Min(0)]         public int FigureRocca = 48;
        [Tooltip("Figure ferme in Piazza Maggiore, in poche mesh.")]
        [Min(0)]         public int FigurePiazza = 60;
        [Min(0.5f)] public float PassoFigure = 1.15f;
        [Tooltip("File di figure ferme: la prima davanti, le altre dietro.")]
        [Min(1)] public int FileFigure = 5;
        [Tooltip("Quanto la prima fila sta lontana dai ruderi o dalla statua (m).")]
        [Min(0.5f)] public float DistanzaPrimaFila = 2f;
        [Tooltip("Quanto la folla si tiene lontana dal punto dove arriva la statua (m).")]
        [Min(1f)] public float RaggioLiberoStatua = 7f;
        [Tooltip("Quanto la folla davanti ai ruderi si tiene lontana da Ferracane (m).")]
        [Min(1f)] public float RaggioLiberoRuderi = 6f;
        [Min(0)] public int GruppiMobili = 3;
        [Min(2)] public int PopolaniPerGruppo = 4;
        [Min(0.5f)] public float ScostamentoGruppi = 1f;
        [Tooltip("Seme delle figure ferme e dei gruppi: stessa folla a ogni costruzione.")]
        public int SemeFolla = 1511;

        [Header("Guardie delle due parti")]
        [Tooltip("Guardie papali alla rocca, oltre a Ferracane.")]
        [Min(0)] public int GuardieRocca = 3;
        [Tooltip("Guardie in piazza e sui ponteggi, oltre a Torrani.")]
        [Min(0)] public int GuardieStatua = 4;
        [Min(0f)] public float SostaGuardia = 2.5f;
        [Min(1f)] public float PassoTappeGuardia = 8f;
        public int SemeGuardie = 1512;

        [Header("Polvere della statua")]
        [Tooltip("Particelle della polvere all'impatto della statua.")]
        [Min(1)] public int ParticellePolvereStatua = 30;
        [Tooltip("Secondi di vita della polvere (s).")]
        [Min(0.1f)] public float DurataPolvereStatua = 1.6f;
        [Tooltip("Raggio della nuvola di polvere all'impatto (m).")]
        [Min(0.1f)] public float RaggioPolvereStatua = 2.5f;
        [Tooltip("Velocità con cui la polvere si allarga (m/s).")]
        [Min(0f)] public float VelocitaPolvereStatua = 1.2f;
        [Tooltip("Dimensione delle particelle di polvere (m).")]
        [Min(0.01f)] public float DimensionePolvereStatua = 0.7f;

        [Header("NavMesh")]
        [Tooltip("Metri oltre l'ultimo posto della missione coperti dalla NavMesh.")]
        [Min(0f)] public float MargineNavMesh = 14f;
    }
}
