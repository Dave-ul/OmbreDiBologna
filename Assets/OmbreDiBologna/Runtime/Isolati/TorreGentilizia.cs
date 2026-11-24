using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Appiglio nello spazio di chi lo posa: posizione del bordo, imbardata della faccia (Z esce dal muro), larghezza.</summary>
    [Serializable]
    public struct AppiglioLocale
    {
        public Vector3 Posizione;
        public float Imbardata;
        public float Larghezza;
        public bool Sommita;
    }

    /// <summary>Torre alta e stretta a base quadrata, con l'origine a terra al centro e le facce rivolte ai quattro assi.</summary>
    public static class TorreGentilizia
    {
        const int Facce = 4;
        const float GradiPerFaccia = 90f;

        /// <summary>
        /// Su ogni faccia una riga di sporgenze (buche pontaie e riseghe) dalla prima quota alla cima, a passi uguali non
        /// più lunghi del passo dato, e in cima il bordo della terrazza come sommità.
        /// </summary>
        public static List<AppiglioLocale> Appigli(float lato, float altezza, float passo, float primo, float margine)
        {
            if (passo <= 0f || primo <= 0f || primo >= altezza)
                throw new ArgumentException($"Torre alta {altezza} m con appigli da {primo} m ogni {passo} m: serve 0 < primo < altezza e passo > 0.");
            var righe = Mathf.CeilToInt((altezza - primo) / passo);
            var passoVero = (altezza - primo) / righe;
            var appigli = new List<AppiglioLocale>(righe * Facce + Facce);
            for (var r = 0; r <= righe; r++)
            {
                var quota = r == righe ? altezza : primo + r * passoVero;
                for (var f = 0; f < Facce; f++)
                {
                    var imbardata = f * GradiPerFaccia;
                    var fuori = Quaternion.Euler(0f, imbardata, 0f) * Vector3.forward;
                    appigli.Add(new AppiglioLocale
                    {
                        Posizione = fuori * (lato * 0.5f) + Vector3.up * quota,
                        Imbardata = imbardata,
                        Larghezza = lato - margine * 2f,
                        Sommita = r == righe,
                    });
                }
            }
            return appigli;
        }
    }
}
