using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Posa del passo in gradi e metri: <see cref="Gambe"/> e <see cref="Braccia"/> sono la gamba e il braccio sinistri (avanti
    /// positivo), quelli destri vanno al contrario; <see cref="Sobbalzo"/> è quanto sale il corpo.
    /// </summary>
    public struct PosaAndatura
    {
        public float Braccia;
        public float Gambe;
        public float Sobbalzo;
    }

    /// <summary>
    /// Animazione semplice del passo: la fase avanza con la strada fatta, mezzo giro per <see cref="ConfigFolla.LunghezzaPasso"/>; le
    /// gambe oscillano col seno della fase, le braccia al contrario, il corpo sale due volte per giro, quando le gambe si incrociano.
    /// L'ampiezza segue la velocità fino a <see cref="ConfigFolla.VelocitaPiena"/>; da fermi braccia e gambe tornano giù.
    /// </summary>
    public sealed class Andatura
    {
        /// <summary>Un giro di fase sono due passi.</summary>
        const float PassiPerGiro = 2f;
        const float DuePi = Mathf.PI * 2f;

        readonly ConfigFolla config;
        float intensita;

        public Andatura(ConfigFolla config, float fase = 0f)
        {
            this.config = config;
            Fase = Mathf.Repeat(fase, 1f);
        }

        /// <summary>Fase del ciclo in giri, da 0 a 1.</summary>
        public float Fase { get; private set; }

        public PosaAndatura Aggiorna(float velocita, float dt)
        {
            var voluta = Mathf.Clamp01(velocita / config.VelocitaPiena);
            intensita = Mathf.MoveTowards(intensita, voluta, config.RitornoRiposo * dt);
            Fase = Mathf.Repeat(Fase + velocita * dt / (config.LunghezzaPasso * PassiPerGiro), 1f);
            var seno = Mathf.Sin(Fase * DuePi);
            var coseno = Mathf.Cos(Fase * DuePi);
            return new PosaAndatura
            {
                Gambe = config.AmpiezzaGambe * intensita * seno,
                Braccia = -config.AmpiezzaBraccia * intensita * seno,
                Sobbalzo = config.Sobbalzo * intensita * coseno * coseno,
            };
        }
    }
}
