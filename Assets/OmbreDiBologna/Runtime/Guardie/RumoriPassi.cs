using System;

namespace OmbreDiBologna
{
    /// <summary>
    /// Rumori del movimento di Lucio: in corsa a terra un passo ogni <see cref="ConfigGuardie.IntervalloPassiCorsa"/>, e
    /// l'atterraggio dopo un volo abbastanza lungo. Camminare, stare accovacciati, arrampicarsi e nuotare non fanno rumore.
    /// </summary>
    public sealed class RumoriPassi
    {
        readonly ConfigGuardie config;
        float prossimoPasso;
        float volo;

        public RumoriPassi(ConfigGuardie config) => this.config = config;

        /// <param name="inVolo">In salto o in caduta: né a terra, né appeso, né in acqua.</param>
        /// <returns>Il raggio del rumore fatto in questo fotogramma, 0 se nessuno.</returns>
        public float Aggiorna(StatoMovimento stato, bool aTerra, bool inVolo, float dt)
        {
            var atterraggio = Atterraggio(aTerra, inVolo, dt);
            var passo = Passo(stato == StatoMovimento.Corsa && aTerra, dt);
            return Math.Max(atterraggio, passo);
        }

        float Atterraggio(bool aTerra, bool inVolo, float dt)
        {
            if (inVolo)
            {
                volo += dt;
                return 0f;
            }
            var durata = volo;
            volo = 0f;
            return aTerra && durata >= config.VoloMinimo ? config.RaggioAtterraggio : 0f;
        }

        float Passo(bool inCorsa, float dt)
        {
            if (!inCorsa)
            {
                prossimoPasso = 0f;
                return 0f;
            }
            prossimoPasso -= dt;
            if (prossimoPasso > 0f) return 0f;
            prossimoPasso += config.IntervalloPassiCorsa;
            return config.RaggioCorsa;
        }
    }
}
