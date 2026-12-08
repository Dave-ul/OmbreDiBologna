using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Inquadratura di una foto data in coordinate geografiche, così il cambio di scala della pianta non la sposta:
    /// punto WGS84, quota dell'occhio sopra il terreno (o assoluta), azimut da nord verso est, beccheggio positivo verso
    /// l'alto e campo visivo verticale.
    /// </summary>
    public sealed class Inquadratura
    {
        public const float BeccheggioMassimo = 90f;
        public const float CampoMassimo = 180f;

        public string Nome = "";
        public PuntoGeo Punto;
        public float QuotaOcchio;
        public float Azimut;
        public float Beccheggio;
        public float Campo;
        /// <summary>Vero se la quota dell'occhio è assoluta, falso se è sopra il terreno trovato con un raggio.</summary>
        public bool Assoluta;

        /// <summary>Verso in cui guarda la telecamera: azimut 0 è il nord (+z), 90 l'est (+x).</summary>
        public Vector3 Sguardo => Direzione(Azimut, Beccheggio);

        /// <summary>Rotazione della telecamera: imbardata dall'azimut, inclinazione dal beccheggio (in giù se positivo guarda in su).</summary>
        public Quaternion Rotazione => Quaternion.Euler(-Beccheggio, Azimut, 0f);

        /// <summary>Posa nel piano di gioco: la x resta est, la y della pianta diventa la z della scena.</summary>
        public Vector3 Posizione(ProiezioneLocale proiezione, float suolo)
        {
            var metri = proiezione.InMetri(Punto);
            var quota = Assoluta ? QuotaOcchio : suolo + QuotaOcchio;
            return new Vector3(metri.x, quota, metri.y);
        }

        public static Vector3 Direzione(float azimut, float beccheggio)
        {
            var imbardata = azimut * Mathf.Deg2Rad;
            var inclinazione = beccheggio * Mathf.Deg2Rad;
            var piano = Mathf.Cos(inclinazione);
            return new Vector3(Mathf.Sin(imbardata) * piano, Mathf.Sin(inclinazione), Mathf.Cos(imbardata) * piano);
        }
    }
}
