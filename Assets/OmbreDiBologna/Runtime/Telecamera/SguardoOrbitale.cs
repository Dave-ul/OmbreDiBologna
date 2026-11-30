using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Angoli della telecamera orbitale: imbardata avvolta in ±180°, beccheggio nei limiti.</summary>
    public sealed class SguardoOrbitale
    {
        const float GiroCompleto = 360f;
        const float MezzoGiro = 180f;

        readonly ConfigTelecamera config;

        public SguardoOrbitale(ConfigTelecamera config)
        {
            this.config = config;
            Beccheggio = config.BeccheggioIniziale;
        }

        public float Imbardata { get; private set; }
        /// <summary>Gradi sopra l'orizzonte da cui la telecamera guarda Lucio.</summary>
        public float Beccheggio { get; private set; }

        /// <summary>Moltiplicatore della sensibilità scelto nelle opzioni: la config non si tocca.</summary>
        public float Sensibilita { get; private set; } = 1f;

        /// <summary>Imposta il moltiplicatore delle opzioni; zero o negativo non gira più lo sguardo.</summary>
        public void ImpostaSensibilita(float moltiplicatore) => Sensibilita = Mathf.Max(0f, moltiplicatore);

        /// <summary>Gira la telecamera all'imbardata data, senza toccare il beccheggio.</summary>
        public void Orienta(float imbardata) => Imbardata = Avvolgi(imbardata);

        /// <summary>Gira la telecamera all'imbardata e al beccheggio dati (per le prove senza mouse).</summary>
        public void Orienta(float imbardata, float beccheggio)
        {
            Imbardata = Avvolgi(imbardata);
            Beccheggio = Mathf.Clamp(beccheggio, config.BeccheggioMinimo, config.BeccheggioMassimo);
        }

        /// <param name="mouse">Pixel percorsi dal mouse in questo fotogramma.</param>
        /// <param name="stick">Inclinazione dello stick destro, da -1 a 1.</param>
        public void Ruota(Vector2 mouse, Vector2 stick, float dt)
        {
            var delta = mouse * (config.SensibilitaMouse * Sensibilita) +
                        Vector2.Scale(stick, config.VelocitaStick) * (Sensibilita * dt);
            var verso = config.InvertiVerticale ? 1f : -1f;
            Imbardata = Avvolgi(Imbardata + delta.x);
            Beccheggio = Mathf.Clamp(Beccheggio + delta.y * verso, config.BeccheggioMinimo, config.BeccheggioMassimo);
        }

        /// <summary>Gradi riportati tra -180 e 180.</summary>
        public static float Avvolgi(float gradi) => Mathf.Repeat(gradi + MezzoGiro, GiroCompleto) - MezzoGiro;
    }
}
