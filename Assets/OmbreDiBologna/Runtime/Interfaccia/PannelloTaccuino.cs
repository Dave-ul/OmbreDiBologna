using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace OmbreDiBologna
{
    /// <summary>
    /// La schermata del taccuino: a sinistra i luoghi (quelli non ancora visitati senza nome), a destra la scheda con l'epoca
    /// della data in corso, i fatti con le fonti, cosa se ne vede oggi e cosa è inventato. I testi vengono da
    /// <see cref="TestiTaccuino"/>; qui ci sono solo gli elementi. Aperta e chiusa da <see cref="SchermateGioco"/>.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    [DisallowMultipleComponent]
    public sealed class PannelloTaccuino : MonoBehaviour
    {
        [SerializeField] TaccuinoLucio taccuino;

        readonly List<Button> voci = new();
        VisualElement radice;
        ScrollView elenco;
        ScrollView scheda;
        string scelta = "";
        bool pronto;

        /// <summary>Chi possiede la schermata decide cosa fare quando si preme Indietro.</summary>
        public event Action IndietroRichiesto;

        public bool Aperta { get; private set; }

        /// <summary>L'id del luogo che la scheda sta mostrando (vuoto se non ce n'è).</summary>
        public string SchedaMostrata { get; private set; } = "";

        public void Imposta(TaccuinoLucio taccuino) => this.taccuino = taccuino;

        void Start()
        {
            if (taccuino == null) taccuino = FindAnyObjectByType<TaccuinoLucio>();
            var albero = GetComponent<UIDocument>().rootVisualElement;
            if (albero == null) return;
            radice = albero.Q("radice");
            elenco = albero.Q<ScrollView>("elenco");
            scheda = albero.Q<ScrollView>("scheda");
            var indietro = albero.Q<Button>("indietro");
            if (radice == null || elenco == null || scheda == null || indietro == null)
            {
                enabled = false;
                return;
            }
            elenco.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scheda.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            indietro.clicked += () => IndietroRichiesto?.Invoke();
            Nascondi();
            pronto = true;
        }

        public void Mostra()
        {
            if (!pronto) return;
            Aperta = true;
            radice.style.display = DisplayStyle.Flex;
            Riempi();
        }

        public void Nascondi()
        {
            Aperta = false;
            if (radice != null) radice.style.display = DisplayStyle.None;
        }

        /// <summary>
        /// Mostra la scheda di quel luogo e la segna nell'elenco; con un id che non c'è torna falso. Lo usano le prove, dopo
        /// <see cref="TaccuinoLucio.Scopri"/>.
        /// </summary>
        public bool MostraScheda(string id)
        {
            if (taccuino == null || string.IsNullOrWhiteSpace(id) || taccuino.Scheda(id) == null) return false;
            scelta = id.Trim();
            if (!pronto || !Aperta) return true;
            SegnaScelta();
            DisegnaScheda();
            return true;
        }

        void Riempi()
        {
            RiempiElenco();
            if (string.IsNullOrEmpty(scelta) || taccuino == null || taccuino.Scheda(scelta) == null)
                scelta = PrimaScoperta() ?? PrimaVoce();
            SegnaScelta();
            DisegnaScheda();
        }

        void RiempiElenco()
        {
            elenco.Clear();
            voci.Clear();
            if (taccuino == null) return;
            var testi = TestiTaccuino.Voci(taccuino.Schede, taccuino.HaScoperto);
            foreach (var voce in testi)
            {
                var id = voce.Id;
                var bottone = new Button(() => Seleziona(id)) { text = voce.Testo };
                bottone.AddToClassList("voce-taccuino");
                if (!voce.Scoperto) bottone.AddToClassList("voce-taccuino--non-scoperta");
                elenco.Add(bottone);
                voci.Add(bottone);
            }
        }

        void Seleziona(string id)
        {
            scelta = id;
            SegnaScelta();
            DisegnaScheda();
        }

        void SegnaScelta()
        {
            if (taccuino == null) return;
            var testi = TestiTaccuino.Voci(taccuino.Schede, taccuino.HaScoperto);
            for (var i = 0; i < voci.Count && i < testi.Count; i++)
                voci[i].EnableInClassList("voce-taccuino--scelta", testi[i].Id == scelta);
        }

        void DisegnaScheda()
        {
            scheda.Clear();
            SchedaMostrata = "";
            if (taccuino == null)
            {
                scheda.Add(Testo("Nessun luogo nel taccuino.", "scheda-vuota"));
                return;
            }
            var luogo = taccuino.Scheda(scelta);
            if (luogo == null)
            {
                scheda.Add(Testo("Scegli un luogo dall'elenco.", "scheda-vuota"));
                return;
            }
            if (!taccuino.HaScoperto(luogo.Id))
            {
                scheda.Add(Testo(TestiTaccuino.NonScoperto, "scheda-vuota"));
                return;
            }
            var mostrata = TestiTaccuino.Componi(luogo, DataCorrente());
            SchedaMostrata = luogo.Id;
            scheda.Add(Titolo(mostrata.Nome, "scheda-nome"));
            if (!string.IsNullOrEmpty(mostrata.Epoca))
            {
                scheda.Add(Sezione("Com'era"));
                scheda.Add(Testo(mostrata.Epoca, "scheda-epoca"));
            }
            if (mostrata.Fatti.Count > 0)
            {
                scheda.Add(Sezione("Fatti"));
                foreach (var fatto in mostrata.Fatti) scheda.Add(Testo(fatto, "scheda-testo"));
            }
            scheda.Add(Sezione("Oggi a Bologna"));
            scheda.Add(Testo(mostrata.Oggi, "scheda-testo"));
            scheda.Add(Sezione("Nel gioco è inventato"));
            scheda.Add(Testo(mostrata.Inventato, "scheda-testo"));
            if (mostrata.Fonti.Count > 0)
            {
                scheda.Add(Sezione("Fonti"));
                scheda.Add(Testo(string.Join(" · ", mostrata.Fonti), "scheda-fonti"));
            }
        }

        static DataStorica DataCorrente()
        {
            var calendario = CalendarioCitta.Corrente;
            if (calendario == null) calendario = FindAnyObjectByType<CalendarioCitta>();
            return calendario != null ? calendario.Data : Missioni.Di(1).Data;
        }

        string PrimaScoperta()
        {
            foreach (var voce in TestiTaccuino.Voci(taccuino.Schede, taccuino.HaScoperto))
                if (voce.Scoperto) return voce.Id;
            return null;
        }

        string PrimaVoce()
        {
            foreach (var voce in TestiTaccuino.Voci(taccuino.Schede, taccuino.HaScoperto)) return voce.Id;
            return "";
        }

        static Label Titolo(string testo, string classe)
        {
            var etichetta = new Label(testo) { pickingMode = PickingMode.Ignore };
            etichetta.AddToClassList(classe);
            return etichetta;
        }

        static Label Sezione(string testo)
        {
            var etichetta = new Label(testo.ToUpperInvariant()) { pickingMode = PickingMode.Ignore };
            etichetta.AddToClassList("scheda-sezione");
            return etichetta;
        }

        static Label Testo(string testo, string classe)
        {
            var etichetta = new Label(testo ?? "") { pickingMode = PickingMode.Ignore };
            etichetta.AddToClassList(classe);
            return etichetta;
        }
    }
}
