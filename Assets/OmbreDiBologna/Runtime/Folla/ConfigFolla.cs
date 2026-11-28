using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Costanti della folla: corpo e passo dei popolani, gruppi in crocchio attorno a una guida, andatura.</summary>
    [CreateAssetMenu(menuName = "Ombre/Config folla", fileName = "ConfigFolla")]
    public sealed class ConfigFolla : ScriptableObject
    {
        [Header("Popolani")]
        [Min(0.05f)] public float Raggio = 0.28f;
        [Min(0.5f)] public float AltezzaMedia = 1.65f;
        [Tooltip("Scarto massimo dall'altezza media, in più o in meno (m).")]
        [Min(0f)] public float VariazioneAltezza = 0.08f;
        [Tooltip("Passo medio dei gruppi (m/s); Lucio cammina a 2,2 e corre a 6.")]
        [Min(0.1f)] public float VelocitaGruppi = 1.2f;
        [Tooltip("Scarto massimo dal passo medio, in più o in meno (m/s).")]
        [Min(0f)] public float VariazioneVelocita = 0.12f;
        [Tooltip("Velocità massima con cui un popolano rimasto indietro riprende il suo posto (m/s).")]
        [Min(0.1f)] public float VelocitaRincorsa = 1.9f;
        [Tooltip("Metri al secondo in più per ogni metro di distanza dal posto.")]
        [Min(0f)] public float GuadagnoRincorsa = 1.2f;
        [Min(0.1f)] public float Accelerazione = 6f;
        [Tooltip("Gradi al secondo con cui un popolano si gira.")]
        [Min(0f)] public float VelocitaRotazione = 300f;
        [Tooltip("Il popolano ricalcola il percorso quando il suo posto si sposta di tanto (m).")]
        [Min(0.01f)] public float NuovoPercorso = 0.25f;
        [Tooltip("Quanto lontano dal posto si cerca la NavMesh (m).")]
        [Min(0.1f)] public float RaggioCampionamento = 1.5f;

        [Header("Gruppi")]
        [Tooltip("I membri stanno in cerchio attorno alla guida, a questa distanza (m): al centro c'è posto per Lucio.")]
        [Min(0f)] public float RaggioCrocchio = 0.85f;
        [Tooltip("Fin qui di ritardo sul suo posto la guida va al passo pieno (m).")]
        [Min(0f)] public float RitardoTollerato = 1f;
        [Tooltip("Con un membro così indietro la guida si ferma ad aspettarlo (m).")]
        [Min(0.01f)] public float RitardoMassimo = 3f;
        [Tooltip("Gradi al secondo con cui il gruppo cambia direzione.")]
        [Min(1f)] public float VelocitaRotazioneGruppo = 120f;
        [Tooltip("Distanza a cui la guida è arrivata a una tappa (m).")]
        [Min(0.01f)] public float DistanzaArrivo = 0.3f;

        [Header("Andatura")]
        [Tooltip("Lunghezza di un passo (m): un ciclo di braccia e gambe sono due passi.")]
        [Min(0.1f)] public float LunghezzaPasso = 0.65f;
        [Tooltip("Oscillazione delle braccia avanti e indietro (gradi).")]
        [Range(0f, 90f)] public float AmpiezzaBraccia = 24f;
        [Range(0f, 90f)] public float AmpiezzaGambe = 22f;
        [Tooltip("Quanto sale il corpo a metà del passo (m).")]
        [Min(0f)] public float Sobbalzo = 0.03f;
        [Tooltip("Da questa velocità l'oscillazione è piena (m/s).")]
        [Min(0.1f)] public float VelocitaPiena = 1.1f;
        [Tooltip("Quanto in fretta l'oscillazione segue la velocità (al secondo).")]
        [Min(0.1f)] public float RitornoRiposo = 4f;
    }
}
