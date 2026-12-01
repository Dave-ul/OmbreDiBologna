using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il menu principale: la pianta antica velata come sfondo, "Ombre di Bologna" con il capolettera e le voci Continua
    /// (solo con un salvataggio che si legge), Nuova partita (che sopra un salvataggio chiede prima conferma e lo mette da
    /// parte come .vecchio), Opzioni ed Esci. Gli stati sono in <see cref="StatoMenu"/>.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    [DisallowMultipleComponent]
    public sealed class MenuPrincipale : MonoBehaviour
    {
        public const string NomeScenaGioco = "Bologna1506";

        [SerializeField] DatiMappa dati;
        [SerializeField] ConfigAttrezzi attrezzi;
        [SerializeField] PannelloOpzioni opzioni;

        readonly StatoMenu stato = new();

        VisualElement radice;
        VisualElement conferma;
        Button continua;
        FileSalvataggio salvataggio;

        /// <summary>La configurazione degli attrezzi, per chi legge lo stesso file di salvataggio (le prove).</summary>
        public ConfigAttrezzi Attrezzi => attrezzi;

        public void Imposta(DatiMappa dati, ConfigAttrezzi attrezzi, PannelloOpzioni opzioni)
        {
            this.dati = dati;
            this.attrezzi = attrezzi;
            this.opzioni = opzioni;
        }

        void Start()
        {
            if (opzioni == null) opzioni = FindAnyObjectByType<PannelloOpzioni>();
            var albero = GetComponent<UIDocument>().rootVisualElement;
            if (albero == null) return;
            radice = albero.Q("radice");
            conferma = albero.Q("conferma");
            continua = albero.Q<Button>("continua");
            if (radice == null || conferma == null || continua == null) return;
            var pianta = albero.Q("pianta");
            if (pianta != null && dati != null && dati.Pianta != null) pianta.style.backgroundImage = dati.Pianta;
            albero.Q<Button>("nuova").clicked += NuovaPartita;
            continua.clicked += Continua;
            albero.Q<Button>("opzioni").clicked += SuOpzioni;
            var esci = albero.Q<Button>("esci");
            // Nel browser Application.Quit non fa nulla: la voce sparisce.
            if (Piattaforma.EsciDisponibile(Application.platform)) esci.clicked += Esci;
            else esci.style.display = DisplayStyle.None;
            albero.Q<Button>("conferma-si").clicked += Conferma;
            albero.Q<Button>("conferma-no").clicked += AnnullaConferma;
            conferma.style.display = DisplayStyle.None;
            if (MisuraRichiesta.InCorso)
            {
                // Misura delle prestazioni: si parte da soli dalla prima missione, senza conferma e senza toccare il
                // salvataggio (nessuna nuova partita, nessun .vecchio: la misura non deve rovinare la partita vera).
                MisuraPrestazioni.AvviaSeRichiesta();
                AvvioMissione.Richiesta = MissioniDelGioco.IdIlBando;
                Comincia();
                return;
            }
            AggiornaContinua();
        }

        /// <summary>Rilegge il salvataggio e accende Continua solo se si legge (Ok o Migrato).</summary>
        public void AggiornaContinua()
        {
            if (attrezzi == null)
            {
                continua.SetEnabled(false);
                stato.Aggiorna(false);
                return;
            }
            salvataggio ??= new FileSalvataggio(FileSalvataggio.PercorsoPredefinito, attrezzi);
            stato.Aggiorna(salvataggio.Carica(out _));
            continua.SetEnabled(stato.ContinuaAttiva);
        }

        void Continua()
        {
            if (!stato.ContinuaAttiva) return;
            // Continua riprende la missione del salvataggio, se è ancora nell'elenco; se no riparte dalla prima.
            var id = salvataggio != null && salvataggio.Carica(out var dati) && dati != null ? dati.MissioneId : null;
            AvvioMissione.Richiesta = SceltaMissione.Scegli(null, id, MissioniDelGioco.Ordine);
            Comincia();
        }

        void NuovaPartita()
        {
            AggiornaContinua();
            var presente = salvataggio != null && File.Exists(salvataggio.Percorso);
            if (stato.NuovaPartita(presente))
            {
                Comincia();
                return;
            }
            conferma.style.display = DisplayStyle.Flex;
        }

        void Conferma()
        {
            if (!stato.Conferma()) return;
            conferma.style.display = DisplayStyle.None;
            salvataggio?.MettiDaParteVecchio();
            AvvioMissione.Richiesta = MissioniDelGioco.IdIlBando;
            Comincia();
        }

        void AnnullaConferma()
        {
            stato.Annulla();
            conferma.style.display = DisplayStyle.None;
        }

        void SuOpzioni() => opzioni?.Mostra();

        static void Comincia()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(NomeScenaGioco);
        }

        static void Esci()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
