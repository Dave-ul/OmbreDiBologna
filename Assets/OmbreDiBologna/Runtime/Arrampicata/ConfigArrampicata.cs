using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Costanti dell'arrampicata sugli appigli.</summary>
    [CreateAssetMenu(menuName = "Ombre/Config arrampicata", fileName = "ConfigArrampicata")]
    public sealed class ConfigArrampicata : ScriptableObject
    {
        [Header("Corpo appeso (m)")]
        [Tooltip("Dai piedi alle mani quando Nerina è appesa.")]
        [Min(0f)] public float AltezzaMani = 1.55f;
        [Tooltip("Dal bordo dell'appiglio all'asse del corpo, verso fuori.")]
        [Min(0f)] public float DistanzaDalMuro = 0.35f;

        [Header("Presa")]
        [Tooltip("Distanza massima tra le mani e il bordo per aggrapparsi in aria (m).")]
        [Min(0f)] public float RaggioPresa = 0.6f;
        [Tooltip("Scarto massimo tra lo sguardo e il muro per aggrapparsi (gradi).")]
        [Range(0f, 90f)] public float AngoloPresa = 70f;
        [Tooltip("Secondi per portare il corpo sull'appiglio appena preso.")]
        [Min(0f)] public float DurataAggancio = 0.12f;
        [Tooltip("Secondi dopo aver lasciato la presa in cui non ci si riaggrappa.")]
        [Min(0f)] public float PausaDopoRilascio = 0.35f;

        [Header("Ricerca del prossimo appiglio")]
        [Tooltip("Portata di un passo da un appiglio all'altro (m).")]
        [Min(0f)] public float PassoMassimo = 1.4f;
        [Tooltip("Portata di un salto da un appiglio all'altro (m).")]
        [Min(0f)] public float RaggioSalto = 3f;
        [Tooltip("Scarto massimo tra il comando e la direzione dell'appiglio (gradi).")]
        [Range(0f, 90f)] public float ConoDirezione = 50f;
        [Tooltip("Angolo massimo tra il muro attuale e quello dell'appiglio (gradi).")]
        [Range(0f, 90f)] public float AngoloTraMuri = 45f;
        [Tooltip("Sotto questa intensità il comando non sposta Nerina.")]
        [Range(0f, 1f)] public float SogliaComando = 0.5f;

        [Header("Spostamenti")]
        [Tooltip("Velocità dei passi tra appigli (m/s).")]
        [Min(0.01f)] public float VelocitaArrampicata = 2.5f;
        [Tooltip("Durata minima di un passo (s).")]
        [Min(0f)] public float DurataMinimaPasso = 0.15f;
        [Tooltip("Velocità lungo una cornice (m/s).")]
        [Min(0f)] public float VelocitaLaterale = 1.5f;
        [Min(0f)] public float DurataSalto = 0.45f;
        [Tooltip("Quanto sale l'arco di un salto tra appigli sopra la linea retta (m).")]
        [Min(0f)] public float AltezzaArcoSalto = 0.4f;

        [Header("Scavalco della sommità")]
        [Min(0f)] public float DurataScavalco = 0.6f;
        [Tooltip("Quanto Nerina avanza oltre il bordo, sopra il muro (m).")]
        [Min(0f)] public float ProfonditaScavalco = 0.45f;
        [Tooltip("Quanto i piedi passano sopra il bordo durante lo scavalco (m).")]
        [Min(0f)] public float SollevamentoScavalco = 0.4f;

        [Header("Salto all'indietro (m/s)")]
        [Min(0f)] public float SpintaIndietro = 4f;
        [Min(0f)] public float SpintaSu = 4f;
    }
}
