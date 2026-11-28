using UnityEngine;

namespace OmbreDiBologna
{
    public enum TipoLancio { Sasso, Monete }

    /// <summary>
    /// Volo di un sasso o di una manciata di monete: parte verso dove guarda la telecamera con l'alzo dei <see cref="ParametriLancio"/>,
    /// più alto se la telecamera è più bassa del beccheggio neutro, e cade con la gravità. Gli urti li cerca chi lo muove: su un piano
    /// poco inclinato si ferma (<see cref="Appoggia"/>), su un muro rimbalza smorzato e ricade.
    /// </summary>
    public sealed class VoloLancio
    {
        /// <summary>Dopo un rimbalzo il lancio riparte così staccato dal muro (m), perché il raggio seguente non lo ritrovi.</summary>
        const float StaccoDalPiano = 0.02f;

        readonly float gravita;

        public VoloLancio(Vector3 partenza, Vector3 velocita, float gravita)
        {
            Posizione = partenza;
            Velocita = velocita;
            this.gravita = gravita;
        }

        public Vector3 Posizione { get; private set; }
        public Vector3 Velocita { get; private set; }
        public float Tempo { get; private set; }

        /// <param name="imbardata">Gradi della telecamera attorno all'asse verticale (0 verso +Z).</param>
        /// <param name="beccheggio">Gradi sopra l'orizzonte da cui la telecamera guarda Lucio.</param>
        public static Vector3 VelocitaIniziale(float imbardata, float beccheggio, in ParametriLancio lancio, ConfigDistrazioni config)
        {
            var alzo = Mathf.Clamp(lancio.Alzo + config.BeccheggioNeutro - beccheggio, config.AlzoMinimo, config.AlzoMassimo);
            return Quaternion.Euler(-alzo, imbardata, 0f) * Vector3.forward * lancio.Velocita;
        }

        /// <summary>Riflette la velocità sul piano toccato, la smorza e stacca il lancio dal punto d'urto.</summary>
        public void Rimbalza(Vector3 punto, Vector3 normale, float smorzamento)
        {
            Velocita = Vector3.Reflect(Velocita, normale) * smorzamento;
            Posizione = punto + normale * StaccoDalPiano;
        }

        public static bool Appoggia(Vector3 normale, ConfigDistrazioni config) => normale.y >= config.NormaleMinimaAppoggio;

        /// <summary>Un passo esatto della parabola (moto uniformemente accelerato): il risultato non dipende dalla lunghezza dei passi.</summary>
        public void Avanza(float dt)
        {
            var accelerazione = Vector3.down * gravita;
            Posizione += Velocita * dt + accelerazione * (0.5f * dt * dt);
            Velocita += accelerazione * dt;
            Tempo += dt;
        }
    }
}
