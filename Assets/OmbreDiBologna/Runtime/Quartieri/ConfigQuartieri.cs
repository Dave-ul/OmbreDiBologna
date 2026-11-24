using System.Collections.Generic;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Confini dei quartieri come azimut (gradi da nord, in senso orario) da Piazza Maggiore alle porte delle strade
    /// di confine. Confini da G. Guidicini, Cose notabili (BSA-Quartieri in Docs/storia-1506.md); azimut misurati
    /// sulle porte di Dati/pianta-osm.geojson e, per Porta Sant'Isaia demolita, sulla fine di via Sant'Isaia.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config quartieri", fileName = "ConfigQuartieri")]
    public sealed class ConfigQuartieri : ScriptableObject
    {
        const float GiroCompleto = 360f;

        [Tooltip("Via Galliera: da qui comincia Porta Piera.")]
        public float AzimutGalliera = 8.1f;
        [Tooltip("Strada San Vitale: da qui comincia Porta Ravennate.")]
        public float AzimutSanVitale = 88.6f;
        [Tooltip("Strada Castiglione: da qui comincia Porta Procola.")]
        public float AzimutCastiglione = 154.1f;
        [Tooltip("Via Sant'Isaia: da qui comincia Porta Stiera, che arriva fino a via Galliera.")]
        public float AzimutSantIsaia = 275f;

        /// <summary>Vuoto se i confini sono tra 0 e 360 gradi e crescono girando in senso orario.</summary>
        public IReadOnlyList<string> Errori()
        {
            var errori = new List<string>();
            var confini = new[] { AzimutGalliera, AzimutSanVitale, AzimutCastiglione, AzimutSantIsaia };
            foreach (var confine in confini)
                if (confine < 0f || confine >= GiroCompleto) errori.Add($"Azimut {confine} fuori da [0, 360).");
            for (var i = 1; i < confini.Length; i++)
                if (confini[i] <= confini[i - 1]) errori.Add($"Il confine {i} ({confini[i]}) non segue il {i - 1} ({confini[i - 1]}).");
            return errori;
        }
    }
}
