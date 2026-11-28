using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Base rettangolare di un luogo sulla pianta (metri di gioco): centro, verso della facciata, larghezza e profondità.</summary>
    public readonly struct ImprontaLuogo
    {
        public readonly Vector2 Centro;
        public readonly float Fronte;
        public readonly float Larghezza;
        public readonly float Profondita;

        public ImprontaLuogo(Vector2 centro, float fronte, float larghezza, float profondita)
        {
            Centro = centro;
            Fronte = fronte;
            Larghezza = larghezza;
            Profondita = profondita;
        }

        public Vector2 Avanti => Direzione(Fronte);
        public Vector2 Destra => new(Avanti.y, -Avanti.x);
        public Vector2 Facciata => Centro + Avanti * (Profondita * 0.5f);

        /// <summary>Direzione sulla pianta (x est, y nord) di un azimut in gradi, da nord in senso orario.</summary>
        public static Vector2 Direzione(float azimut)
        {
            var radianti = azimut * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(radianti), Mathf.Cos(radianti));
        }

        public static ImprontaLuogo Da(LuogoDati dati, ProiezioneLocale proiezione)
        {
            var scala = dati.InScalaPianta ? proiezione.Scala : 1f;
            return new ImprontaLuogo(proiezione.InMetri(dati.Punto), dati.Fronte, dati.Larghezza * scala, dati.Profondita * scala);
        }

        /// <summary>La stessa facciata con una profondità diversa: il centro si sposta lungo l'asse.</summary>
        public ImprontaLuogo Accorciata(float profondita) =>
            new(Facciata - Avanti * (profondita * 0.5f), Fronte, Larghezza, profondita);

        /// <summary>I quattro angoli in senso antiorario, come i contorni degli isolati.</summary>
        public List<Vector2> Contorno()
        {
            var a = Avanti * (Profondita * 0.5f);
            var d = Destra * (Larghezza * 0.5f);
            return new List<Vector2> { Centro - a - d, Centro - a + d, Centro + a + d, Centro + a - d };
        }

        public bool Contiene(Vector2 punto)
        {
            var relativo = punto - Centro;
            return Mathf.Abs(Vector2.Dot(relativo, Avanti)) <= Profondita * 0.5f && Mathf.Abs(Vector2.Dot(relativo, Destra)) <= Larghezza * 0.5f;
        }
    }
}
