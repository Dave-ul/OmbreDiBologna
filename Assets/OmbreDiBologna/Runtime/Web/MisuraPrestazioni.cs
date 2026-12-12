using System;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;

namespace OmbreDiBologna
{
    /// <summary>
    /// La misura delle prestazioni per la build Web: si crea da sola quando la misura è chiesta (nessuna modifica alle
    /// scene), sopravvive ai cambi di scena e ogni cinque secondi scrive in console una riga <c>[Misura]</c> con scena,
    /// missione, fps medio e minimo, fotogramma peggiore, memoria mono e totale, heap wasm e i contatori di rendering e
    /// memoria (draw call, SetPass, batch, triangoli, ombre, GC, texture, mesh, audio, animazioni). Dopo un minuto di gioco
    /// scrive <c>[Misura] fine</c>. Intanto la telecamera gira piano attorno a Lucio, che resta fermo, per inquadrare la
    /// scena; con <c>missione=menu</c> misura il menu, dove non c'è Lucio e la telecamera resta ferma.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MisuraPrestazioni : MonoBehaviour
    {
        public const float IntervalloSecondi = 5f;
        public const float DurataGiocoSecondi = 60f;
        public const float GradiAlSecondo = 20f;
        const double Megabyte = 1024.0 * 1024.0;
        const float AvvioAssente = -1f;
        /// <summary>I primi secondi sono il caricamento: i loro fotogrammi lunghi non dicono niente del gioco.</summary>
        const float SecondiMinimiLento = 1f;

        static MisuraPrestazioni istanza;

        readonly FinestraFotogrammi finestra = new();
        readonly FinestraContatori contatori = new();
        LettoreContatori lettore;
        bool misuraMenu;
        float secondiGioco;
        float avvio = AvvioAssente;
        bool finita;
        TelecameraLucio telecamera;
        double ultimaMonoMb;
        GestoreMissione gestore;
        RegistaDialoghi regista;
        SuggerimentiLucio suggerimenti;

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
            misuraMenu = MisuraRichiesta.Menu;
            lettore = gameObject.AddComponent<LettoreContatori>();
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
            var iniziatoA = secondiGioco;
            finestra.Aggiungi(delta);
            contatori.Aggiungi(lettore.Misure());
            if (InScenaGioco || misuraMenu) secondiGioco += delta;
            RiportaSeLento(delta, iniziatoA);
            RiportaSeRaccolta();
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

        /// <summary>
        /// Un fotogramma oltre la soglia si scrive con quello che fa la missione in quel momento: obiettivo, dialogo e
        /// ultimo suggerimento dicono se l'intoppo viene da un evento della missione o dall'inquadratura.
        /// </summary>
        void RiportaSeLento(float delta, float iniziatoA)
        {
            if (!InScenaGioco || iniziatoA < SecondiMinimiLento) return;
            var millisecondi = delta * 1000f;
            var monoMb = Profiler.GetMonoUsedSizeLong() / Megabyte;
            var dati = new DatiLento(secondiGioco, millisecondi, IndiceObiettivo(), Dialogo(), Suggerimento(),
                telecamera != null ? telecamera.Imbardata : 0f, monoMb);
            if (!dati.Lento) return;
            Debug.Log(dati.Riga());
        }

        /// <summary>La memoria managed che scende di colpo è una raccolta di rifiuti: si scrive per escluderla dagli intoppi.</summary>
        void RiportaSeRaccolta()
        {
            if (!InScenaGioco) return;
            var monoMb = Profiler.GetMonoUsedSizeLong() / Megabyte;
            if (ultimaMonoMb > 0.0 && monoMb < ultimaMonoMb - 1.0)
                Debug.Log(DatiLento.RigaMemoria(secondiGioco, ultimaMonoMb, monoMb));
            ultimaMonoMb = monoMb;
        }

        int IndiceObiettivo()
        {
            gestore ??= FindAnyObjectByType<GestoreMissione>();
            return gestore != null ? gestore.IndiceObiettivo : -1;
        }

        string Dialogo()
        {
            regista ??= FindAnyObjectByType<RegistaDialoghi>();
            return regista != null && regista.InCorso ? regista.IdInCorso : null;
        }

        string Suggerimento()
        {
            suggerimenti ??= FindAnyObjectByType<SuggerimentiLucio>();
            return suggerimenti != null && suggerimenti.Ultimo != SuggerimentoAttrezzo.Nessuno
                ? suggerimenti.Ultimo.ToString()
                : null;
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
                avvio,
                RigaContatori.Riga(contatori, massimi: true));
            Debug.Log(dati.Riga());
            avvio = AvvioAssente;
            finestra.Svuota();
            contatori.Svuota();
        }
    }
}
