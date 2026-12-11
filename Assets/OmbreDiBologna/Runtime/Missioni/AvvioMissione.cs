using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OmbreDiBologna
{
    /// <summary>Un allestimento della scena comune: la missione, la sua radice e dove parte Lucio.</summary>
    [Serializable]
    public sealed class AllestimentoMissione
    {
        public Missione Missione;
        public Transform Radice;
        public Vector3 Partenza;
        public float Imbardata;
    }

    /// <summary>
    /// All'avvio di Bologna 1506 sceglie la missione (riga di comando, poi parametro dell'indirizzo nel browser, poi menu,
    /// poi salvataggio, altrimenti la prima),
    /// accende solo il suo allestimento, porta Lucio al punto di partenza e l'orologio all'ora della missione. A missione
    /// riuscita salva la successiva all'indice zero e ricarica la scena; dopo l'ultima resta lì.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    public sealed class AvvioMissione : MonoBehaviour
    {
        public const string ArgomentoMissione = "-missione";
        public const string ScenaMenu = "MenuPrincipale";

        [SerializeField] List<AllestimentoMissione> allestimenti = new();
        [SerializeField] ConfigMissioni config;

        /// <summary>L'id chiesto dal menu (nuova partita o continua); resta fra un caricamento e l'altro.</summary>
        public static string Richiesta;

        /// <summary>
        /// La missione della riga di comando vale solo per il primo caricamento: dopo il passaggio alla successiva la scena
        /// si ricarica, e quell'argomento non deve riportare indietro alla missione appena finita.
        /// </summary>
        static bool rigaDiComandoUsata;

        string id;
        GestoreMissione gestore;
        bool passaggio;
        bool fineMostrata;
        float attesaPassaggio;
        string successivaPassaggio;

        public string Id => id;

        public void Imposta(IEnumerable<AllestimentoMissione> elenco, ConfigMissioni configMissioni)
        {
            allestimenti = elenco != null ? new List<AllestimentoMissione>(elenco) : new List<AllestimentoMissione>();
            config = configMissioni;
        }

        void Start()
        {
            id = SceltaMissione.Scegli(RichiestaIniziale(), DalSalvataggio(), MissioniDelGioco.Ordine);
            foreach (var allestimento in allestimenti)
                if (allestimento != null && allestimento.Radice != null)
                    allestimento.Radice.gameObject.SetActive(allestimento.Missione != null && allestimento.Missione.Id == id);
            var attivo = AllestimentoDi(id);
            var lucio = FindAnyObjectByType<ControlloreLucio>();
            if (lucio != null && attivo != null)
            {
                var partenza = attivo.Partenza;
                if ((lucio.transform.position - partenza).sqrMagnitude > 0.01f) lucio.PortaA(partenza, attivo.Imbardata);
                else lucio.transform.rotation = Quaternion.Euler(0f, attivo.Imbardata, 0f);
            }
            if (attivo != null && attivo.Missione != null)
            {
                // Il cielo deve stare nel giorno della missione, non in quello della prima: il 5 maggio alle 18 il sole è ancora alto.
                if (!attivo.Missione.Giorno.Vuota && CalendarioCitta.Corrente != null)
                    CalendarioCitta.Corrente.Imposta(attivo.Missione.Giorno);
                var ciclo = FindAnyObjectByType<CicloGiornoNotte>();
                if (ciclo != null) ciclo.PortaAllOra(attivo.Missione.OraDelGiorno);
            }
            gestore = attivo?.Radice != null ? attivo.Radice.GetComponentInChildren<GestoreMissione>(true) : null;
            if (gestore != null) gestore.MissioneRiuscita += SuRiuscita;
        }

        void OnDestroy()
        {
            if (gestore != null) gestore.MissioneRiuscita -= SuRiuscita;
        }

        void SuRiuscita()
        {
            if (passaggio) return;
            passaggio = true;
            successivaPassaggio = MissioniDelGioco.Successiva(id);
            // La battuta del conto di Nerina resta almeno quanto la sua durata: il ricaricamento non la taglia.
            attesaPassaggio = gestore != null && gestore.SecondiRiuscita > 0f
                ? gestore.SecondiRiuscita
                : config != null ? config.DurataMessaggio : 4f;
        }

        void Update()
        {
            if (attesaPassaggio <= 0f || fineMostrata) return;
            attesaPassaggio -= Time.deltaTime;
            if (attesaPassaggio > 0f) return;
            if (!string.IsNullOrEmpty(successivaPassaggio))
            {
                if (Salva(successivaPassaggio))
                {
                    Richiesta = successivaPassaggio;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                }
                else Debug.LogWarning("AvvioMissione: salvataggio della successiva fallito");
                return;
            }
            FineDelGioco();
        }

        /// <summary>
        /// Dopo l'epilogo non c'è una missione successiva: partono i titoli di coda. Il salvataggio resta sull'epilogo a
        /// indice zero, così Continua lo rigioca dal principio.
        /// </summary>
        void FineDelGioco()
        {
            fineMostrata = true;
            Salva(id);
            var coda = FindAnyObjectByType<TitoliCoda>(FindObjectsInactive.Include);
            if (coda != null)
            {
                coda.Apri(gestore != null ? gestore.TestoFinaleEpilogo : "");
                return;
            }
            Debug.LogWarning("AvvioMissione: mancano i titoli di coda, torno al menu.");
            SceneManager.LoadScene(ScenaMenu);
        }

        bool Salva(string successiva)
        {
            var salvataggio = gestore != null ? gestore.Salvataggio : null;
            if (salvataggio == null) return false;
            if (!salvataggio.Carica(out var dati) || dati == null) dati = new DatiSalvataggio();
            dati.MissioneId = successiva;
            dati.IndiceObiettivo = 0;
            try
            {
                salvataggio.Salva(dati);
                return true;
            }
            catch (Exception errore)
            {
                Debug.LogWarning($"Missione successiva non salvata: {errore.Message}");
                return false;
            }
        }

        AllestimentoMissione AllestimentoDi(string missioneId)
        {
            foreach (var allestimento in allestimenti)
                if (allestimento != null && allestimento.Missione != null && allestimento.Missione.Id == missioneId)
                    return allestimento;
            return null;
        }

        string DalSalvataggio()
        {
            var salvataggio = PrimoGestore()?.Salvataggio;
            if (salvataggio == null) return null;
            return salvataggio.Carica(out var dati) && dati != null ? dati.MissioneId : null;
        }

        GestoreMissione PrimoGestore()
        {
            foreach (var allestimento in allestimenti)
            {
                if (allestimento == null || allestimento.Radice == null) continue;
                var trovato = allestimento.Radice.GetComponentInChildren<GestoreMissione>(true);
                if (trovato != null) return trovato;
            }
            return FindAnyObjectByType<GestoreMissione>(FindObjectsInactive.Include);
        }

        /// <summary>
        /// La missione chiesta da fuori: prima la riga di comando, poi <c>?missione=&lt;id&gt;</c> nell'indirizzo della
        /// pagina (nel browser non c'è una riga di comando, e vale una volta sola: dopo il passaggio alla successiva la
        /// scena si ricarica con lo stesso indirizzo), poi quella scelta dal menu.
        /// </summary>
        static string RichiestaIniziale()
        {
            if (!rigaDiComandoUsata)
            {
                rigaDiComandoUsata = true;
                var daRiga = RichiestaDaRigaDiComando();
                if (!string.IsNullOrWhiteSpace(daRiga)) return daRiga;
            }
            return RichiestaUrl.MissioneIniziale(Application.absoluteURL) ?? Richiesta;
        }

        static string RichiestaDaRigaDiComando()
        {
            var argomenti = Environment.GetCommandLineArgs();
            foreach (var argomento in argomenti)
                if (argomento.StartsWith(ArgomentoMissione + ":", StringComparison.Ordinal))
                    return argomento[(ArgomentoMissione.Length + 1)..];
            var i = Array.IndexOf(argomenti, ArgomentoMissione);
            return i >= 0 && i + 1 < argomenti.Length ? argomenti[i + 1] : null;
        }
    }
}
