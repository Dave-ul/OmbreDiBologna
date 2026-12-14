using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Costanti delle torri di osservazione: raggio di scoperta, cima, giro della telecamera e segno sulla torre.</summary>
    [CreateAssetMenu(menuName = "Ombre/Config osservazione", fileName = "ConfigOsservazione")]
    public sealed class ConfigOsservazione : ScriptableObject
    {
        [Header("Scoperta (metri di gioco)")]
        [Tooltip("Raggio di scoperta per ogni metro di altezza della torre: più è alta, più lontano si vede. Con 15 (pianta a " +
                 "grandezza vera; era 10 con la scala 0,5) le torri in centro non arrivano alle porte della cerchia, che si scoprono " +
                 "arrivandoci a piedi.")]
        [Min(0f)] public float RaggioPerMetro = 15f;
        [Min(0f)] public float RaggioMinimo = 300f;
        [Tooltip("Il tetto del raggio: lo raggiungono solo le torri più alte, l'Asinelli (97 m) compreso.")]
        [Min(0f)] public float RaggioMassimo = 900f;

        [Header("Arrivo a piedi")]
        [Tooltip("Raggio entro cui un punto d'interesse si scopre passandoci vicino (m).")]
        [Min(0f)] public float RaggioArrivo = 40f;
        [Tooltip("Ogni quanti secondi si guarda dove sta Lucio per le scoperte arrivando (s).")]
        [Min(0.01f)] public float IntervalloArrivo = 0.5f;

        [Header("Cima")]
        [Tooltip("Quanto sotto la quota della terrazza possono stare i piedi (m).")]
        [Min(0f)] public float TolleranzaQuota = 0.5f;
        [Tooltip("Quanto oltre i lati della terrazza vale ancora la cima (m).")]
        [Min(0f)] public float MargineCima = 0.3f;
        [Tooltip("Secondi fermo a terra sulla cima prima che parta il giro.")]
        [Min(0f)] public float AttesaInCima = 0.5f;

        [Header("Giro della telecamera")]
        [Min(0.1f)] public float DurataGiro = 8f;
        [Tooltip("Secondi per allontanarsi all'inizio e per tornare alla fine.")]
        [Min(0f)] public float TempoAllontanamento = 1.5f;
        [Min(0f)] public float DistanzaGiro = 40f;
        [Tooltip("Gradi sopra l'orizzonte durante il giro: nei limiti di ConfigTelecamera.")]
        public float BeccheggioGiro = 20f;

        [Header("Segno sulla torre: pennone con il drappo")]
        public Color DrappoDaScoprire = new(0.86f, 0.8f, 0.62f);
        public Color DrappoScoperto = new(0.24f, 0.32f, 0.2f);
        [Min(0.1f)] public float AltezzaPennone = 3f;
        [Min(0.01f)] public float LatoPennone = 0.1f;
        [Tooltip("Larghezza e altezza del drappo (m): da lontano deve vedersi.")]
        public Vector2 Drappo = new(1.8f, 1.2f);
        [Tooltip("Distanza del pennone dai due lati dell'angolo della terrazza (m).")]
        [Min(0f)] public float RientroPennone = 0.4f;
    }
}
