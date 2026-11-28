using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Gli otto torrioni di guardia della rocca: quattro sugli angoli e quattro a metà dei lati (spazio locale centrato).</summary>
    public static class Fortezza
    {
        public static List<Vector2> Torrioni(float larghezza, float profondita)
        {
            var x = larghezza * 0.5f;
            var y = profondita * 0.5f;
            return new List<Vector2>
            {
                new(-x, -y), new(0f, -y), new(x, -y), new(x, 0f), new(x, y), new(0f, y), new(-x, y), new(-x, 0f),
            };
        }
    }

    public static class TorrePendente
    {
        /// <summary>Gradi di inclinazione di una torre alta <paramref name="altezza"/> con la cima fuori piombo di <paramref name="strapiombo"/>.</summary>
        public static float Inclinazione(float strapiombo, float altezza)
        {
            if (altezza <= 0f) throw new ArgumentOutOfRangeException(nameof(altezza), altezza, "la torre deve avere un'altezza");
            return Mathf.Atan(strapiombo / altezza) * Mathf.Rad2Deg;
        }
    }

    public struct Cumulo
    {
        public Vector2 Centro;
        public Vector3 Dimensioni;
        public float Imbardata;
    }

    /// <summary>Cumuli di macerie sparsi dentro un rettangolo centrato, sempre gli stessi a parità di seme.</summary>
    public static class Macerie
    {
        const float GiroCompleto = 360f;
        /// <summary>Un cumulo è basso rispetto alla base: almeno questa parte dell'altezza massima.</summary>
        const float AltezzaMinima = 0.3f;

        /// <summary>Il centro resta lontano dai bordi quanto mezza diagonale del cumulo, così anche girato non esce.</summary>
        public static List<Cumulo> Cumuli(float larghezza, float profondita, int quanti, int seme, float latoMinimo, float latoMassimo,
            float altezzaMassima)
        {
            var caso = new System.Random(seme);
            float Tra(float a, float b) => a + (float)caso.NextDouble() * (b - a);
            var cumuli = new List<Cumulo>(quanti);
            for (var i = 0; i < quanti; i++)
            {
                var dimensioni = new Vector3(Tra(latoMinimo, latoMassimo), Tra(altezzaMassima * AltezzaMinima, altezzaMassima), Tra(latoMinimo, latoMassimo));
                var raggio = new Vector2(dimensioni.x, dimensioni.z).magnitude * 0.5f;
                var x = Mathf.Max(0f, larghezza * 0.5f - raggio);
                var y = Mathf.Max(0f, profondita * 0.5f - raggio);
                cumuli.Add(new Cumulo { Centro = new Vector2(Tra(-x, x), Tra(-y, y)), Dimensioni = dimensioni, Imbardata = Tra(0f, GiroCompleto) });
            }
            return cumuli;
        }
    }

    /// <summary>Righe di appigli su una facciata piana (Z fuori dal muro, origine a terra al centro), con la sommità in cima.</summary>
    public static class GrigliaAppigli
    {
        public static List<AppiglioLocale> Facciata(float larghezza, float altezza, float passo, float primo, float margine)
        {
            if (passo <= 0f || primo <= 0f || primo >= altezza)
                throw new ArgumentException($"Facciata alta {altezza} m con appigli da {primo} m ogni {passo} m: serve 0 < primo < altezza e passo > 0.");
            var intervalli = Mathf.CeilToInt((altezza - primo) / passo - 1e-4f);
            var passoVero = (altezza - primo) / intervalli;
            var appigli = new List<AppiglioLocale>(intervalli + 2);
            for (var r = 0; r <= intervalli; r++)
                appigli.Add(new AppiglioLocale { Posizione = Vector3.up * (primo + r * passoVero), Larghezza = larghezza - margine * 2f });
            var cima = appigli[^1];
            cima.Sommita = true;
            appigli[^1] = cima;
            return appigli;
        }
    }
}
