using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Come si spegne una lanterna di ronda: a mano, da vicino, o troncando la corda con il coltello.</summary>
    public enum TipoSpegnimento
    {
        AMano,
        Coltello,
    }

    /// <summary>Cosa è successo provando a spegnere una lanterna di ronda.</summary>
    public enum EsitoSpegnimento
    {
        /// <summary>Spenta adesso.</summary>
        Spenta,
        /// <summary>Era già spenta.</summary>
        GiaSpenta,
        /// <summary>Da lì non si arriva.</summary>
        TroppoLontano,
    }

    /// <summary>
    /// Una lanterna di ronda: accesa pesa sulla vista delle guardie vicine (più vicino è agli occhi, più fa vedere),
    /// spenta non cambia niente. Si spegne a mano solo da vicino, con il coltello anche da lontano; oltre la portata no.
    /// </summary>
    public sealed class LanternaDiRonda
    {
        /// <summary>Centro della fiamma, in metri di scena (x, y, z).</summary>
        public Vector3 Posizione;
        public bool Accesa = true;

        /// <summary>Da 0 a 1: quanto la lanterna accesa aiuta gli occhi a quella distanza.</summary>
        public float Luce(Vector3 occhi, ConfigLanterne config)
        {
            if (!Accesa || config == null) return 0f;
            var distanza = Vector3.Distance(occhi, Posizione);
            if (distanza >= config.RaggioLuce) return 0f;
            return Mathf.Clamp01(1f - distanza / config.RaggioLuce);
        }

        /// <summary>La visibilità della guardia con la lanterna accesa: cresce fino a 1, spenta resta quella di prima.</summary>
        public float VisibilitaAllaLuce(float visibilita, Vector3 occhi, ConfigLanterne config) =>
            Mathf.Clamp01(visibilita + config.PesoLuce * Luce(occhi, config));

        /// <summary>Spegne la lanterna se ci si arriva; non cambia niente se è già spenta o troppo lontana.</summary>
        public EsitoSpegnimento Spegni(TipoSpegnimento tipo, Vector3 daDove, ConfigLanterne config)
        {
            if (!Accesa) return EsitoSpegnimento.GiaSpenta;
            if (config == null) return EsitoSpegnimento.TroppoLontano;
            // A mano conta la distanza in pianta: la lanterna sta sopra la testa, dove si arriva lo stesso.
            var portata = tipo == TipoSpegnimento.AMano ? config.DistanzaAMano : config.PortataColtello;
            var distanza = tipo == TipoSpegnimento.AMano
                ? Vector2.Distance(new Vector2(daDove.x, daDove.z), new Vector2(Posizione.x, Posizione.z))
                : Vector3.Distance(daDove, Posizione);
            if (distanza > portata) return EsitoSpegnimento.TroppoLontano;
            Accesa = false;
            return EsitoSpegnimento.Spenta;
        }
    }
}
