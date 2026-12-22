using UnityEngine;

namespace OmbreDiBologna
{
    public enum StatoParkour { Libera, Volteggio, Salita }

    /// <summary>
    /// Volteggi e salite sugli ostacoli bassi: tragitti a durata fissa durante i quali il corpo segue la
    /// macchina e non la fisica. All'arrivo il corpo riparte con <see cref="VelocitaUscita"/>.
    /// </summary>
    public sealed class MacchinaParkour
    {
        readonly ConfigParkour config;
        Tragitto tragitto;
        float tempo;

        public MacchinaParkour(ConfigParkour config) => this.config = config;

        public StatoParkour Stato { get; private set; }
        public bool Attiva => Stato != StatoParkour.Libera;
        /// <summary>Piedi di Lucio mentre la macchina è attiva.</summary>
        public Vector3 PosizioneCorpo { get; private set; }
        /// <summary>Gradi attorno all'asse verticale: 0 guarda verso +Z.</summary>
        public float Imbardata { get; private set; }
        /// <summary>Vero nel solo fotogramma in cui il corpo torna alla fisica.</summary>
        public bool AppenaFinita { get; private set; }
        public Vector3 VelocitaUscita { get; private set; }
        /// <summary>Avanzo del tragitto in corso da 0 a 1; zero quando la macchina è libera.</summary>
        public float Progresso
        {
            get
            {
                if (!Attiva) return 0f;
                if (tragitto.Durata <= 0f) return 1f;
                return Mathf.Clamp01(tempo / tragitto.Durata);
            }
        }

        /// <summary>Parte verso <paramref name="arrivo"/> passando sopra <paramref name="quotaCima"/>; falso se è già in moto o non c'è ostacolo.</summary>
        public bool Inizia(TipoOstacolo tipo, Vector3 piedi, Vector3 arrivo, float quotaCima, Vector3 avanti, float velocita)
        {
            if (Attiva || tipo == TipoOstacolo.Nessuno) return false;
            var dritto = Vector3.ProjectOnPlane(avanti, Vector3.up).normalized;
            Imbardata = Mathf.Atan2(dritto.x, dritto.z) * Mathf.Rad2Deg;
            tempo = 0f;
            PosizioneCorpo = piedi;
            Stato = tipo == TipoOstacolo.Volteggio ? StatoParkour.Volteggio : StatoParkour.Salita;
            if (Stato == StatoParkour.Volteggio)
            {
                tragitto = Scavalco(piedi, arrivo, quotaCima + config.SollevamentoVolteggio, config.DurataVolteggio);
                VelocitaUscita = dritto * velocita;
            }
            else
            {
                tragitto = Tragitto.Scavalco(piedi, arrivo, config.SollevamentoSalita, config.DurataSalita);
                VelocitaUscita = dritto * (velocita * config.FattoreUscitaSalita);
            }
            return true;
        }

        public void Aggiorna(float dt)
        {
            AppenaFinita = false;
            if (!Attiva) return;
            tempo += dt;
            PosizioneCorpo = tragitto.Punto(tempo);
            if (!tragitto.Finito(tempo)) return;
            Stato = StatoParkour.Libera;
            AppenaFinita = true;
        }

        /// <summary>Arco che a metà tempo passa alla quota <paramref name="colmo"/>.</summary>
        static Tragitto Scavalco(Vector3 da, Vector3 a, float colmo, float durata)
        {
            var medio = (da + a) * 0.5f;
            // Una Bézier quadratica a t = 0,5 vale (da + 2c + a) / 4.
            var controllo = new Vector3(medio.x, 2f * colmo - medio.y, medio.z);
            return new Tragitto(da, controllo, a, durata);
        }
    }
}
