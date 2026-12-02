using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Le costanti delle lanterne di ronda della missione 4: quanto una lanterna accesa fa vedere alle guardie vicine
    /// e fin dove si può spegnerla a mano o con il coltello da lancio.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config lanterne", fileName = "ConfigLanterne")]
    public sealed class ConfigLanterne : ScriptableObject
    {
        [Header("Luce di ronda")]
        [Tooltip("Oltre questa distanza dagli occhi la lanterna non aiuta più a vedere (m).")]
        [Min(0.1f)] public float RaggioLuce = 15f;
        [Tooltip("Quanto al massimo la lanterna accesa aggiunge alla visibilità della guardia vicina.")]
        [Range(0f, 1f)] public float PesoLuce = 0.75f;

        [Header("Spegnerla")]
        [Tooltip("Distanza a cui la lanterna si spegne a mano, senza arnesi (m).")]
        [Min(0f)] public float DistanzaAMano = 2f;
        [Tooltip("Portata del coltello da lancio che tronca la corda della lanterna (m).")]
        [Min(0f)] public float PortataColtello = 15f;
    }
}
