using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Come parte un lancio: velocità e alzo con la telecamera al beccheggio neutro, raggio del rumore all'arrivo.</summary>
    [Serializable]
    public struct ParametriLancio
    {
        [Min(0f)] public float Velocita;
        [Tooltip("Gradi sopra l'orizzonte con la telecamera al beccheggio neutro.")]
        [Range(-90f, 90f)] public float Alzo;
        [Tooltip("Il rumore all'arrivo si sente fin qui senza muri in mezzo (m).")]
        [Min(0f)] public float RaggioRumore;
    }

    /// <summary>Costanti delle distrazioni: lancio di sassi e monete, scorta, popolani che accorrono alle monete, panni stesi.</summary>
    [CreateAssetMenu(menuName = "Ombre/Config distrazioni", fileName = "ConfigDistrazioni")]
    public sealed class ConfigDistrazioni : ScriptableObject
    {
        [Header("Lanci")]
        [Tooltip("Il sasso batte su pietra e si sente da lontano.")]
        public ParametriLancio Sasso = new() { Velocita = 13f, Alzo = 30f, RaggioRumore = 16f };
        [Tooltip("Una manciata di monete: si getta a pochi passi, il tintinnio e il vocio di chi le raccoglie si sentono meno.")]
        public ParametriLancio Monete = new() { Velocita = 7f, Alzo = 35f, RaggioRumore = 11f };
        [Tooltip("Beccheggio della telecamera a cui il lancio ha l'alzo dei parametri: abbassandola il tiro sale, alzandola scende.")]
        public float BeccheggioNeutro = 15f;
        [Range(-90f, 90f)] public float AlzoMinimo = 5f;
        [Range(-90f, 90f)] public float AlzoMassimo = 60f;
        [Min(0f)] public float Gravita = 9.81f;
        [Tooltip("Da dove parte il lancio, sopra i piedi di Lucio (m).")]
        [Min(0f)] public float AltezzaLancio = 1.5f;
        [Tooltip("E quanto davanti a lui (m).")]
        [Min(0f)] public float AvantiLancio = 0.4f;
        [Tooltip("Il lancio si ferma su una superficie la cui normale sale almeno di tanto (coseno della pendenza): sui muri rimbalza.")]
        [Range(0f, 1f)] public float NormaleMinimaAppoggio = 0.6f;
        [Tooltip("Velocità che resta dopo un rimbalzo su un muro.")]
        [Range(0f, 1f)] public float SmorzamentoRimbalzo = 0.35f;
        [Tooltip("Dopo tanti rimbalzi si ferma dove tocca.")]
        [Min(0)] public int RimbalziMassimi = 3;
        [Tooltip("Oltre questo tempo in volo un lancio sparisce senza far rumore, finito fuori dal mondo (s).")]
        [Min(0.1f)] public float VoloMassimo = 6f;
        [Tooltip("Quanto resta a terra prima di sparire (s).")]
        [Min(0f)] public float DurataATerra = 20f;

        [Header("Scorta")]
        [Min(0)] public int SassiIniziali = 6;
        [Tooltip("Manciate di monete in borsa.")]
        [Min(0)] public int ManciateIniziali = 3;
        [Tooltip("Secondi minimi tra due lanci.")]
        [Min(0f)] public float IntervalloLanci = 0.8f;

        [Header("Popolani attratti dalle monete")]
        [Tooltip("Accorrono i popolani entro questa distanza in pianta dalle monete (m).")]
        [Min(0f)] public float RaggioRichiamo = 9f;
        [Tooltip("Scarto di quota massimo tra popolano e monete (m).")]
        [Min(0f)] public float DislivelloRichiamo = 1.5f;
        [Min(1)] public int MassimoRichiamati = 6;
        [Tooltip("Si chinano in cerchio attorno alle monete, a questa distanza (m).")]
        [Min(0f)] public float RaggioRaccolta = 0.75f;
        [Tooltip("Distanza dal posto a cui un popolano comincia a raccogliere (m).")]
        [Min(0.05f)] public float DistanzaArrivo = 0.5f;
        [Tooltip("Secondi chinati a raccogliere e a litigarsi le monete.")]
        [Min(0f)] public float DurataRaccolta = 7f;
        [Tooltip("Chi non arriva in tempo rinuncia e torna al suo gruppo (s).")]
        [Min(0f)] public float TempoMassimoArrivo = 8f;
        [Tooltip("Passo di chi corre alle monete (m/s).")]
        [Min(0.1f)] public float VelocitaRichiamo = 2.4f;
        [Tooltip("Di quanto si abbassa la figura chinata a raccogliere (m).")]
        [Min(0f)] public float AbbassamentoRaccolta = 0.35f;

        [Header("Panni stesi")]
        [Tooltip("Distanza in pianta dal gancio della corda a cui Lucio arriva a tagliarla (m).")]
        [Min(0f)] public float DistanzaTaglio = 1.5f;
        [Tooltip("Scarto di quota massimo tra i piedi di Lucio e il gancio (m).")]
        [Min(0f)] public float DislivelloTaglio = 2f;
        [Tooltip("Secondi dei panni in caduta, dalla corda a terra.")]
        [Min(0.05f)] public float DurataCaduta = 0.9f;
        [Tooltip("Il mucchio dei panni caduti: alto così (m), basso perché Lucio lo scavalchi; le guardie non passano.")]
        [Min(0.1f)] public float AltezzaMucchio = 1.1f;
        [Tooltip("Quanto è largo il mucchio lungo il vicolo (m).")]
        [Min(0.1f)] public float ProfonditaMucchio = 1.8f;
        [Tooltip("Il tonfo dei panni bagnati e il grido della lavandaia si sentono fin qui (m).")]
        [Min(0f)] public float RaggioRumorePanni = 14f;
    }
}
