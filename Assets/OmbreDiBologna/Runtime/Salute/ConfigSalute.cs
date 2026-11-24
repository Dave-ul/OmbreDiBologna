using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Salute di Nerina e soglie dei danni da caduta.</summary>
    [CreateAssetMenu(menuName = "Ombre/Config salute", fileName = "ConfigSalute")]
    public sealed class ConfigSalute : ScriptableObject
    {
        [Min(1f)] public float SaluteMassima = 100f;

        [Header("Cadute (m, dall'apice all'atterraggio)")]
        [Tooltip("Fino a questa altezza la caduta non fa male.")]
        [Min(0f)] public float AltezzaSenzaDanni = 4.5f;
        [Tooltip("Da questa altezza in su la caduta toglie tutta la salute; in mezzo il danno cresce in linea.")]
        [Min(0f)] public float AltezzaMortale = 14f;
    }
}
