using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Tremolio di una fiamma: fattore attorno a 1, fra 1 - ampiezza e 1 + ampiezza.</summary>
    public static class Tremolio
    {
        /// <summary>Tre onde con frequenze (rad/s) non multiple fra loro e pesi che sommano a 1: la fiamma non si ripete a vista.</summary>
        static readonly (float Frequenza, float Peso, float Sfasamento)[] Onde = { (7.3f, 0.5f, 1f), (13.1f, 0.3f, 1.7f), (23.7f, 0.2f, 2.3f) };

        public static float Fattore(float tempo, float seme, float ampiezza)
        {
            var somma = 0f;
            foreach (var (frequenza, peso, sfasamento) in Onde) somma += peso * Mathf.Sin(tempo * frequenza + seme * sfasamento);
            return 1f + ampiezza * somma;
        }
    }
}
