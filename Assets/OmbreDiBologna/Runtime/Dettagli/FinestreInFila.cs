using System;
using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Finestre in fila con <see cref="Ripartizione"/> lungo un muro: quelle che cadrebbero sopra un portone,
    /// il quadrante di un orologio o la Porta Magna si saltano, lasciando il margine attorno.
    /// </summary>
    public static class FinestreInFila
    {
        public static float[] Centri(float larghezza, float passo, float larghezzaFinestra, float margine,
            IReadOnlyList<(float da, float a)> occupati = null)
        {
            if (larghezza <= 0f) throw new ArgumentOutOfRangeException(nameof(larghezza), larghezza, "larghezza non positiva");
            if (passo <= 0f) throw new ArgumentOutOfRangeException(nameof(passo), passo, "passo non positivo");
            if (larghezzaFinestra <= 0f) throw new ArgumentOutOfRangeException(nameof(larghezzaFinestra), larghezzaFinestra, "finestra senza larghezza");
            if (margine < 0f) throw new ArgumentOutOfRangeException(nameof(margine), margine, "margine negativo");
            var tutti = Ripartizione.Centri(larghezza, Ripartizione.Numero(larghezza, passo));
            var liberi = new List<float>(tutti.Length);
            var meta = larghezzaFinestra * 0.5f;
            foreach (var x in tutti)
            {
                var da = x - meta;
                var a = x + meta;
                var coperta = false;
                if (occupati != null)
                    foreach (var (inizio, fine) in occupati)
                        if (a > inizio - margine && da < fine + margine) { coperta = true; break; }
                if (!coperta) liberi.Add(x);
            }
            return liberi.ToArray();
        }
    }
}
