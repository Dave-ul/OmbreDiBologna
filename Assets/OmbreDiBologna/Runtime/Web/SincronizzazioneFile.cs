#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace OmbreDiBologna
{
    /// <summary>
    /// Nel browser la cartella dei dati persistenti sta in IndexedDB, che Unity riempie in memoria e scarica ogni tanto:
    /// senza una spinta un salvataggio può sparire ricaricando la pagina. Dopo ogni modifica ai file si chiama
    /// <c>FS.syncfs</c> (Runtime/Web/SincronizzaFile.jslib); altrove non fa niente.
    /// </summary>
    public static class SincronizzazioneFile
    {
        /// <summary>Da chiamare dopo una scrittura, una cancellazione o una rinomina: sul desktop non fa nulla.</summary>
        public static void DopoModifica() => Sincronizza();

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern void OmbreSincronizzaFile();

        static void Sincronizza() => OmbreSincronizzaFile();
#else
        static void Sincronizza()
        {
        }
#endif
    }
}
