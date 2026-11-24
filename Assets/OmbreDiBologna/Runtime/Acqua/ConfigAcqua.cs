using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Costanti del nuoto nel canale e nelle vasche dei tintori e del tuffo dai punti alti.</summary>
    [CreateAssetMenu(menuName = "Ombre/Config acqua", fileName = "ConfigAcqua")]
    public sealed class ConfigAcqua : ScriptableObject
    {
        [Header("Profondità dei piedi sotto la superficie (m)")]
        [Tooltip("Da qui in giù Nerina smette di camminare e nuota.")]
        [Min(0f)] public float ProfonditaNuoto = 1.2f;
        [Tooltip("A nuoto, sopra questa profondità tocca il fondo e torna a camminare.")]
        [Min(0f)] public float ProfonditaUscita = 1f;
        [Tooltip("Dove stanno i piedi quando galleggia con la testa fuori.")]
        [Min(0f)] public float ProfonditaGalleggiamento = 1.35f;
        [Tooltip("Dove stanno i piedi quando si immerge con la testa sotto.")]
        [Min(0f)] public float ProfonditaImmersione = 1.9f;
        [Tooltip("Acqua alta almeno così attutisce qualsiasi caduta.")]
        [Min(0f)] public float ProfonditaSicura = 1.5f;

        [Header("Nuoto (m/s)")]
        [Min(0f)] public float VelocitaNuoto = 2f;
        [Tooltip("Velocità con la corsa tenuta.")]
        [Min(0f)] public float VelocitaNuotoVeloce = 3.2f;
        [Min(0f)] public float VelocitaImmersa = 1.4f;
        [Tooltip("Accelerazione orizzontale in acqua (m/s²).")]
        [Min(0f)] public float AccelerazioneNuoto = 5f;
        [Tooltip("Accelerazione con cui l'acqua frena e corregge il moto verticale (m/s²).")]
        [Min(0f)] public float FrenataIngresso = 90f;
        [Tooltip("Velocità massima con cui sale o scende verso la profondità voluta.")]
        [Min(0f)] public float VelocitaVerticale = 2.5f;
        [Tooltip("Velocità verticale per ogni metro di scarto dalla profondità voluta (1/s).")]
        [Min(0f)] public float RitornoProfondita = 3f;
        [Tooltip("Gradi al secondo con cui si gira nuotando.")]
        [Min(0f)] public float VelocitaRotazione = 360f;
        [Tooltip("Sotto questa intensità del comando Nerina non si gira.")]
        [Range(0f, 1f)] public float SogliaMovimento = 0.1f;

        [Header("Respiro (s)")]
        [Min(0.1f)] public float RespiroMassimo = 10f;
        [Tooltip("Fiato che serve per immergersi di nuovo dopo averlo finito.")]
        [Min(0f)] public float RespiroPerImmergersi = 3f;
        [Tooltip("Secondi di fiato recuperati per ogni secondo a galla.")]
        [Min(0f)] public float RecuperoRespiro = 2f;

        [Header("Tuffo")]
        [Tooltip("Distanza orizzontale dal punto di tuffo entro cui si può saltare (m).")]
        [Min(0f)] public float RaggioTuffo = 1.5f;
        [Tooltip("Scarto di quota massimo dal punto di tuffo (m).")]
        [Min(0f)] public float DislivelloTuffo = 0.5f;
        [Tooltip("Scarto massimo tra dove guarda Nerina e la direzione del tuffo (gradi).")]
        [Range(0f, 180f)] public float AngoloTuffo = 60f;
        [Tooltip("Quanto sale sopra la partenza prima di scendere (m).")]
        [Min(0f)] public float AltezzaTuffo = 1f;
    }
}
