using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>Disegno SVG della pianta per controllarla a occhio: nord in alto, un pixel per metro di gioco.</summary>
    public static class DisegnoPianta
    {
        const float Margine = 20f;
        const float SpessoreCanale = 2f;
        const float RaggioPorta = 5f;
        const string ColoreFondo = "#f4efe4";
        const string ColoreIsolato = "#c9a27e";
        const string ColorePiazza = "#e8dcc0";
        const string ColoreBuco = "#d8e0b0";
        const string ColoreStrada = "#fffaf0";
        const string ColoreCanale = "#3d7fb8";
        const string ColoreCanaleCoperto = "#9bb8d3";
        const string ColoreMura = "#5b3a29";

        public static string Svg(PiantaStorica pianta)
        {
            var tutti = pianta.Confine.Concat(pianta.Strade.SelectMany(s => s.Punti)).ToList();
            var min = tutti.Aggregate(Vector2.Min) - Vector2.one * Margine;
            var max = tutti.Aggregate(Vector2.Max) + Vector2.one * Margine;
            var svg = new StringBuilder();
            svg.AppendLine(F($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"{min.x} {-max.y} {max.x - min.x} {max.y - min.y}\">"));
            svg.AppendLine(F($"<rect x=\"{min.x}\" y=\"{-max.y}\" width=\"{max.x - min.x}\" height=\"{max.y - min.y}\" fill=\"{ColoreFondo}\"/>"));
            foreach (var isolato in pianta.Isolati)
            {
                svg.AppendLine(Poligono(isolato.Contorno, ColoreIsolato, "#8a6a4f", 0.4f));
                foreach (var buco in isolato.Buchi) svg.AppendLine(Poligono(buco, ColoreBuco, "none", 0f));
            }
            foreach (var faccia in pianta.FaccePiazza) svg.AppendLine(Poligono(faccia, ColorePiazza, "#b89a6a", 0.4f));
            foreach (var strada in pianta.Strade) svg.AppendLine(Linea(strada.Punti, ColoreStrada, strada.Larghezza, 1f));
            foreach (var canale in pianta.Canali)
                svg.AppendLine(Linea(canale.Punti, canale.Coperto ? ColoreCanaleCoperto : ColoreCanale, SpessoreCanale,
                    canale.Coperto ? 0.5f : 1f));
            svg.AppendLine(Poligono(pianta.Confine, "none", ColoreMura, 3f));
            foreach (var porta in pianta.Porte)
                svg.AppendLine(F($"<circle cx=\"{porta.Punti[0].x}\" cy=\"{-porta.Punti[0].y}\" r=\"{RaggioPorta}\" fill=\"{ColoreMura}\"><title>{Testo(porta.Nome)}</title></circle>"));
            svg.AppendLine("</svg>");
            return svg.ToString();
        }

        static string Poligono(IEnumerable<Vector2> punti, string riempimento, string bordo, float spessore) =>
            F($"<polygon points=\"{Punti(punti)}\" fill=\"{riempimento}\" stroke=\"{bordo}\" stroke-width=\"{spessore}\"/>");

        static string Linea(IEnumerable<Vector2> punti, string colore, float spessore, float opacita) =>
            F($"<polyline points=\"{Punti(punti)}\" fill=\"none\" stroke=\"{colore}\" stroke-width=\"{spessore}\" stroke-opacity=\"{opacita}\" stroke-linecap=\"round\" stroke-linejoin=\"round\"/>");

        static string Punti(IEnumerable<Vector2> punti) =>
            string.Join(" ", punti.Select(p => string.Format(CultureInfo.InvariantCulture, "{0:0.#},{1:0.#}", p.x, -p.y)));

        static string Testo(string testo) => testo.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

        static string F(FormattableString testo) => testo.ToString(CultureInfo.InvariantCulture);
    }
}
