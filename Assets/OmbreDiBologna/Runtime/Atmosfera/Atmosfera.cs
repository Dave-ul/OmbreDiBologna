using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>Come appare la città in un momento: luci, ambiente, nebbia, lumi accesi e pesi dei Volume di notte e d'alba.</summary>
    public struct StatoAtmosfera
    {
        public float IntensitaSole;
        public Color ColoreSole;
        public float IntensitaLuna;
        public Color AmbienteCielo;
        public Color AmbienteOrizzonte;
        public Color AmbienteSuolo;
        public float DensitaNebbia;
        public Color ColoreNebbia;
        /// <summary>0 spenti, 1 accesi del tutto.</summary>
        public float LuciNotturne;
        public float PesoNotte;
        public float PesoAlba;
    }

    /// <summary>
    /// Dallo stato del sole all'atmosfera: tre momenti (notte, crepuscolo all'orizzonte, giorno pieno) fra cui si sfuma con
    /// l'elevazione; la nebbia della pianura sale prima dell'alba e si scioglie a metà mattina, più o meno secondo la stagione.
    /// </summary>
    public static class CalcoloAtmosfera
    {
        const float Mezzogiorno = 12f;
        const float Orizzonte = 0f;

        public static StatoAtmosfera Calcola(PosizioneSole sole, float ora, Stagione stagione, ConfigAtmosfera config)
        {
            var e = sole.Elevazione;
            var giorno = Sfuma(config.ElevazioneNotte, -config.ElevazioneNotte, e);
            var alba = Alba(sole, ora, config) * NebbiaDellaStagione(stagione, config);
            var nebbiaDiFondo = Mathf.Lerp(config.NebbiaNotte, config.NebbiaGiorno, giorno);
            return new StatoAtmosfera
            {
                IntensitaSole = config.IntensitaSole * Sfuma(Orizzonte, config.ElevazioneSolePieno, e),
                ColoreSole = Color.Lerp(config.ColoreSoleBasso, config.ColoreSoleAlto, Sfuma(Orizzonte, config.ElevazioneSoleBianco, e)),
                IntensitaLuna = config.IntensitaLuna * (1f - Sfuma(config.ElevazioneNotte, config.ElevazioneLunaSpenta, e)),
                AmbienteCielo = Tre(config.CieloNotte, config.CieloCrepuscolo, config.CieloGiorno, e, config),
                AmbienteOrizzonte = Tre(config.OrizzonteNotte, config.OrizzonteCrepuscolo, config.OrizzonteGiorno, e, config),
                AmbienteSuolo = Tre(config.SuoloNotte, config.SuoloCrepuscolo, config.SuoloGiorno, e, config),
                DensitaNebbia = Mathf.Lerp(nebbiaDiFondo, Mathf.Max(nebbiaDiFondo, config.NebbiaAlba), alba),
                ColoreNebbia = Tre(config.NebbiaColoreNotte, config.NebbiaColoreCrepuscolo, config.NebbiaColoreGiorno, e, config),
                LuciNotturne = 1f - Sfuma(config.ElevazioneLuciPiene, config.ElevazioneAccensione, e),
                PesoNotte = 1f - giorno,
                PesoAlba = alba,
            };
        }

        /// <summary>Peso della nebbia del mattino (0-1) prima del fattore della stagione: solo quando il sole sale.</summary>
        public static float Alba(PosizioneSole sole, float ora, ConfigAtmosfera config)
        {
            if (ora >= Mezzogiorno) return 0f;
            var e = sole.Elevazione;
            return Sfuma(config.AlbaInizio, config.AlbaPiena, e) * (1f - Sfuma(config.AlbaCalo, config.AlbaFine, e));
        }

        static float NebbiaDellaStagione(Stagione stagione, ConfigAtmosfera config) => stagione switch
        {
            Stagione.Inverno => config.NebbiaPerStagione.x,
            Stagione.Primavera => config.NebbiaPerStagione.y,
            Stagione.Estate => config.NebbiaPerStagione.z,
            _ => config.NebbiaPerStagione.w,
        };

        /// <summary>
        /// Notte fino a <see cref="ConfigAtmosfera.ElevazioneNotte"/>, crepuscolo all'orizzonte, giorno da
        /// <see cref="ConfigAtmosfera.ElevazioneGiornoPieno"/>.
        /// </summary>
        static Color Tre(Color notte, Color crepuscolo, Color giorno, float elevazione, ConfigAtmosfera config)
        {
            if (elevazione <= config.ElevazioneNotte) return notte;
            if (elevazione >= config.ElevazioneGiornoPieno) return giorno;
            return elevazione <= Orizzonte
                ? Color.Lerp(notte, crepuscolo, Sfuma(config.ElevazioneNotte, Orizzonte, elevazione))
                : Color.Lerp(crepuscolo, giorno, Sfuma(Orizzonte, config.ElevazioneGiornoPieno, elevazione));
        }

        /// <summary>0 sotto <paramref name="da"/>, 1 sopra <paramref name="a"/>, in mezzo una curva morbida (smoothstep).</summary>
        static float Sfuma(float da, float a, float x)
        {
            if (a <= da) return x >= a ? 1f : 0f;
            var t = Mathf.Clamp01((x - da) / (a - da));
            return t * t * (3f - 2f * t);
        }
    }
}
