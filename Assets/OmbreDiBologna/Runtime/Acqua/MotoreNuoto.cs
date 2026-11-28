using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Comandi di un fotogramma in acqua, già nel piano del mondo.</summary>
    public struct IngressoNuoto
    {
        public Vector3 Direzione;
        public bool Veloce;
        /// <summary>Premuto in questo fotogramma: si immerge o riemerge.</summary>
        public bool ImmersionePremuta;
    }

    /// <summary>
    /// Nuoto di Lucio senza dipendere da Unity a runtime: l'acqua frena l'ingresso e lo porta a galla o, immerso,
    /// sotto la superficie finché ha fiato. Immerso o nel colore delle vasche è nascosto.
    /// </summary>
    public sealed class MotoreNuoto
    {
        readonly ConfigAcqua config;
        Vector3 orizzontale;
        float verticale;
        bool acquaNasconde;

        public MotoreNuoto(ConfigAcqua config)
        {
            this.config = config;
            Respiro = config.RespiroMassimo;
        }

        public bool Attivo { get; private set; }
        public bool Immersa { get; private set; }
        /// <summary>Il colore della vasca lo copre anche a galla.</summary>
        public bool AcquaCopre => Attivo && acquaNasconde;
        public bool Nascosta => RegoleOccultamento.NascostoInAcqua(Attivo, Immersa, acquaNasconde);
        /// <summary>Secondi di fiato rimasti.</summary>
        public float Respiro { get; private set; }
        public Vector3 Velocita => new(orizzontale.x, verticale, orizzontale.z);
        /// <summary>Gradi attorno all'asse verticale: 0 guarda verso +Z.</summary>
        public float Imbardata { get; private set; }

        public void Entra(Vector3 velocita, float imbardata)
        {
            Attivo = true;
            Immersa = false;
            acquaNasconde = false;
            orizzontale = new Vector3(velocita.x, 0f, velocita.z);
            verticale = velocita.y;
            Imbardata = imbardata;
            Respiro = config.RespiroMassimo;
        }

        public void Esci()
        {
            Attivo = false;
            Immersa = false;
        }

        /// <param name="profondita">Piedi sotto la superficie (m).</param>
        /// <param name="nasconde">Vero se l'acqua copre Lucio anche a galla.</param>
        public Vector3 Aggiorna(in IngressoNuoto ingresso, float profondita, bool nasconde, float dt)
        {
            acquaNasconde = nasconde;
            AggiornaImmersione(ingresso.ImmersionePremuta, dt);
            AggiornaOrizzontale(ingresso, dt);
            AggiornaVerticale(profondita, dt);
            AggiornaImbardata(ingresso.Direzione, dt);
            return Velocita;
        }

        void AggiornaImmersione(bool premuta, float dt)
        {
            if (premuta) Immersa = !Immersa && Respiro >= config.RespiroPerImmergersi;
            if (Immersa)
            {
                Respiro = Mathf.Max(0f, Respiro - dt);
                if (Respiro <= 0f) Immersa = false;
            }
            else
                Respiro = Mathf.Min(config.RespiroMassimo, Respiro + config.RecuperoRespiro * dt);
        }

        void AggiornaOrizzontale(in IngressoNuoto ingresso, float dt)
        {
            var voluta = Vector3.ClampMagnitude(new Vector3(ingresso.Direzione.x, 0f, ingresso.Direzione.z), 1f);
            var bersaglio = voluta * VelocitaMassima(ingresso.Veloce);
            orizzontale = Vector3.MoveTowards(orizzontale, bersaglio, config.AccelerazioneNuoto * dt);
        }

        float VelocitaMassima(bool veloce)
        {
            if (Immersa) return config.VelocitaImmersa;
            return veloce ? config.VelocitaNuotoVeloce : config.VelocitaNuoto;
        }

        /// <summary>Verso la profondità voluta con velocità proporzionale allo scarto; l'acqua frena gli scatti.</summary>
        void AggiornaVerticale(float profondita, float dt)
        {
            var voluta = Immersa ? config.ProfonditaImmersione : config.ProfonditaGalleggiamento;
            var limite = config.VelocitaVerticale;
            var bersaglio = Mathf.Clamp((profondita - voluta) * config.RitornoProfondita, -limite, limite);
            verticale = Mathf.MoveTowards(verticale, bersaglio, config.FrenataIngresso * dt);
        }

        void AggiornaImbardata(Vector3 direzione, float dt)
        {
            if (new Vector2(direzione.x, direzione.z).magnitude < config.SogliaMovimento) return;
            var voluta = Mathf.Atan2(direzione.x, direzione.z) * Mathf.Rad2Deg;
            Imbardata = Mathf.MoveTowardsAngle(Imbardata, voluta, config.VelocitaRotazione * dt);
        }
    }
}
