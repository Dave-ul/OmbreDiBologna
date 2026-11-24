using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Costanti del movimento a terra e in aria di Nerina.</summary>
    [CreateAssetMenu(menuName = "Ombre/Config movimento", fileName = "ConfigMovimento")]
    public sealed class ConfigMovimento : ScriptableObject
    {
        [Header("Velocità (m/s)")]
        [Min(0f)] public float VelocitaCamminata = 2.2f;
        [Min(0f)] public float VelocitaCorsa = 6f;
        [Min(0f)] public float VelocitaAccovacciata = 1.3f;

        [Header("Accelerazioni (m/s²)")]
        [Min(0f)] public float Accelerazione = 22f;
        [Min(0f)] public float Decelerazione = 28f;
        [Range(0f, 1f)] public float ControlloInAria = 0.35f;

        [Header("Salto e gravità")]
        [Min(0f)] public float AltezzaSalto = 1.1f;
        [Min(0f)] public float Gravita = 22f;
        [Min(0f)] public float VelocitaCadutaMassima = 40f;
        [Tooltip("Spinta verso il basso da fermi, per restare attaccati a rampe e scalini (m/s).")]
        [Min(0f)] public float Aderenza = 2f;
        [Tooltip("Secondi dopo aver lasciato il bordo in cui il salto vale ancora.")]
        [Min(0f)] public float TolleranzaBordo = 0.12f;
        [Tooltip("Secondi per cui un salto premuto in aria resta valido per l'atterraggio.")]
        [Min(0f)] public float MemoriaSalto = 0.15f;

        [Header("Corpo (m)")]
        [Min(0.1f)] public float AltezzaInPiedi = 1.7f;
        [Min(0.1f)] public float AltezzaAccovacciata = 1.05f;
        [Min(0.05f)] public float Raggio = 0.3f;
        [Tooltip("Gradino più alto che si sale camminando.")]
        [Min(0f)] public float AltezzaGradino = 0.35f;
        [Tooltip("Strato di contatto del CharacterController.")]
        [Min(0.001f)] public float Pelle = 0.03f;
        [Tooltip("Pendenza massima percorribile a piedi (gradi).")]
        [Range(0f, 90f)] public float PendenzaMassima = 45f;
        [Tooltip("Sotto questa quota Nerina torna al punto di partenza (m).")]
        public float QuotaRitorno = -30f;

        [Header("Scivolata sulle falde")]
        [Tooltip("Da questa pendenza in su Nerina scivola invece di camminare (gradi).")]
        [Range(0f, 90f)] public float PendenzaScivolata = 35f;
        [Tooltip("Oltre questa pendenza la superficie è una parete o lo spigolo di un blocco, non una falda (gradi).")]
        [Range(0f, 90f)] public float PendenzaMassimaScivolata = 60f;
        [Tooltip("Coefficiente d'attrito della scivolata.")]
        [Min(0f)] public float AttritoScivolata = 0.2f;
        [Min(0f)] public float VelocitaScivolataMassima = 10f;
        [Tooltip("Accelerazione laterale che il comando dà durante la scivolata (m/s²).")]
        [Min(0f)] public float SterzataScivolata = 6f;

        [Header("Orientamento")]
        [Tooltip("Gradi al secondo con cui Nerina si gira verso la direzione di marcia.")]
        [Min(0f)] public float VelocitaRotazione = 720f;
        [Tooltip("Sotto questa intensità del comando Nerina non si gira e risulta ferma.")]
        [Range(0f, 1f)] public float SogliaMovimento = 0.1f;
    }
}
