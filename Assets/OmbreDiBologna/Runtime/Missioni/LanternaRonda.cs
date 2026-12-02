using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Una lanterna di ronda in scena: accesa aiuta la vista delle guardie vicine, come dice <see cref="LanternaDiRonda"/>.
    /// Si spegne a mano da vicino o con un coltello da lontano; spenta non torna accesa da sola col ciclo della notte.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LanternaRonda : MonoBehaviour
    {
        /// <summary>Le lanterne accese in scena, per il coltello in volo.</summary>
        public static readonly List<LanternaRonda> Attive = new();

        [SerializeField] ConfigLanterne config;
        [SerializeField] LuceNotturna notturna;
        [SerializeField] Light luce;
        [SerializeField] Renderer fiamma;

        readonly LanternaDiRonda stato = new();

        public bool Accesa => stato.Accesa;
        public Vector3 Posizione => stato.Posizione;

        public void Imposta(ConfigLanterne config, LuceNotturna notturna)
        {
            this.config = config;
            this.notturna = notturna;
            luce = GetComponentInChildren<Light>(true);
            var fuoco = transform.Find("Fiamma");
            fiamma = fuoco != null ? fuoco.GetComponent<Renderer>() : GetComponentInChildren<Renderer>(true);
            stato.Posizione = fiamma != null ? fiamma.transform.position : transform.position + Vector3.up;
            stato.Accesa = true;
        }

        /// <summary>Spegne la lanterna se ci si arriva; vero solo se era accesa e adesso è spenta.</summary>
        public EsitoSpegnimento Spegni(TipoSpegnimento tipo, Vector3 daDove)
        {
            var esito = stato.Spegni(tipo, daDove, config);
            if (esito != EsitoSpegnimento.Spenta) return esito;
            // Il ciclo giorno-notte riaccenderebbe la luce a ogni fotogramma: si spegne il suo componente.
            if (notturna != null) notturna.enabled = false;
            if (luce != null) luce.enabled = false;
            if (fiamma != null) fiamma.enabled = false;
            return esito;
        }

        void OnEnable()
        {
            if (!Attive.Contains(this)) Attive.Add(this);
            if (stato.Accesa) stato.Posizione = fiamma != null ? fiamma.transform.position : transform.position + Vector3.up;
        }

        void OnDisable() => Attive.Remove(this);
    }
}
