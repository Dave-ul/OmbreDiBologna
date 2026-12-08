using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Costanti dell'audio: volumi per categoria e per brano, distanze dei suoni nello spazio, tempi di dissolvenza,
    /// ritardo tra due rintocchi delle campane, isteresi della musica, limiti degli ambienti (folla, acqua, mulino,
    /// grilli) e passo dei piedi. Il volume delle opzioni resta sull'AudioListener (<see cref="GestoreOpzioni"/>).
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config audio", fileName = "ConfigAudio")]
    public sealed class ConfigAudio : ScriptableObject
    {
        [Header("Volumi (moltiplicati per quello delle opzioni)")]
        [Range(0f, 1f)] public float VolumeEffetti = 0.85f;
        [Range(0f, 1f)] public float VolumeAmbienti = 0.55f;
        [Range(0f, 1f)] public float VolumeMusica = 0.55f;
        [Range(0f, 1f)] public float VolumeCampane = 0.75f;

        [Header("Musica: volume di ogni brano")]
        [Range(0f, 1f)] public float VolumeMusicaGiorno = 0.5f;
        [Range(0f, 1f)] public float VolumeMusicaNotte = 0.5f;
        [Range(0f, 1f)] public float VolumeMusicaCaccia = 0.65f;
        [Range(0f, 1f)] public float VolumeMusicaMenu = 0.5f;
        [Tooltip("Peso della notte (da CalcoloAtmosfera) da cui la musica diventa quella notturna.")]
        [Range(0f, 1f)] public float SogliaNotteMusica = 0.5f;
        [Tooltip("Secondi per cui uno stato delle guardie deve durare prima di cambiare brano: senza, saltella.")]
        [Min(0f)] public float IsteresiMusica = 2.5f;
        [Min(0f)] public float DissolvenzaMusica = 3f;

        [Header("Campane")]
        [Tooltip("Secondi tra due rintocchi della stessa ora.")]
        [Min(0.1f)] public float RitardoTraRintocchi = 2.6f;
        [Tooltip("Fin dove si sentono le campane (m).")]
        [Min(1f)] public float RaggioCampane = 240f;

        [Header("Ambienti: folla")]
        [Tooltip("Entro questa distanza in pianta i popolani contano per la voce della folla (m).")]
        [Min(0.5f)] public float RaggioFolla = 18f;
        [Tooltip("Popolani vicini perché la folla si senta piena.")]
        [Min(1)] public int PopolaniPieni = 6;
        [Header("Ambienti: acqua e mulino")]
        [Min(0.5f)] public float RaggioAcqua = 25f;
        [Min(0.5f)] public float RaggioMulino = 45f;
        [Tooltip("Sotto questo peso un ambiente è spento.")]
        [Range(0f, 0.5f)] public float SogliaUdibile = 0.02f;
        [Range(0f, 1f)] public float VolumeFolla = 0.7f;
        [Range(0f, 1f)] public float VolumeAcqua = 0.6f;
        [Range(0f, 1f)] public float VolumeMulino = 0.5f;
        [Range(0f, 1f)] public float VolumeGrilli = 0.45f;
        [Min(0.1f)] public float DissolvenzaAmbienti = 2f;

        [Header("Passi e suoni nello spazio")]
        [Tooltip("Distanza percorsa tra due passi camminando (m).")]
        [Min(0.1f)] public float DistanzaPasso = 0.9f;
        [Tooltip("Distanza percorsa tra due passi correndo (m).")]
        [Min(0.1f)] public float DistanzaPassoCorsa = 1.15f;
        [Tooltip("Secondi minimi in volo perché l'atterraggio si senta: un gradino non fa rumore.")]
        [Min(0f)] public float VoloMinimoAtterraggio = 0.2f;
        [Tooltip("Distanza a cui un suono è pieno (m).")]
        [Min(0.1f)] public float DistanzaMinima = 3f;
        [Tooltip("Oltre questa distanza i suoni di Lucio non si sentono più (m).")]
        [Min(1f)] public float DistanzaMassima = 60f;

        public float VolumeDi(BranoMusica brano) => brano switch
        {
            BranoMusica.Menu => VolumeMusicaMenu,
            BranoMusica.EsplorazioneGiorno => VolumeMusicaGiorno,
            BranoMusica.EsplorazioneNotte => VolumeMusicaNotte,
            BranoMusica.Caccia => VolumeMusicaCaccia,
            _ => 0f,
        };
    }
}
