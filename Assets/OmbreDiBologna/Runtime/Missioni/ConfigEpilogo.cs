using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Le costanti dell'epilogo: dove sta Lucio nella piazza, quanti sono quelli della Compagnia e quanto si allargano
    /// attorno alle vasche, dove aspettano i fratelli alla porta e a che ora si accendono le lanterne.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config epilogo", fileName = "ConfigEpilogo")]
    public sealed class ConfigEpilogo : ScriptableObject
    {
        [Header("Partenza e Compagnia")]
        [Tooltip("Distanza minima dalle vasche della partenza di Lucio, su una strada (m).")]
        [Min(1f)] public float DistanzaMinimaDalleVasche = 50f;
        [Tooltip("Distanza massima dalle vasche della partenza di Lucio, su una strada (m).")]
        [Min(1f)] public float DistanzaMassimaDalleVasche = 80f;
        [Tooltip("Quante figure della Compagnia del Portico stanno sulla riva.")]
        [Min(0)] public int FigureCompagnia = 12;
        [Tooltip("Quanto si allargano le figure attorno alle vasche (m).")]
        [Min(0.5f)] public float RaggioCompagnia = 2.5f;

        [Header("Alla porta")]
        [Tooltip("Quanto dentro la città sta il punto d'arrivo davanti alla porta (m).")]
        [Min(1f)] public float DistanzaDestinoDallaPorta = 6f;
        [Tooltip("Quanto più dentro dei fratelli sta il punto d'arrivo (m).")]
        [Min(0.5f)] public float DistanzaFratelliDallaPorta = 3f;
        [Tooltip("Distanza laterale dei due cavalli dai fratelli (m).")]
        [Min(0.2f)] public float ScostamentoCavalli = 1.2f;

        [Header("Obiettivi e luce")]
        [Tooltip("Raggio dell'ultimo obiettivo, quello del destino (m).")]
        [Min(0.5f)] public float RaggioDestino = 4f;
        [Tooltip("Dall'ora in poi è sera e le lanterne sono accese.")]
        [Range(0f, 24f)] public float OraSera = 18f;

        [Header("Titoli di coda")]
        [Tooltip("Secondi in cui il testo finale resta da solo sullo schermo, prima dei crediti.")]
        [Min(0.5f)] public float SecondiTestoFinale = 4f;
        [Tooltip("Secondi della dissolvenza in entrata e in uscita del testo finale.")]
        [Min(0f)] public float DissolvenzaTestoFinale = 0.6f;
    }
}
