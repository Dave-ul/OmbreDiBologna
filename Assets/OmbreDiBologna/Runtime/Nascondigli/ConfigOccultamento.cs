using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Costanti dell'occultamento di Lucio: quanta gente serve per confondersi, a che distanza e a che passo; aspetto da nascosto.</summary>
    [CreateAssetMenu(menuName = "Ombre/Config occultamento", fileName = "ConfigOccultamento")]
    public sealed class ConfigOccultamento : ScriptableObject
    {
        [Header("Folla")]
        [Tooltip("Popolani vicini che servono per confondersi nel gruppo.")]
        [Min(1)] public int MinimoGruppo = 3;
        [Tooltip("Distanza in pianta entro cui un popolano conta come vicino (m).")]
        [Min(0f)] public float RaggioGruppo = 2.5f;
        [Tooltip("Scarto di quota massimo: chi sta sul tetto del portico non è nella folla di sotto (m).")]
        [Min(0f)] public float DislivelloGruppo = 1f;
        [Tooltip("Oltre questa velocità Lucio non si confonde (m/s): la camminata normale, 2,2 m/s, è troppo svelta.")]
        [Min(0f)] public float VelocitaMassimaConfuso = 1.6f;
        [Tooltip("Tra i popolani Lucio cammina al loro passo, ma almeno a questo (m/s), anche quando il gruppo è fermo.")]
        [Min(0f)] public float PassoMinimoInFolla = 0.8f;

        [Header("Aspetto di Lucio nascosto")]
        [Tooltip("Colore verso cui si scurisce la figura mentre è nascosto.")]
        public Color ColoreNascosto = new(0.1f, 0.11f, 0.14f);
        [Range(0f, 1f)] public float IntensitaNascosto = 0.55f;
    }
}
