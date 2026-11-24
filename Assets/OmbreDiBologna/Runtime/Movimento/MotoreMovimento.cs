using UnityEngine;

namespace OmbreDiBologna
{
    public enum StatoMovimento { Fermo, Camminata, Corsa, Accovacciata, InAria }

    /// <summary>Comandi di un fotogramma, già convertiti nel piano del mondo.</summary>
    public struct IngressoMovimento
    {
        /// <summary>Direzione orizzontale voluta, lunga al massimo 1.</summary>
        public Vector3 Direzione;
        public bool Corsa;
        public bool AccovacciataPremuta;
        public bool SaltoPremuto;
    }

    /// <summary>Quello che la fisica sa del corpo in questo fotogramma.</summary>
    public struct Contatti
    {
        public bool ATerra;
        /// <summary>Vero se c'è posto per stare in piedi.</summary>
        public bool SpazioSopra;
        /// <summary>Vero se la testa ha urtato qualcosa salendo.</summary>
        public bool ToccaSoffitto;
    }

    /// <summary>Velocità, stato e orientamento di Nerina, senza dipendere da Unity a runtime.</summary>
    public sealed class MotoreMovimento
    {
        readonly ConfigMovimento config;
        Vector3 orizzontale;
        float verticale;
        float tempoDaTerra;
        float memoriaSalto;
        bool staSaltando;

        public MotoreMovimento(ConfigMovimento config)
        {
            this.config = config;
            tempoDaTerra = float.MaxValue;
        }

        public StatoMovimento Stato { get; private set; }
        public Vector3 Velocita => new(orizzontale.x, verticale, orizzontale.z);
        /// <summary>Gradi attorno all'asse verticale: 0 guarda verso +Z, 90 verso +X.</summary>
        public float Imbardata { get; private set; }
        public bool Accovacciata { get; private set; }
        public float AltezzaCorpo => Accovacciata ? config.AltezzaAccovacciata : config.AltezzaInPiedi;

        public Vector3 Aggiorna(in IngressoMovimento ingresso, in Contatti contatti, float dt)
        {
            AggiornaTempi(ingresso, contatti, dt);
            AggiornaAccovacciata(ingresso, contatti);
            AggiornaOrizzontale(ingresso, contatti, dt);
            AggiornaVerticale(contatti, dt);
            AggiornaImbardata(ingresso.Direzione, dt);
            Stato = CalcolaStato(ingresso, contatti);
            return Velocita;
        }

        /// <summary>Riprende il corpo da un altro sistema (l'arrampicata) con questa velocità e orientamento.</summary>
        public void Riprendi(Vector3 velocita, float imbardata)
        {
            orizzontale = new Vector3(velocita.x, 0f, velocita.z);
            verticale = velocita.y;
            staSaltando = verticale > 0f;
            tempoDaTerra = float.MaxValue;
            memoriaSalto = 0f;
            Accovacciata = false;
            Imbardata = imbardata;
        }

        void AggiornaTempi(in IngressoMovimento ingresso, in Contatti contatti, float dt)
        {
            if (contatti.ATerra && verticale <= 0f) staSaltando = false;
            tempoDaTerra = contatti.ATerra && !staSaltando ? 0f : tempoDaTerra + dt;
            memoriaSalto = ingresso.SaltoPremuto ? config.MemoriaSalto : memoriaSalto - dt;
        }

        void AggiornaAccovacciata(in IngressoMovimento ingresso, in Contatti contatti)
        {
            if (Accovacciata && contatti.SpazioSopra && VuoleCorrere(ingresso))
                Accovacciata = false;
            else if (ingresso.AccovacciataPremuta && contatti.ATerra)
                Accovacciata = !Accovacciata || !contatti.SpazioSopra;
        }

        void AggiornaOrizzontale(in IngressoMovimento ingresso, in Contatti contatti, float dt)
        {
            var voluta = Vector3.ClampMagnitude(new Vector3(ingresso.Direzione.x, 0f, ingresso.Direzione.z), 1f);
            var bersaglio = voluta * VelocitaMassima(ingresso);
            var frena = bersaglio.sqrMagnitude < orizzontale.sqrMagnitude;
            var accelerazione = frena ? config.Decelerazione : config.Accelerazione;
            if (!contatti.ATerra) accelerazione *= config.ControlloInAria;
            orizzontale = Vector3.MoveTowards(orizzontale, bersaglio, accelerazione * dt);
        }

        float VelocitaMassima(in IngressoMovimento ingresso)
        {
            if (Accovacciata) return config.VelocitaAccovacciata;
            return ingresso.Corsa ? config.VelocitaCorsa : config.VelocitaCamminata;
        }

        void AggiornaVerticale(in Contatti contatti, float dt)
        {
            if (PuoSaltare(contatti))
            {
                Salta();
                return;
            }
            if (contatti.ToccaSoffitto && verticale > 0f) verticale = 0f;
            if (contatti.ATerra && verticale <= 0f)
                verticale = -config.Aderenza;
            else
                verticale = Mathf.Max(verticale - config.Gravita * dt, -config.VelocitaCadutaMassima);
        }

        bool PuoSaltare(in Contatti contatti) =>
            memoriaSalto > 0f && tempoDaTerra <= config.TolleranzaBordo && (!Accovacciata || contatti.SpazioSopra);

        void Salta()
        {
            verticale = Mathf.Sqrt(2f * config.Gravita * config.AltezzaSalto);
            memoriaSalto = 0f;
            tempoDaTerra = float.MaxValue;
            staSaltando = true;
            Accovacciata = false;
        }

        void AggiornaImbardata(Vector3 direzione, float dt)
        {
            if (!SiMuove(direzione)) return;
            var voluta = Mathf.Atan2(direzione.x, direzione.z) * Mathf.Rad2Deg;
            Imbardata = Mathf.MoveTowardsAngle(Imbardata, voluta, config.VelocitaRotazione * dt);
        }

        StatoMovimento CalcolaStato(in IngressoMovimento ingresso, in Contatti contatti)
        {
            if (!contatti.ATerra || staSaltando) return StatoMovimento.InAria;
            if (Accovacciata) return StatoMovimento.Accovacciata;
            if (!SiMuove(ingresso.Direzione)) return StatoMovimento.Fermo;
            return ingresso.Corsa ? StatoMovimento.Corsa : StatoMovimento.Camminata;
        }

        bool VuoleCorrere(in IngressoMovimento ingresso) => ingresso.Corsa && SiMuove(ingresso.Direzione);

        bool SiMuove(Vector3 direzione) =>
            new Vector2(direzione.x, direzione.z).magnitude >= config.SogliaMovimento;
    }
}
