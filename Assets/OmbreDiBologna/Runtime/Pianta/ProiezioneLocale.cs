using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Proiezione equirettangolare attorno a un'origine: x verso est, y verso nord, in metri di gioco.
    /// Sui 3 km della città l'errore rispetto alla sfera resta sotto il millesimo.
    /// </summary>
    public sealed class ProiezioneLocale
    {
        public const double RaggioTerraM = 6371008.8;
        const double Radianti = Math.PI / 180.0;

        readonly PuntoGeo origine;
        readonly double metriPerGradoNord;
        readonly double metriPerGradoEst;

        /// <summary>Metri di gioco per metro reale.</summary>
        public float Scala { get; }

        public ProiezioneLocale(PuntoGeo origine, float scala)
        {
            if (scala <= 0f) throw new ArgumentOutOfRangeException(nameof(scala), scala, "la scala deve essere positiva");
            this.origine = origine;
            Scala = scala;
            metriPerGradoNord = RaggioTerraM * Radianti * scala;
            metriPerGradoEst = metriPerGradoNord * Math.Cos(origine.Lat * Radianti);
        }

        public Vector2 InMetri(PuntoGeo punto) => new(
            (float)((punto.Lon - origine.Lon) * metriPerGradoEst),
            (float)((punto.Lat - origine.Lat) * metriPerGradoNord));

        public PuntoGeo InGeo(Vector2 metri) => new(
            origine.Lat + metri.y / metriPerGradoNord,
            origine.Lon + metri.x / metriPerGradoEst);
    }
}
