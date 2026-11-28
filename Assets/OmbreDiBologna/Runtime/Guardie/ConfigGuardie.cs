using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Costanti delle guardie dell'Ordine: vista, udito, sospetto, passo per stato, corpo e barra sopra la testa.</summary>
    [CreateAssetMenu(menuName = "Ombre/Config guardie", fileName = "ConfigGuardie")]
    public sealed class ConfigGuardie : ScriptableObject
    {
        [Header("Vista: cono principale")]
        [Tooltip("Altezza degli occhi dai piedi (m).")]
        [Min(0f)] public float AltezzaOcchi = 1.65f;
        [Min(0f)] public float DistanzaVista = 22f;
        [Tooltip("Ampiezza orizzontale del cono, da un lato all'altro (gradi).")]
        [Range(0f, 360f)] public float AngoloVista = 110f;
        [Tooltip("Gradi sopra l'orizzonte degli occhi: chi sta sui tetti vicini resta fuori dal cono.")]
        [Range(0f, 90f)] public float AngoloSopra = 30f;
        [Tooltip("Gradi sotto l'orizzonte degli occhi.")]
        [Range(0f, 90f)] public float AngoloSotto = 60f;
        [Tooltip("Fin qui la visibilità è piena (m); poi cala fino al limite della vista.")]
        [Min(0f)] public float DistanzaPiena = 6f;
        [Tooltip("Visibilità al limite della vista, rispetto a quella piena.")]
        [Range(0f, 1f)] public float VisibilitaAlLimite = 0.15f;

        [Header("Vista: periferia e condizioni")]
        [Min(0f)] public float DistanzaPeriferica = 7f;
        [Range(0f, 360f)] public float AngoloPeriferico = 200f;
        [Tooltip("Quanto vale la coda dell'occhio rispetto al cono principale.")]
        [Range(0f, 1f)] public float FattorePeriferico = 0.4f;
        [Tooltip("Visibilità di Lucio accovacciato rispetto a in piedi.")]
        [Range(0f, 1f)] public float FattoreAccovacciato = 0.5f;
        [Tooltip("In allerta, in caccia e in ricerca le distanze della vista si allungano di tanto.")]
        [Min(1f)] public float FattoreAttenzione = 1.3f;
        [Tooltip("Punti di Lucio su cui la guardia lancia i raggi, in frazioni della sua altezza (piedi, busto, testa).")]
        public float[] PuntiDelCorpo = { 0.15f, 0.55f, 0.9f };

        [Header("Udito (m)")]
        [Tooltip("Ogni passo di corsa a terra si sente fin qui.")]
        [Min(0f)] public float RaggioCorsa = 12f;
        [Min(0.05f)] public float IntervalloPassiCorsa = 0.35f;
        [Tooltip("L'atterraggio dopo un salto o una caduta si sente fin qui.")]
        [Min(0f)] public float RaggioAtterraggio = 10f;
        [Tooltip("Secondi minimi in volo perché l'atterraggio faccia rumore: un gradino non conta.")]
        [Min(0f)] public float VoloMinimo = 0.35f;
        [Tooltip("Con un muro in mezzo il raggio si accorcia di tanto.")]
        [Range(0f, 1f)] public float FattoreMuri = 0.5f;

        [Header("Sospetto (da 0 a 1)")]
        [Tooltip("Sospetto al secondo con visibilità piena.")]
        [Min(0f)] public float TassoSospetto = 1.5f;
        [Tooltip("Calo al secondo quando non vede niente (da tranquilla, o arrivata al punto da controllare).")]
        [Min(0f)] public float CaloSospetto = 0.08f;
        [Range(0f, 1f)] public float SogliaSospettosa = 0.2f;
        [Range(0f, 1f)] public float SogliaAllerta = 0.6f;
        [Tooltip("Un rumore sentito porta il sospetto almeno fin qui.")]
        [Range(0f, 1f)] public float SospettoDaRumore = 0.35f;
        [Tooltip("Una distrazione (sasso, monete, panni caduti) porta il sospetto almeno fin qui: tra sospettosa e allerta.")]
        [Range(0f, 1f)] public float SospettoDaDistrazione = 0.3f;
        [Tooltip("Secondi fermi a guardare quando la guardia diventa sospettosa, prima di andare a controllare.")]
        [Min(0f)] public float PausaSospetto = 1.2f;
        [Tooltip("In caccia, secondi senza vederlo prima di cominciare a cercarlo.")]
        [Min(0f)] public float TempoPerditaVista = 2.5f;
        [Min(0f)] public float DurataRicerca = 18f;
        [Tooltip("In ricerca il sospetto sale tanto più in fretta.")]
        [Min(1f)] public float FattoreRicerca = 2f;
        [Min(1)] public int PuntiRicerca = 4;
        [Min(0f)] public float RaggioRicerca = 6f;

        [Header("Passo per stato (m/s)")]
        [Min(0f)] public float VelocitaRonda = 1.4f;
        [Min(0f)] public float VelocitaSospettosa = 1.6f;
        [Min(0f)] public float VelocitaAllerta = 2.6f;
        [Tooltip("Lucio corre a 6 m/s: in corsa può staccarle.")]
        [Min(0f)] public float VelocitaCaccia = 5.2f;
        [Min(0f)] public float VelocitaRicerca = 2.2f;
        [Tooltip("Gradi al secondo con cui si gira verso il punto da guardare.")]
        [Min(0f)] public float VelocitaRotazione = 240f;
        [Tooltip("Arrivata al punto da controllare, si guarda intorno di tanti gradi per lato.")]
        [Range(0f, 180f)] public float AmpiezzaGuardaIntorno = 60f;
        [Min(0.1f)] public float PeriodoGuardaIntorno = 4f;

        [Header("Corpo e NavMesh")]
        [Min(0.05f)] public float Raggio = 0.35f;
        [Min(0.5f)] public float Altezza = 1.8f;
        [Min(0f)] public float Accelerazione = 10f;
        [Tooltip("Distanza a cui una tappa o un punto da controllare valgono raggiunti (m).")]
        [Min(0.05f)] public float DistanzaArrivo = 0.5f;
        [Tooltip("In caccia si ferma a tanto da Lucio: il combattimento arriva con il 4.1.")]
        [Min(0f)] public float DistanzaCattura = 1.4f;
        [Tooltip("Quanto lontano dal punto si cerca la NavMesh per raggiungerlo (Lucio sui tetti).")]
        [Min(0f)] public float RaggioCampionamento = 4f;

        [Header("Barra del sospetto")]
        [Tooltip("Altezza della barra sopra i piedi (m).")]
        [Min(0f)] public float AltezzaBarra = 2.25f;
        public Vector2 DimensioniBarra = new(0.8f, 0.09f);
        public Color SfondoBarra = new(0.08f, 0.07f, 0.06f, 1f);
        public Color BarraTranquilla = new(0.85f, 0.82f, 0.72f);
        public Color BarraSospettosa = new(0.95f, 0.8f, 0.25f);
        public Color BarraAllerta = new(0.95f, 0.5f, 0.12f);
        public Color BarraCaccia = new(0.85f, 0.12f, 0.08f);
        public Color BarraRicerca = new(0.55f, 0.35f, 0.75f);

        public float Velocita(StatoGuardia stato) => stato switch
        {
            StatoGuardia.Sospettosa => VelocitaSospettosa,
            StatoGuardia.InAllerta => VelocitaAllerta,
            StatoGuardia.InCaccia => VelocitaCaccia,
            StatoGuardia.Ricerca => VelocitaRicerca,
            _ => VelocitaRonda,
        };

        public Color ColoreBarra(StatoGuardia stato) => stato switch
        {
            StatoGuardia.Sospettosa => BarraSospettosa,
            StatoGuardia.InAllerta => BarraAllerta,
            StatoGuardia.InCaccia => BarraCaccia,
            StatoGuardia.Ricerca => BarraRicerca,
            _ => BarraTranquilla,
        };
    }
}
