using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Come finisce un colpo di Lucio nel duello con Ferracane.</summary>
    public enum EsitoDuello { Parato, Colpito, Abbattuto, Rifiutato }

    /// <summary>
    /// Il duello di Ferracane, senza scena. Il capitano è sempre in guardia: para i colpi semplici di Lucio da qualunque lato
    /// e non si abbatte con un attacco silenzioso. Si apre solo quando Lucio gli para un colpo (sbilanciato) e resta aperto per
    /// <see cref="ConfigRitorno.AperturaDuellante"/> secondi: ogni contrattacco che va a segno conta, e ne servono
    /// <see cref="ConfigRitorno.ContrattacchiPerVincerlo"/> per abbatterlo.
    /// </summary>
    public sealed class RegoleDuello
    {
        readonly ConfigRitorno config;
        float tempoApertura;

        public RegoleDuello(ConfigRitorno config) =>
            this.config = config != null ? config : throw new ArgumentNullException(nameof(config));

        public float SaluteMassima => config.SaluteDuellante;
        public int Contrattacchi { get; private set; }
        /// <summary>Ferracane è scoperto dopo la parata di Lucio e per poco.</summary>
        public bool Sbilancato { get; private set; }
        public bool Aperto => Sbilancato && !Abbattuto;
        public bool Abbattuto => Contrattacchi >= config.ContrattacchiPerVincerlo;

        /// <summary>Lucio ha parato un colpo del capitano: lui si sbilancia e resta aperto.</summary>
        public void ParataDiLucio()
        {
            if (Abbattuto) return;
            Sbilancato = true;
            tempoApertura = 0f;
        }

        /// <summary>L'apertura dura poco: passato il tempo, Ferracane torna in guardia.</summary>
        public void Aggiorna(float dt)
        {
            if (!Sbilancato) return;
            tempoApertura += Mathf.Max(0f, dt);
            if (tempoApertura >= config.AperturaDuellante) Sbilancato = false;
        }

        /// <summary>
        /// Un colpo di Lucio: fuori dall'apertura è sempre parato, anche di lato; dentro l'apertura è un contrattacco che va a
        /// segno. Abbattuto non si colpisce più.
        /// </summary>
        public EsitoDuello ColpoDiLucio()
        {
            if (Abbattuto) return EsitoDuello.Rifiutato;
            if (!Aperto) return EsitoDuello.Parato;
            Sbilancato = false;
            Contrattacchi++;
            return Abbattuto ? EsitoDuello.Abbattuto : EsitoDuello.Colpito;
        }

        /// <summary>Ferracane non si lascia cogliere alle spalle: l'attacco silenzioso non vale e non tocca il duello.</summary>
        public EsitoDuello AttaccoFurtivo() => EsitoDuello.Rifiutato;
    }
}
