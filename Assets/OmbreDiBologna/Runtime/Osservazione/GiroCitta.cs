using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il giro della città dalla cima: la telecamera si allontana e sale, fa un giro intero attorno a Lucio, poi torna com'era.
    /// L'imbardata accelera e rallenta (smoothstep), distanza e beccheggio salgono e scendono nel tempo di allontanamento.
    /// </summary>
    public sealed class GiroCitta
    {
        const float GiroCompleto = 360f;

        readonly ConfigOsservazione config;
        readonly float imbardataIniziale;
        readonly float beccheggioIniziale;
        readonly float distanzaIniziale;
        float tempo;

        public GiroCitta(ConfigOsservazione config, float imbardata, float beccheggio, float distanza)
        {
            this.config = config;
            imbardataIniziale = imbardata;
            beccheggioIniziale = beccheggio;
            distanzaIniziale = distanza;
            Calcola();
        }

        public float Imbardata { get; private set; }
        public float Beccheggio { get; private set; }
        public float Distanza { get; private set; }
        public bool Finito => tempo >= config.DurataGiro;

        public void Aggiorna(float dt)
        {
            tempo = Mathf.Min(tempo + dt, config.DurataGiro);
            Calcola();
        }

        void Calcola()
        {
            var durata = config.DurataGiro;
            Imbardata = SguardoOrbitale.Avvolgi(imbardataIniziale + GiroCompleto * Mathf.SmoothStep(0f, 1f, tempo / durata));
            var lontano = Allontanamento(durata);
            Distanza = Mathf.Lerp(distanzaIniziale, config.DistanzaGiro, lontano);
            Beccheggio = Mathf.Lerp(beccheggioIniziale, config.BeccheggioGiro, lontano);
        }

        /// <summary>Da 0 a 1 all'inizio, 1 nel mezzo, di nuovo 0 alla fine.</summary>
        float Allontanamento(float durata)
        {
            var rampa = Mathf.Min(config.TempoAllontanamento, durata * 0.5f);
            if (rampa <= 0f) return tempo < durata ? 1f : 0f;
            var salita = Mathf.SmoothStep(0f, 1f, tempo / rampa);
            var discesa = Mathf.SmoothStep(0f, 1f, (durata - tempo) / rampa);
            return Mathf.Min(salita, discesa);
        }
    }
}
