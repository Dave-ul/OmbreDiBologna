using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Quanto una guardia vede Lucio in questo fotogramma, da 0 a 1: cono principale con la visibilità che cala con la distanza,
    /// coda dell'occhio più corta e debole, limite in alto (i tetti vicini) e in basso, accovacciata e parte del corpo scoperta
    /// (i raggi li lancia il MonoBehaviour). In attenzione le distanze si allungano.
    /// </summary>
    public static class CampoVisivo
    {
        public static float Visibilita(Vector3 occhi, Vector3 avanti, Vector3 bersaglio, float parteScoperta, bool accovacciato,
            bool attenta, ConfigGuardie config)
        {
            if (parteScoperta <= 0f) return 0f;
            var verso = bersaglio - occhi;
            var distanza = verso.magnitude;
            if (distanza < Mathf.Epsilon) return parteScoperta;
            var piano = new Vector3(verso.x, 0f, verso.z);
            var elevazione = Mathf.Atan2(verso.y, piano.magnitude) * Mathf.Rad2Deg;
            if (elevazione > config.AngoloSopra || elevazione < -config.AngoloSotto) return 0f;
            var guardo = new Vector3(avanti.x, 0f, avanti.z);
            var angolo = piano.sqrMagnitude < Mathf.Epsilon ? 0f : Vector3.Angle(guardo, piano);
            var allungo = attenta ? config.FattoreAttenzione : 1f;
            var fattore = Fattore(angolo, distanza, allungo, config);
            if (fattore <= 0f) return 0f;
            var corpo = accovacciato ? config.FattoreAccovacciato : 1f;
            return fattore * Distanza(distanza, allungo, config) * corpo * Mathf.Clamp01(parteScoperta);
        }

        /// <summary>1 nel cono principale, il fattore periferico nella coda dell'occhio, 0 fuori.</summary>
        static float Fattore(float angolo, float distanza, float allungo, ConfigGuardie config)
        {
            if (angolo <= config.AngoloVista * 0.5f && distanza <= config.DistanzaVista * allungo) return 1f;
            if (angolo <= config.AngoloPeriferico * 0.5f && distanza <= config.DistanzaPeriferica * allungo) return config.FattorePeriferico;
            return 0f;
        }

        static float Distanza(float distanza, float allungo, ConfigGuardie config)
        {
            var piena = config.DistanzaPiena * allungo;
            var limite = config.DistanzaVista * allungo;
            if (distanza <= piena || limite <= piena) return 1f;
            return Mathf.Lerp(1f, config.VisibilitaAlLimite, (distanza - piena) / (limite - piena));
        }
    }
}
