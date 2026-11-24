using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Velocità di un corpo che scivola su una falda: gravità lungo la falda, attrito, sterzata laterale e tetto di velocità.</summary>
    public static class Scivolata
    {
        public static float Pendenza(Vector3 normale) =>
            normale.sqrMagnitude < Mathf.Epsilon ? 0f : Vector3.Angle(normale, Vector3.up);

        /// <summary>Nuova velocità sul piano della falda; <paramref name="direzione"/> è il comando orizzontale.</summary>
        public static Vector3 Aggiorna(Vector3 velocita, Vector3 normale, Vector3 direzione, ConfigMovimento config, float dt)
        {
            var n = normale.normalized;
            var v = Vector3.ProjectOnPlane(velocita, n);
            var valle = Vector3.ProjectOnPlane(Vector3.down, n).normalized;
            var seno = Mathf.Sqrt(Mathf.Max(0f, 1f - n.y * n.y));
            v += valle * (config.Gravita * seno * dt);
            v = Frena(v, config.Gravita * n.y * config.AttritoScivolata * dt);
            var fianco = Vector3.Cross(n, valle);
            v += fianco * (Vector3.Dot(direzione, fianco) * config.SterzataScivolata * dt);
            return Vector3.ClampMagnitude(v, config.VelocitaScivolataMassima);
        }

        static Vector3 Frena(Vector3 v, float quanto) =>
            v.magnitude <= quanto ? Vector3.zero : v - v.normalized * quanto;
    }
}
