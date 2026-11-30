using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Costanti delle missioni: lo sguardo e il passo dei personaggi che si muovono, il raggio dei luoghi e quanto restano i
    /// messaggi dell'HUD.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config missioni", fileName = "ConfigMissioni")]
    public sealed class ConfigMissioni : ScriptableObject
    {
        [Header("Vista")]
        [Tooltip("Sotto questa visibilità nessuna guardia conta come testimone: la stessa soglia di ConfigNotorieta.VisibilitaTestimone.")]
        [Range(0f, 1f)] public float VisibilitaVisto = 0.25f;

        [Header("Personaggi che si muovono")]
        [Tooltip("Altezza degli occhi dai piedi (m).")]
        [Min(0f)] public float AltezzaOcchi = 1.6f;
        [Tooltip("Fin dove vede un personaggio che non è una guardia (m).")]
        [Min(0f)] public float DistanzaVistaPersonaggio = 18f;
        [Tooltip("Ampiezza del cono di chi guarda, da un lato all'altro (gradi).")]
        [Range(0f, 360f)] public float AngoloVistaPersonaggio = 100f;
        [Tooltip("Passo d'uomo (m/s): ser Anselmo non corre.")]
        [Min(0.1f)] public float Passo = 1.4f;
        [Tooltip("Distanza a cui una tappa vale raggiunta (m).")]
        [Min(0.05f)] public float DistanzaArrivo = 0.5f;
        [Tooltip("Gradi al secondo con cui il personaggio si gira nel senso del moto.")]
        [Min(0f)] public float VelocitaRotazione = 180f;

        [Header("Luoghi")]
        [Tooltip("Raggio del gizmo di un LuogoMissione, se il suo è zero (m).")]
        [Min(0.1f)] public float RaggioLuogo = 3f;

        [Header("HUD")]
        [Tooltip("Secondi che restano i messaggi delle missioni (obiettivo completato, riuscita, fallita).")]
        [Min(0.5f)] public float DurataMessaggio = 4f;
    }
}
