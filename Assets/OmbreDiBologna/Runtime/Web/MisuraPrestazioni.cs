using System;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

namespace OmbreDiBologna
{
    /// <summary>
    /// La misura delle prestazioni per la build Web: si crea da sola quando la misura è chiesta (nessuna modifica alle
    /// scene), sopravvive ai cambi di scena e ogni cinque secondi scrive in console una riga <c>[Misura]</c> con scena,
    /// missione, fps medio e minimo, fotogramma peggiore, memoria mono e totale, heap wasm. Dopo un minuto di gioco scrive
    /// <c>[Misura] fine</c>. Intanto la telecamera gira piano attorno a Lucio, che resta fermo, per inquadrare la scena.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MisuraPrestazioni : MonoBehaviour
    {
        public const float IntervalloSecondi = 5f;
        public const float DurataGiocoSecondi = 60f;
        public const float GradiAlSecondo = 20f;
        const double Megabyte = 1024.0 * 1024.0;
        const float AvvioAssente = -1f;

        static MisuraPrestazioni istanza;

        readonly FinestraFotogrammi finestra = new();
        float secondiGioco;
        float avvio = AvvioAssente;
        bool finita;
        TelecameraLucio telecamera;

        /// <summary>Crea il componente una volta sola se la misura è chiesta; null se non serve o c'è già.</summary>
        public static MisuraPrestazioni AvviaSeRichiesta()
        {
            if (!MisuraRichiesta.InCorso) return null;
            if (istanza != null) return istanza;
            var oggetto = new GameObject("Misura prestazioni");
            DontDestroyOnLoad(oggetto);
            istanza = oggetto.AddComponent<MisuraPrestazioni>();
            return istanza;
        }

        /// <summary>I secondi dall'avvio del gioco a quando è stata caricata la scena di gioco.</summary>
        public float Avvio => avvio;

        /// <summary>
        /// La prova della persistenza: legge il contatore degli avvii lasciato dalla pagina precedente, lo dice in console e
        /// lo riscrive aumentato di uno (vedi <see cref="PersistenzaMisura"/>).
        /// </summary>
        void Awake()
        {
            int? precedente = null;
            try
            {
                precedente = PersistenzaMisura.Leggi();
            }
            catch (Exception errore)
            {
                Debug.LogWarning($"Misura: persistenza non letta ({errore.Message})");
            }
            Debug.Log(PersistenzaMisura.Riga(precedente));
            try
            {
                PersistenzaMisura.Scrivi(PersistenzaMisura.Prossimo(precedente));
            }
            catch (Exception errore)
            {
                Debug.LogWarning($"Misura: persistenza non scritta ({errore.Message})");
            }
        }

        void OnEnable() => SceneManager.sceneLoaded += SuScenaCaricata;

        void OnDisable() => SceneManager.sceneLoaded -= SuScenaCaricata;

        void Update()
        {
            var delta = Time.unscaledDeltaTime;
            finestra.Aggiungi(delta);
            if (InScenaGioco) secondiGioco += delta;
            if (finestra.Secondi >= IntervalloSecondi) Riporta();
            if (finita || secondiGioco < DurataGiocoSecondi) return;
            finita = true;
            Debug.Log($"{DatiMisura.Prefisso} fine");
        }

        /// <summary>Dopo la telecamera: la gira di un passo, così la scena si vede tutta senza toccare i comandi.</summary>
        void LateUpdate()
        {
            if (!InScenaGioco) return;
            telecamera ??= FindAnyObjectByType<TelecameraLucio>();
            if (telecamera == null) return;
            telecamera.Orienta(telecamera.Imbardata + GradiAlSecondo * Time.unscaledDeltaTime);
        }

        static bool InScenaGioco => SceneManager.GetActiveScene().name == MenuPrincipale.NomeScenaGioco;

        void SuScenaCaricata(Scene scena, LoadSceneMode modo)
        {
            if (scena.name != MenuPrincipale.NomeScenaGioco) return;
            avvio = Time.realtimeSinceStartup;
        }

        void Riporta()
        {
            var avvioMissione = FindAnyObjectByType<AvvioMissione>();
            var dati = new DatiMisura(
                SceneManager.GetActiveScene().name,
                avvioMissione != null ? avvioMissione.Id : null,
                Time.realtimeSinceStartup,
                finestra.FpsMedio,
                finestra.FpsMinimo,
                finestra.MillisecondiPeggiore,
                Profiler.GetMonoUsedSizeLong() / Megabyte,
                Profiler.GetTotalAllocatedMemoryLong() / Megabyte,
                MemoriaBrowser.HeapWasm() / Megabyte,
                avvio);
            Debug.Log(dati.Riga());
            avvio = AvvioAssente;
            finestra.Svuota();
        }
    }
}
