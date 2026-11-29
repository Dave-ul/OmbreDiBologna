using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// La bomba di fumo parte verso l'imbardata della telecamera con l'alzo dei <see cref="ParametriFumo"/>, più alto se la
    /// telecamera guarda in basso (come i sassi): così si getta ai piedi di chi si ha davanti invece che sempre lontano.
    /// </summary>
    public static class LancioBomba
    {
        /// <param name="imbardata">Gradi della telecamera attorno all'asse verticale (0 verso +Z).</param>
        /// <param name="beccheggio">Gradi sopra l'orizzonte da cui la telecamera guarda Lucio.</param>
        public static Vector3 VelocitaIniziale(float imbardata, float beccheggio, ConfigAttrezzi config)
        {
            var nube = config.Nube;
            var alzo = Mathf.Clamp(nube.Alzo + nube.BeccheggioNeutro - beccheggio, nube.AlzoMinimo, nube.AlzoMassimo);
            return Quaternion.Euler(-alzo, imbardata, 0f) * Vector3.forward * nube.Velocita;
        }
    }
}
