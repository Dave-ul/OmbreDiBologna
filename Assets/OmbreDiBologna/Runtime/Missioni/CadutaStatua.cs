using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Dove si trova la statua di Giulio II mentre viene tirata giù.</summary>
    public enum FaseCadutaStatua { Ferma, Oscillazione, Caduta, ATerra }

    /// <summary>Quello che succede in questo fotogramma, oltre alla posa.</summary>
    public enum EventoCadutaStatua { Nessuno, InizioCaduta, Impatto }

    /// <summary>
    /// La caduta della statua di Giulio II, senza scena: dal via oscilla attorno alla verticale per
    /// <see cref="ConfigRitorno.OscillazioneStatua"/> secondi, poi si stacca dalla facciata e scende ruotando fino al punto a
    /// terra previsto, in <see cref="ConfigRitorno.CadutaStatua"/> secondi. L'impatto (rumore e polvere) è un evento che
    /// arriva una volta sola.
    /// </summary>
    public sealed class CadutaStatua
    {
        readonly ConfigRitorno config;
        readonly Vector3 inizio;
        readonly Vector3 terra;

        float tempo;
        float progresso;

        /// <param name="baseSullaFacciata">Dove la statua poggia sulla facciata.</param>
        /// <param name="altezzaStatua">Quanto è alta la statua sopra la base (m).</param>
        /// <param name="puntoATerra">Il punto della piazza dove arriva la cima (m).</param>
        public CadutaStatua(ConfigRitorno config, Vector3 baseSullaFacciata, float altezzaStatua, Vector3 puntoATerra)
        {
            this.config = config != null ? config : throw new ArgumentNullException(nameof(config));
            if (altezzaStatua <= 0f)
                throw new ArgumentOutOfRangeException(nameof(altezzaStatua), "la statua deve stare sopra la facciata");
            inizio = baseSullaFacciata + Vector3.up * altezzaStatua;
            terra = puntoATerra;
        }

        public FaseCadutaStatua Fase { get; private set; }
        /// <summary>Gradi dalla verticale: zero in piedi, 90 a terra.</summary>
        public float Angolo { get; private set; }
        /// <summary>La punta della statua: in piedi è la cima, a terra è il punto d'arrivo.</summary>
        public Vector3 Cima => Vector3.Lerp(inizio, terra, Curva(progresso));
        public bool ATerra => Fase == FaseCadutaStatua.ATerra;

        /// <summary>Il via: comincia a oscillare. Da sola non parte.</summary>
        public void Avvia()
        {
            if (Fase != FaseCadutaStatua.Ferma) return;
            Fase = FaseCadutaStatua.Oscillazione;
            tempo = 0f;
            progresso = 0f;
            Angolo = 0f;
        }

        /// <summary>Avanza la posa e dice l'evento di questo fotogramma (una volta sola per evento).</summary>
        public EventoCadutaStatua Aggiorna(float dt)
        {
            var passo = Mathf.Max(0f, dt);
            switch (Fase)
            {
                case FaseCadutaStatua.Oscillazione:
                    tempo += passo;
                    if (tempo >= config.OscillazioneStatua)
                    {
                        Fase = FaseCadutaStatua.Caduta;
                        tempo = 0f;
                        progresso = 0f;
                        Angolo = 0f;
                        return EventoCadutaStatua.InizioCaduta;
                    }
                    Angolo = config.AmpiezzaOscillazione * Mathf.Sin(Mathf.PI * tempo / config.OscillazioneStatua);
                    return EventoCadutaStatua.Nessuno;

                case FaseCadutaStatua.Caduta:
                    tempo += passo;
                    progresso = Mathf.Clamp01(tempo / config.CadutaStatua);
                    // La caduta accelera: all'inizio si muove poco, alla fine tutto insieme.
                    Angolo = 90f * Curva(progresso);
                    if (progresso < 1f) return EventoCadutaStatua.Nessuno;
                    Fase = FaseCadutaStatua.ATerra;
                    Angolo = 90f;
                    return EventoCadutaStatua.Impatto;

                default:
                    return EventoCadutaStatua.Nessuno;
            }
        }

        static float Curva(float progresso) => progresso * progresso;
    }
}
