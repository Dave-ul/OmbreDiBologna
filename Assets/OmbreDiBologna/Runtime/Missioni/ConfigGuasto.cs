using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Costanti dei crolli del palazzo nel Guasto: quando cadono facciata, cortile, cappella e uscita sui tetti, da quanto
    /// avvertono (polvere e tremore) e quanto toglie un tratto a chi ci sta sotto.
    /// </summary>
    [CreateAssetMenu(menuName = "Ombre/Config guasto", fileName = "ConfigGuasto")]
    public sealed class ConfigGuasto : ScriptableObject
    {
        [Header("Crolli (secondi dall'inizio del salvataggio)")]
        [Tooltip("La facciata, con la folla che resta sotto.")]
        [Min(0f)] public float CrolloFacciata = 35f;
        [Min(0f)] public float CrolloCortile = 80f;
        [Tooltip("La cappella, dall'altro lato del cortile.")]
        [Min(0f)] public float CrolloCappella = 115f;
        [Tooltip("L'ultimo crollo, sulla scadenza dell'obiettivo: chi è ancora dentro resta sotto.")]
        [Min(0f)] public float CrolloFinale = 150f;

        [Header("Preavviso")]
        [Tooltip("Secondi di polvere e tremore prima che il tratto crolli davvero.")]
        [Min(0f)] public float Preavviso = 5f;

        [Header("Danno")]
        [Tooltip("Salute tolta a Lucio da un tratto che crolla addosso.")]
        [Min(0f)] public float DannoDaCrollo = 45f;

        [Header("Polvere e tremore (leggeri per il Web)")]
        [Tooltip("Particelle di polvere per ogni tratto: poche, senza ombre.")]
        [Min(1)] public int ParticellePolvere = 24;
        [Tooltip("Quanto trema il muro durante il preavviso, in metri.")]
        [Min(0f)] public float Tremore = 0.04f;
        [Tooltip("Quanto dura la polvere del crollo, in secondi.")]
        [Min(0.1f)] public float DurataPolvere = 2.5f;

        [Header("Fuoco")]
        [Tooltip("Particelle di fiamma per ogni fuoco del cortile.")]
        [Min(1)] public int ParticelleFiamma = 10;
        [Min(0f)] public float IntensitaFuoco = 2f;
        [Min(0.1f)] public float RaggioFuoco = 6f;

        [Header("Fumo sopra il palazzo (leggero per il Web)")]
        [Tooltip("Particelle vive per ogni colonna di fumo: poche, senza ombre.")]
        [Min(1)] public int ParticelleFumo = 18;
        [Tooltip("Quanto dura una particella di fumo, in secondi.")]
        [Min(0.5f)] public float DurataFumo = 12f;
        [Tooltip("Velocità di salita del fumo, in metri al secondo.")]
        [Min(0.1f)] public float VelocitaFumo = 1.1f;
        [Tooltip("Diametro iniziale di una particella di fumo, in metri.")]
        [Min(0.5f)] public float DimensioneFumo = 4f;
        [Tooltip("Raggio del ciuffo da cui sale il fumo, in metri.")]
        [Min(0.1f)] public float RaggioFumo = 1.2f;
    }
}
