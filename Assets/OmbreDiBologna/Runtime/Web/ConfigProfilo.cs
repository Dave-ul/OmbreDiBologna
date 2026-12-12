using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Le regolazioni della prova profilo dell'8.1: quanto si misura, quanto si aspetta il caricamento, quanto gira la telecamera.</summary>
    [CreateAssetMenu(menuName = "Ombre/Config profilo", fileName = "ConfigProfilo")]
    public sealed class ConfigProfilo : ScriptableObject
    {
        [Tooltip("Secondi di misura veri, dopo il caricamento della missione o del menu.")]
        [Min(1f)] public float DurataSecondi = 30f;

        [Tooltip("Secondi da aspettare dopo il caricamento prima del primo fotogramma misurato (assestamento della scena).")]
        [Min(0f)] public float AttesaCaricamento = 3f;

        [Tooltip("Gradi al secondo con cui gira la telecamera durante la prova, come nella misura Web.")]
        [Min(0f)] public float GradiAlSecondo = 20f;

        [Tooltip("Larghezza della RenderTexture in cui la telecamera disegna: in batchmode non c'è una Game view.")]
        [Min(16)] public int LarghezzaRendering = 1280;

        [Tooltip("Altezza della RenderTexture; con -larghezza e -altezza si profila a risoluzione ridotta.")]
        [Min(16)] public int AltezzaRendering = 720;
    }
}
