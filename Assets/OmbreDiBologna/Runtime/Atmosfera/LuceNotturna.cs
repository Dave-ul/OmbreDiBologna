using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Un lume o una fiaccola: la luce puntiforme e la fiamma si accendono con il buio (<see cref="Accendi"/>, chiamato da
    /// <see cref="CicloGiornoNotte"/>) e tremano ognuna a modo suo.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LuceNotturna : MonoBehaviour
    {
        [SerializeField] Light luce;
        [SerializeField] Renderer fiamma;
        [SerializeField, Min(0f)] float intensita = 1f;
        [SerializeField, Range(0f, 1f)] float tremolio = 0.1f;

        float accensione = -1f;
        float seme;

        public float Accensione => Mathf.Max(0f, accensione);

        public void Imposta(Light nuovaLuce, Renderer nuovaFiamma, float nuovaIntensita, float nuovoTremolio)
        {
            luce = nuovaLuce;
            fiamma = nuovaFiamma;
            intensita = nuovaIntensita;
            tremolio = nuovoTremolio;
        }

        /// <summary>0 spenta, 1 accesa del tutto.</summary>
        public void Accendi(float quanto)
        {
            quanto = Mathf.Clamp01(quanto);
            if (Mathf.Approximately(quanto, accensione)) return;
            var accesa = quanto > 0f;
            if (accesa != accensione > 0f || accensione < 0f)
            {
                if (luce != null) luce.enabled = accesa;
                if (fiamma != null) fiamma.enabled = accesa;
            }
            accensione = quanto;
            Aggiorna(0f);
        }

        void Awake() => seme = transform.position.x * 0.37f + transform.position.z * 0.71f;

        void Update()
        {
            if (accensione > 0f) Aggiorna(Time.time);
        }

        void Aggiorna(float tempo)
        {
            if (luce != null) luce.intensity = intensita * Accensione * Tremolio.Fattore(tempo, seme, tremolio);
        }
    }
}
