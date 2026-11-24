using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Moto balistico senza attrito: lancio, quota e punto di un corpo sotto gravità.</summary>
    public static class Traiettoria
    {
        /// <summary>Velocità verticale per salire di <paramref name="altezza"/>.</summary>
        public static float VelocitaPerAltezza(float altezza, float gravita) => Mathf.Sqrt(2f * gravita * Mathf.Max(0f, altezza));

        /// <summary>
        /// Tempo in cui un corpo lanciato in su con <paramref name="vy"/> torna, scendendo, a
        /// <paramref name="dislivello"/> dalla partenza (positivo verso l'alto). Falso se non ci arriva mai.
        /// </summary>
        public static bool TempoDiDiscesa(float vy, float gravita, float dislivello, out float tempo)
        {
            tempo = 0f;
            if (gravita <= 0f) return false;
            var discriminante = vy * vy - 2f * gravita * dislivello;
            if (discriminante < 0f) return false;
            tempo = (vy + Mathf.Sqrt(discriminante)) / gravita;
            return tempo > 0f;
        }

        public static Vector3 Punto(Vector3 partenza, Vector3 velocita, float gravita, float tempo) =>
            partenza + velocita * tempo + Vector3.down * (0.5f * gravita * tempo * tempo);
    }
}
