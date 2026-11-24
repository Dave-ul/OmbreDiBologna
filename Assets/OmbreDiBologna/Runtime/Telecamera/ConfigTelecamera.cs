using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Costanti della telecamera orbitale in terza persona.</summary>
    [CreateAssetMenu(menuName = "Ombre/Config telecamera", fileName = "ConfigTelecamera")]
    public sealed class ConfigTelecamera : ScriptableObject
    {
        [Header("Sensibilità")]
        [Tooltip("Gradi per pixel di movimento del mouse.")]
        [Min(0f)] public float SensibilitaMouse = 0.12f;
        [Tooltip("Gradi al secondo con lo stick tutto inclinato (x orizzontale, y verticale).")]
        public Vector2 VelocitaStick = new(180f, 110f);
        public bool InvertiVerticale;

        [Header("Beccheggio (gradi, positivo = guarda dall'alto)")]
        public float BeccheggioMinimo = -35f;
        public float BeccheggioMassimo = 70f;
        public float BeccheggioIniziale = 15f;

        [Header("Distanza (m)")]
        [Min(0f)] public float Distanza = 4.2f;
        [Min(0f)] public float DistanzaMinima = 0.4f;
        [Tooltip("Raggio della sfera usata per non far entrare la telecamera nei muri.")]
        [Min(0f)] public float RaggioCollisione = 0.25f;

        [Header("Mira")]
        [Tooltip("Distanza del punto seguito sotto la cima della testa (m).")]
        [Min(0f)] public float AbbassamentoMira = 0.25f;
        [Tooltip("Posizione di Nerina sullo schermo: 0 al centro, ±0.5 ai bordi.")]
        public Vector2 PosizioneSulloSchermo = new(0f, 0.05f);

        [Header("Smorzamenti (s)")]
        [Min(0f)] public float SmorzamentoInseguimento = 0.1f;
        [Tooltip("Quanto in fretta la telecamera si avvicina quando un muro copre Nerina.")]
        [Min(0f)] public float SmorzamentoVersoOstacolo = 0f;
        [Tooltip("Quanto in fretta torna alla distanza normale quando il muro non c'è più.")]
        [Min(0f)] public float SmorzamentoRitorno = 0.35f;

        [Header("Obiettivo")]
        [Min(1f)] public float CampoVisivo = 55f;
        [Min(0.01f)] public float PianoVicino = 0.1f;
        [Min(1f)] public float PianoLontano = 600f;
    }
}
