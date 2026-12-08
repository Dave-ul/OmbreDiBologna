using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le impostazioni di import dei suoni di Assets/OmbreDiBologna/Audio: gli effetti stanno decompressi in memoria (devono
    /// partire subito), ambienti e musica compressi in memoria; mono per tutto tranne la musica. Non si toccano i .meta a mano.
    /// </summary>
    public sealed class ImportazioneAudio : AssetPostprocessor
    {
        public const string Radice = "Assets/OmbreDiBologna/Audio/";
        public const string Effetti = Radice + "Effetti/";
        public const string Ambienti = Radice + "Ambienti/";
        public const string Musica = Radice + "Musica/";

        void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith(Radice)) return;
            var importatore = (AudioImporter)assetImporter;
            var impostazioni = importatore.defaultSampleSettings;
            var effetto = assetPath.StartsWith(Effetti);
            impostazioni.loadType = effetto ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.CompressedInMemory;
            impostazioni.compressionFormat = AudioCompressionFormat.Vorbis;
            impostazioni.quality = effetto ? 0.7f : 0.5f;
            impostazioni.preloadAudioData = effetto;
            importatore.defaultSampleSettings = impostazioni;
            importatore.forceToMono = !assetPath.StartsWith(Musica);
            importatore.loadInBackground = !effetto;
        }
    }
}
