using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OmbreDiBologna
{
    /// <summary>
    /// Gli override dei tre Volume globali della città: la base sempre attiva (tonemapping, bloom, colore caldo, vignetta), la
    /// notte e l'alba, i cui pesi li muove <see cref="CicloGiornoNotte"/>. Il builder salva i componenti nell'asset con
    /// AssetDatabase.AddObjectToAsset.
    /// </summary>
    public static class ProfiliVolume
    {
        public static void ComponiBase(VolumeProfile profilo, ConfigAtmosfera config)
        {
            profilo.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var bloom = profilo.Add<Bloom>();
            bloom.threshold.Override(config.SogliaBloom);
            bloom.intensity.Override(config.IntensitaBloom);
            bloom.scatter.Override(config.DispersioneBloom);
            var colore = profilo.Add<ColorAdjustments>();
            colore.contrast.Override(config.Contrasto);
            colore.saturation.Override(config.Saturazione);
            colore.colorFilter.Override(config.FiltroColore);
            profilo.Add<Vignette>().intensity.Override(config.Vignettatura);
        }

        public static void ComponiNotte(VolumeProfile profilo, ConfigAtmosfera config)
        {
            profilo.Add<WhiteBalance>().temperature.Override(config.TemperaturaNotte);
            var colore = profilo.Add<ColorAdjustments>();
            colore.saturation.Override(config.SaturazioneNotte);
            colore.postExposure.Override(config.EsposizioneNotte);
        }

        public static void ComponiAlba(VolumeProfile profilo, ConfigAtmosfera config)
        {
            profilo.Add<WhiteBalance>().temperature.Override(config.TemperaturaAlba);
            profilo.Add<ColorAdjustments>().contrast.Override(config.ContrastoAlba);
        }
    }
}
