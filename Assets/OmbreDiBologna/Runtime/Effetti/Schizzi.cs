using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Gli schizzi dell'acqua, senza scena: più veloce è l'ingresso, più gocce e più largo il cerchio. Nuotando i cerchi
    /// restano piccoli. Le costanti stanno in <see cref="ConfigEffetti"/>.
    /// </summary>
    public static class Schizzi
    {
        public static int Particelle(float velocita, ConfigEffetti config)
        {
            var frazione = Frazione(velocita, config);
            return Mathf.RoundToInt(Mathf.Lerp(config.ParticelleSchizzoMinimo, config.ParticelleSchizzoMassimo, frazione));
        }

        public static float RaggioCerchio(float velocita, ConfigEffetti config)
        {
            var frazione = Frazione(velocita, config);
            return Mathf.Lerp(config.RaggioCerchioNuoto, config.RaggioCerchioIngresso, frazione);
        }

        static float Frazione(float velocita, ConfigEffetti config)
        {
            if (config == null) return 0f;
            return Mathf.Clamp01(Mathf.Max(0f, velocita) / Mathf.Max(0.01f, config.VelocitaSchizzoPiena));
        }
    }
}
