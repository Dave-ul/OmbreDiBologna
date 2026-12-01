#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace OmbreDiBologna
{
    /// <summary>
    /// La memoria del browser: quanto è grande l'heap wasm. È la misura che dice se il gioco sta stretto nella memoria
    /// concessa dalla pagina; fuori dal browser vale zero.
    /// </summary>
    public static class MemoriaBrowser
    {
        /// <summary>Byte dell'heap wasm (Runtime/Web/SincronizzaFile.jslib), zero altrove.</summary>
        public static long HeapWasm() => Heap();

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        static extern int OmbreHeapWasm();

        static long Heap() => OmbreHeapWasm();
#else
        static long Heap() => 0L;
#endif
    }
}
