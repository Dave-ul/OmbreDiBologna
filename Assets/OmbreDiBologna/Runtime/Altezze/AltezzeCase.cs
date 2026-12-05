using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Le altezze delle case dalle righe "categoria" di altezze-1506.tsv: piano terra (portico più solaio), piani alti e
    /// sottotetto valgono per tutta la città, i piani cambiano con la zona. La riga di una zona dice le case più alte; le
    /// altre hanno fino a <see cref="ConfigAltezze.VariazionePiani"/> piani in meno, mai sotto <see cref="ConfigAltezze.PianiMinimi"/>.
    /// </summary>
    public sealed class AltezzeCase
    {
        public readonly float PianoTerra;
        public readonly float PianoAlto;
        public readonly float Sottotetto;
        public readonly int PianiChiostro;
        readonly Dictionary<ZonaAltezza, int> piani;
        readonly int variazione;
        readonly int minimi;

        public AltezzeCase(float pianoTerra, float pianoAlto, float sottotetto, Dictionary<ZonaAltezza, int> piani, int pianiChiostro,
            int variazione, int minimi)
        {
            PianoTerra = pianoTerra;
            PianoAlto = pianoAlto;
            Sottotetto = sottotetto;
            this.piani = piani;
            PianiChiostro = pianiChiostro;
            this.variazione = variazione;
            this.minimi = minimi;
        }

        public static AltezzeCase Da(TabellaAltezze tabella, ConfigAltezze config)
        {
            var mancanti = CategorieAltezze.Tutte.Where(c => !tabella.Prova(c, out _)).ToList();
            if (mancanti.Count > 0)
                throw new ArgumentException($"altezze-1506.tsv: mancano le categorie {string.Join(", ", mancanti)}");
            var piani = CategorieAltezze.ZoneDelleCase.ToDictionary(z => z, z => PianiDi(tabella, CategorieAltezze.Casa(z)));
            return new AltezzeCase(tabella.Altezza(CategorieAltezze.PianoTerra), tabella.Altezza(CategorieAltezze.PianoAlto),
                tabella.Altezza(CategorieAltezze.Sottotetto), piani, PianiDi(tabella, CategorieAltezze.Chiostro), config.VariazionePiani,
                config.PianiMinimi);
        }

        static int PianiDi(TabellaAltezze tabella, string categoria) =>
            tabella.Di(categoria).Piani ?? throw new ArgumentException($"altezze-1506.tsv: la riga \"{categoria}\" deve dire i piani");

        /// <summary>Dal suolo alla gronda di una casa con questi piani.</summary>
        public float Facciata(int numeroPiani) => Piani.AltezzaFacciata(numeroPiani, PianoTerra, PianoAlto, Sottotetto);

        public int PianiMassimi(ZonaAltezza zona) => piani[zona == ZonaAltezza.Nessuna ? ZonaAltezza.Centro : zona];

        /// <summary>Piani (minimo, massimo) delle case della zona.</summary>
        public Vector2Int Intervallo(ZonaAltezza zona)
        {
            var massimo = Mathf.Max(minimi, PianiMassimi(zona));
            return new Vector2Int(Mathf.Max(minimi, massimo - variazione), massimo);
        }

        /// <summary>Porta piano terra, piani alti e sottotetto nella configurazione delle case usata dal builder.</summary>
        public void Applica(ConfigCitta citta)
        {
            citta.AltezzaPortico = PianoTerra;
            citta.AltezzaPiano = PianoAlto;
            citta.AltezzaSottotetto = Sottotetto;
        }
    }
}
