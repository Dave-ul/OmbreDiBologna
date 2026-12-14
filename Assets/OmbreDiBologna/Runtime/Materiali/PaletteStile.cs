using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Colori della guida di stile: mattone rosso-arancio, intonaci ocra, cotto, macigno, legno, selciato, terra,
    /// acqua e le tre tinture dei tintori di Bologna (guado blu, robbia rossa, guaderella gialla).
    /// </summary>
    [Serializable]
    public struct PaletteStile
    {
        public Color32 Mattone;
        public Color32 Malta;
        public Color32 Ocra;
        public Color32 Cotto;
        public Color32 Coppi;
        public Color32 Macigno;
        public Color32 Legno;
        public Color32 Selciato;
        public Color32 Terra;
        public Color32 Acqua;
        public Color32 Guado;
        public Color32 Robbia;
        public Color32 Guaderella;
        /// <summary>Il buio dentro le finestre dell'atlante: un blu notte quasi nero, non il nero piatto.</summary>
        public Color32 Apertura;

        /// <summary>La palette di Bologna 1506: i colori di <see cref="ConfigCitta"/> portati a 8 bit.</summary>
        public static PaletteStile Bologna => new()
        {
            Mattone = new Color32(163, 74, 50, 255),
            Malta = new Color32(201, 191, 168, 255),
            Ocra = new Color32(217, 168, 92, 255),
            Cotto = new Color32(180, 101, 63, 255),
            Coppi = new Color32(173, 87, 51, 255),
            Macigno = new Color32(153, 148, 135, 255),
            Legno = new Color32(107, 71, 41, 255),
            Selciato = new Color32(115, 107, 97, 255),
            Terra = new Color32(122, 98, 72, 255),
            Acqua = new Color32(41, 87, 92, 255),
            Guado = new Color32(58, 79, 122, 255),
            Robbia = new Color32(160, 42, 34, 255),
            Guaderella = new Color32(201, 169, 58, 255),
            Apertura = new Color32(17, 24, 38, 255),
        };

        /// <summary>Colore di fondo della superficie, senza il rumore dipinto del generatore.</summary>
        public Color32 Di(TipoSuperficie tipo) => tipo switch
        {
            TipoSuperficie.Mattone => Mattone,
            TipoSuperficie.Intonaco => Ocra,
            TipoSuperficie.Cotto => Cotto,
            TipoSuperficie.Coppi => Coppi,
            TipoSuperficie.Legno => Legno,
            TipoSuperficie.Macigno => Macigno,
            TipoSuperficie.Selciato => Selciato,
            TipoSuperficie.TerraBattuta => Terra,
            TipoSuperficie.Acqua => Acqua,
            _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, "Superficie senza colore."),
        };
    }
}
