using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Nomi dei quartieri e spicchio a cui appartiene un punto, guardato dal centro della città (Piazza Maggiore).
    /// Gli spicchi seguono le strade di confine verso le porte (Galliera, San Vitale, Castiglione, Sant'Isaia):
    /// i confini veri corrono lungo le strade del centro, qui sono rette dal centro alle porte.
    /// </summary>
    public static class Quartieri
    {
        const float GiroCompleto = 360f;
        const string PrefissoScena = "Quartiere_";

        static readonly Quartiere[] tutti = (Quartiere[])Enum.GetValues(typeof(Quartiere));

        public static IReadOnlyList<Quartiere> Tutti => tutti;

        public static string Nome(Quartiere quartiere) => quartiere switch
        {
            Quartiere.PortaStiera => "Porta Stiera",
            Quartiere.PortaPiera => "Porta Piera",
            Quartiere.PortaRavennate => "Porta Ravennate",
            Quartiere.PortaProcola => "Porta Procola",
            _ => throw new ArgumentOutOfRangeException(nameof(quartiere), quartiere, null),
        };

        /// <summary>Nome del file della scena del quartiere, senza cartella né estensione.</summary>
        public static string NomeScena(Quartiere quartiere) => PrefissoScena + quartiere;

        /// <summary>Gradi da nord (+Z) in senso orario verso est (+X), tra 0 e 360; la quota non conta.</summary>
        public static float Azimut(Vector3 dalCentro)
        {
            var gradi = Mathf.Atan2(dalCentro.x, dalCentro.z) * Mathf.Rad2Deg;
            return gradi < 0f ? gradi + GiroCompleto : gradi;
        }

        /// <summary>Un punto sul confine va al quartiere che comincia lì, girando in senso orario.</summary>
        public static Quartiere Di(Vector3 punto, Vector3 centro, ConfigQuartieri config)
        {
            var azimut = Azimut(punto - centro);
            if (azimut >= config.AzimutGalliera && azimut < config.AzimutSanVitale) return Quartiere.PortaPiera;
            if (azimut >= config.AzimutSanVitale && azimut < config.AzimutCastiglione) return Quartiere.PortaRavennate;
            if (azimut >= config.AzimutCastiglione && azimut < config.AzimutSantIsaia) return Quartiere.PortaProcola;
            return Quartiere.PortaStiera;
        }
    }
}
