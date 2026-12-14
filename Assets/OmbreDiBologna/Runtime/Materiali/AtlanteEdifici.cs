using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Un riquadro dell'atlante degli edifici: nome del pezzo e area in coordinate 0-1.</summary>
    [Serializable]
    public struct RiquadroAtlante
    {
        public string Nome;
        public Rect Area;

        public RiquadroAtlante(string nome, Rect area)
        {
            Nome = nome;
            Area = area;
        }
    }

    /// <summary>
    /// Atlante dei pezzi che non si ripetono (finestre, bifore, scuri, portoni): porta le coordinate 0-1 di ogni
    /// pezzo dentro il suo riquadro, con un margine di qualche texel contro lo sbavamento dei filtri.
    /// </summary>
    public sealed class AtlanteEdifici
    {
        public const string FinestraArcoAcuto = "finestra-arco-acuto";
        public const string FinestraArcoRibassato = "finestra-arco-ribassato";
        public const string Bifora = "bifora";
        public const string Inferriata = "inferriata";
        public const string Scuri = "scuri";
        public const string Portone = "portone";
        public const string PortaBottega = "porta-bottega";
        /// <summary>Il riquadro neutro dei fianchi: macigno pieno, senza disegno.</summary>
        public const string Macigno = "macigno";

        readonly List<RiquadroAtlante> riquadri;

        /// <param name="margine">Margine in coordinate 0-1, cioè un texel diviso per il lato della texture.</param>
        public AtlanteEdifici(IReadOnlyList<RiquadroAtlante> riquadri, float margine)
        {
            if (riquadri == null) throw new ArgumentException("Servono i riquadri dell'atlante.", nameof(riquadri));
            if (margine < 0f) throw new ArgumentException($"Margine negativo: {margine}.", nameof(margine));
            this.riquadri = new List<RiquadroAtlante>(riquadri);
            Margine = margine;
        }

        public float Margine { get; }
        public IReadOnlyList<RiquadroAtlante> Riquadri => riquadri;

        /// <summary>Porta le coordinate 0-1 di un pezzo dentro il riquadro, fuori dal margine.</summary>
        public Vector2[] Mappa(Vector2[] uv01, string riquadro)
        {
            if (uv01 == null) throw new ArgumentException("Servono le coordinate da mappare.", nameof(uv01));
            var area = Area(riquadro);
            var x0 = area.xMin + Margine;
            var y0 = area.yMin + Margine;
            var x1 = area.xMax - Margine;
            var y1 = area.yMax - Margine;
            var mappate = new Vector2[uv01.Length];
            for (var i = 0; i < uv01.Length; i++)
                mappate[i] = new Vector2(Mathf.Lerp(x0, x1, uv01[i].x), Mathf.Lerp(y0, y1, uv01[i].y));
            return mappate;
        }

        Rect Area(string riquadro)
        {
            foreach (var r in riquadri)
                if (r.Nome == riquadro) return r.Area;
            throw new ArgumentException($"Riquadro sconosciuto: {riquadro}.", nameof(riquadro));
        }
    }
}
