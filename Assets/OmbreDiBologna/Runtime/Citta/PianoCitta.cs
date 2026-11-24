using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Griglia 3x3 centrata sull'origine: la piazza nella cella di mezzo, gli otto isolati attorno.</summary>
    public sealed class PianoCitta
    {
        const int CellePerLato = 3;
        const int CellaDiMezzo = 1;

        readonly List<Rettangolo> isolati = new();

        public PianoCitta(ConfigCitta config)
        {
            var lati = new[] { config.LatoIsolato, config.LatoPiazza, config.LatoIsolato };
            var distanza = (config.LatoIsolato + config.LatoPiazza) * 0.5f + config.LarghezzaStrada;
            var centri = new[] { -distanza, 0f, distanza };
            for (var z = CellePerLato - 1; z >= 0; z--)
            for (var x = 0; x < CellePerLato; x++)
            {
                var cella = Rettangolo.DaCentro(new Vector2(centri[x], centri[z]), new Vector2(lati[x], lati[z]));
                if (x == CellaDiMezzo && z == CellaDiMezzo) Piazza = cella;
                else isolati.Add(cella);
            }
            var lato = config.LatoIsolato * 2f + config.LatoPiazza + config.LarghezzaStrada * 4f;
            Estensione = Rettangolo.DaCentro(Vector2.zero, new Vector2(lato, lato));
        }

        public Rettangolo Piazza { get; }
        public IReadOnlyList<Rettangolo> Isolati => isolati;
        /// <summary>Tutta la città, con la strada che gira attorno agli isolati esterni.</summary>
        public Rettangolo Estensione { get; }
    }
}
