using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace OmbreDiBologna
{
    /// <summary>
    /// La schermata di caricamento in gioco: un velo di carta con il titolo, una barra sottile e la riga che dice cosa
    /// succede. <see cref="Carica"/> è il modo con cui le scene si passano il gioco: prende l'istanza della scena attuale,
    /// se la porta dietro (<c>DontDestroyOnLoad</c>), carica in modo asincrono e si distrugge quando la scena nuova ha
    /// fatto il primo fotogramma (il <see cref="CaricatoreQuartieri"/> apre i quartieri nel suo Awake: la schermata copre
    /// quel fotogramma). Se l'istanza non c'è — scene di prova, batchmode — carica di colpo come si faceva prima.
    /// </summary>
    [DefaultExecutionOrder(OrdinamentoEsecuzione)]
    public sealed class SchermataCaricamento : MonoBehaviour
    {
        /// <summary>Sopra ogni altro documento: pausa, comandi, taccuino.</summary>
        public const int OrdinamentoDisegno = 100;

        /// <summary>Il primo di tutti: deve leggere la richiesta di caricamento prima delle guardie e di Lucio.</summary>
        public const int OrdinamentoEsecuzione = -200;

        /// <summary>Quanti fotogrammi la barra resta piena sulla scena nuova prima che la schermata sparisca.</summary>
        const int FotogrammiPrimaDiSparire = 2;

        static SchermataCaricamento istanza;

        VisualElement radice;
        VisualElement barra;
        Label testo;
        AsyncOperation operazione;
        string scenaInCorso;
        bool inCorso;
        int fotogrammi;

        /// <summary>
        /// Carica la scena con la barra, se in scena c'è una <see cref="SchermataCaricamento"/>; torna vero se il
        /// caricamento è asincrono. Senza istanza carica di colpo e torna falso.
        /// </summary>
        public static bool Carica(string scena)
        {
            if (istanza == null || !istanza.isActiveAndEnabled || istanza.inCorso)
            {
                SceneManager.LoadScene(scena);
                return false;
            }
            istanza.Avvia(scena);
            return true;
        }

        void Awake()
        {
            istanza = this;
            Prepara();
        }

        void OnDestroy()
        {
            // L'istanza della scena nuova prende il posto di questa: qui si toglie il riferimento solo se è ancora nostro.
            if (istanza == this) istanza = null;
        }

        void Update()
        {
            if (!inCorso || operazione == null) return;
            if (!operazione.isDone)
            {
                Disegna(operazione.progress, FaseCaricamento.Lettura);
                return;
            }
            // La scena nuova c'è e ha già aperto i quartieri: si resta un fotogramma per farla disegnare, poi si sparisce.
            fotogrammi++;
            Disegna(1f, fotogrammi <= 1 ? FaseCaricamento.Attivazione : FaseCaricamento.Quartieri);
            if (fotogrammi < FotogrammiPrimaDiSparire) return;
            inCorso = false;
            operazione = null;
            Nascondi();
            Destroy(gameObject);
        }

        void Avvia(string scena)
        {
            if (!Prepara())
            {
                SceneManager.LoadScene(scena);
                return;
            }
            inCorso = true;
            fotogrammi = 0;
            scenaInCorso = scena;
            DontDestroyOnLoad(gameObject);
            Mostra();
            Disegna(0f, FaseCaricamento.Lettura);
            operazione = SceneManager.LoadSceneAsync(scena, LoadSceneMode.Single);
            if (operazione != null) return;
            // Niente caricamento asincrono (non dovrebbe succedere): si torna al modo sincrono, senza lasciare il velo.
            inCorso = false;
            Nascondi();
            SceneManager.LoadScene(scena);
        }

        /// <summary>Trova il velo, la barra e la riga nell'albero del documento; vero se ci sono.</summary>
        bool Prepara()
        {
            if (radice != null) return true;
            var documento = GetComponent<UIDocument>();
            var albero = documento != null ? documento.rootVisualElement : null;
            if (albero == null) return false;
            radice = albero.Q<VisualElement>("radice") ?? albero;
            barra = albero.Q<VisualElement>("barra");
            testo = albero.Q<Label>("testo");
            Nascondi();
            return true;
        }

        void Disegna(float progresso, FaseCaricamento fase)
        {
            if (barra != null) barra.style.width = Length.Percent(AvanzamentoCaricamento.Percentuale(progresso, fase));
            if (testo != null) testo.text = AvanzamentoCaricamento.Testo(scenaInCorso, progresso, fase);
        }

        void Mostra()
        {
            if (radice != null) radice.style.display = DisplayStyle.Flex;
        }

        void Nascondi()
        {
            if (radice != null) radice.style.display = DisplayStyle.None;
        }
    }
}
