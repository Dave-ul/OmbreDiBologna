using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Limiti e valori predefiniti delle opzioni: sensibilità della telecamera (moltiplicatore), volume, sottotitoli e
    /// dimensione dei testi dell'interfaccia (scala).
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config opzioni", fileName = "ConfigOpzioni")]
    public sealed class ConfigOpzioni : ScriptableObject
    {
        [Header("Sensibilità (moltiplicatore di ConfigTelecamera)")]
        [Min(0f)] public float SensibilitaMinima = 0.2f;
        [Min(0f)] public float SensibilitaMassima = 3f;
        [Min(0f)] public float SensibilitaPredefinita = 1f;

        [Header("Volume (0 spento, 1 tutto)")]
        [Range(0f, 1f)] public float VolumeMinimo = 0f;
        [Range(0f, 1f)] public float VolumeMassimo = 1f;
        [Range(0f, 1f)] public float VolumePredefinito = 0.8f;

        [Header("Sottotitoli")]
        public bool SottotitoliPredefiniti = true;

        [Header("Dimensione dei testi (scala dell'interfaccia)")]
        [Min(0.1f)] public float DimensioneTestiMinima = 0.8f;
        [Min(0.2f)] public float DimensioneTestiMassima = 1.6f;
        [Min(0.1f)] public float DimensioneTestiPredefinita = 1f;
    }
}
