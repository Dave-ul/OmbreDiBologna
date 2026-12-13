using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace OmbreDiBologna
{
    /// <summary>
    /// I titoli di coda dopo l'epilogo: il testo finale compare da solo, centrato, si dissolve, e poi i crediti scorrono dal
    /// basso. Esc o E durante il testo passa ai crediti, durante i crediti salta al menu principale; anche la fine dello
    /// scorrimento ci porta. Il gioco resta fermo (timeScale zero) e le fasi usano il tempo non scalato, così non dipendono
    /// dal rallentamento.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    [DisallowMultipleComponent]
    public sealed class TitoliCoda : MonoBehaviour
    {
        [SerializeField] TextAsset crediti;
        [SerializeField] string scenaMenu = AvvioMissione.ScenaMenu;
        [SerializeField, Min(0.5f)] float secondiTestoFinale = FasiTitoli.SecondiTestoPredefiniti;
        [SerializeField, Min(0f)] float dissolvenzaTestoFinale = FasiTitoli.DissolvenzaPredefinita;

        readonly System.Collections.Generic.List<Label> righe = new();
        VisualElement albero;
        VisualElement radice;
        VisualElement finestra;
        VisualElement scorrimento;
        Label finale;
        Scorrimento avanzamento;
        FasiTitoli fasi = new();
        bool inCorso;
        bool creditiAperti;
        float tempo;

        /// <summary>Il testo dei crediti da mostrare (copiato da Docs/crediti.md dal builder).</summary>
        public void Imposta(TextAsset crediti) => this.crediti = crediti;

        /// <summary>I tempi delle fasi, dalle costanti di <see cref="ConfigEpilogo"/>.</summary>
        public void ImpostaTempi(float secondi, float dissolvenza)
        {
            secondiTestoFinale = Mathf.Max(0.5f, secondi);
            dissolvenzaTestoFinale = Mathf.Max(0f, dissolvenza);
        }

        /// <summary>Secondi in cui il testo finale resta da solo, per le prove e le foto.</summary>
        public float SecondiTestoFinale => fasi.SecondiTesto;

        /// <summary>Secondi della dissolvenza del testo finale.</summary>
        public float DissolvenzaTestoFinale => fasi.Dissolvenza;

        /// <summary>Se i titoli stanno andando, per le prove.</summary>
        public bool InCorso => inCorso;

        /// <summary>Se siamo già ai crediti (il testo finale è sparito).</summary>
        public bool CreditiAperti => creditiAperti;

        void Awake()
        {
            albero = GetComponent<UIDocument>().rootVisualElement;
            if (albero != null) albero.style.display = DisplayStyle.None;
        }

        void OnDisable()
        {
            if (inCorso) Time.timeScale = 1f;
            inCorso = false;
            creditiAperti = false;
        }

        /// <summary>Mostra il testo finale da solo e poi fa partire i titoli.</summary>
        public void Apri(string testoFinale)
        {
            if (!Prepara()) return;
            fasi = new FasiTitoli(secondiTestoFinale, dissolvenzaTestoFinale);
            finale.text = testoFinale ?? "";
            CostruisciRighe();
            // In Awake si nasconde la radice intera: mostrare solo #titoli lascerebbe i titoli invisibili.
            if (albero != null) albero.style.display = DisplayStyle.Flex;
            radice.style.display = DisplayStyle.Flex;
            // Il testo sta da solo, centrato; la finestra dei crediti resta misurata ma nascosta finché non tocca a lei.
            finale.style.display = DisplayStyle.Flex;
            finale.style.opacity = fasi.OpacitaTesto(0f);
            finestra.style.visibility = Visibility.Hidden;
            scorrimento.style.translate = new Translate(0f, 0f);
            tempo = 0f;
            creditiAperti = false;
            inCorso = true;
            Time.timeScale = 0f;
        }

        void Update()
        {
            if (!inCorso) return;
            tempo += Time.unscaledDeltaTime;
            var altezza = finestra.resolvedStyle.height;
            if (float.IsNaN(altezza) || altezza < 0f) altezza = 0f;
            var fase = fasi.Fase(tempo, avanzamento != null && altezza > 0f &&
                                              avanzamento.Finito(fasi.SecondiCrediti(tempo), altezza));

            if (TastoEsci())
            {
                if (fase == FaseTitoli.TestoFinale) PassaAiCrediti(true);
                else Chiudi();
                return;
            }

            if (fase == FaseTitoli.TestoFinale)
            {
                finale.style.opacity = fasi.OpacitaTesto(tempo);
                return;
            }
            if (!creditiAperti) PassaAiCrediti(false);
            if (altezza <= 0f) return;
            var scorso = avanzamento.Posizione(fasi.SecondiCrediti(tempo));
            scorrimento.style.translate = new Translate(0f, Mathf.Max(0f, altezza - scorso));
            if (fase == FaseTitoli.Fine) Chiudi();
        }

        static bool TastoEsci()
        {
            var tastiera = Keyboard.current;
            return tastiera != null && (tastiera.escapeKey.wasPressedThisFrame || tastiera.eKey.wasPressedThisFrame);
        }

        /// <summary>Toglie il testo finale e fa salire i crediti, dal fondo se si salta il testo.</summary>
        void PassaAiCrediti(bool saltaIlTesto)
        {
            creditiAperti = true;
            // Saltando, i crediti ripartono dal principio: il tempo del testo si chiude qui.
            if (saltaIlTesto) tempo = fasi.InizioCrediti;
            finale.style.opacity = 0f;
            finale.style.display = DisplayStyle.None;
            finestra.style.visibility = Visibility.Visible;
            var altezza = finestra.resolvedStyle.height;
            scorrimento.style.translate = new Translate(0f, float.IsNaN(altezza) || altezza < 0f ? 0f : altezza);
        }

        /// <summary>Torna al menu principale; il salvataggio è già sull'epilogo, quindi Continua lo rigioca.</summary>
        public void Chiudi()
        {
            if (!inCorso) return;
            inCorso = false;
            Time.timeScale = 1f;
            SchermataCaricamento.Carica(scenaMenu);
        }

        bool Prepara()
        {
            albero = GetComponent<UIDocument>().rootVisualElement;
            if (albero == null) return false;
            radice = albero.Q("titoli");
            finestra = albero.Q("finestra-titoli");
            scorrimento = albero.Q("scorrimento-titoli");
            finale = albero.Q<Label>("testo-finale");
            return radice != null && finestra != null && scorrimento != null && finale != null;
        }

        void CostruisciRighe()
        {
            scorrimento.Clear();
            righe.Clear();
            var testo = crediti != null ? crediti.text : "";
            var elenco = TitoliDiCoda.Righe(testo);
            foreach (var riga in elenco)
            {
                var etichetta = new Label(riga.Testo) { pickingMode = PickingMode.Ignore };
                etichetta.AddToClassList(Classe(riga.Tipo));
                scorrimento.Add(etichetta);
                righe.Add(etichetta);
            }
            avanzamento = new Scorrimento(elenco);
        }

        static string Classe(TipoRigaTitoli tipo) => tipo switch
        {
            TipoRigaTitoli.Titolo => "titolo-crediti",
            TipoRigaTitoli.Sottotitolo => "sottotitolo-crediti",
            _ => "voce-crediti",
        };
    }
}
