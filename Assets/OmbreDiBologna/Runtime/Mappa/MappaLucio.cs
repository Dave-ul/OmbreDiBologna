using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace OmbreDiBologna
{
    /// <summary>
    /// La schermata della mappa, solo dove c'è una <see cref="MappaCitta"/> (Bologna 1506). La apre e la chiude
    /// <see cref="SchermateGioco"/>, che ferma il tempo e libera il cursore; qui c'è il disegno: la pianta antica di
    /// <see cref="DatiMappa"/>, la nebbia ricostruita dalle scoperte delle torri (rifatta a ogni osservazione), i nomi dei
    /// punti scoperti e il segno di Lucio girato come lui.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    [DisallowMultipleComponent]
    public sealed class MappaLucio : MonoBehaviour
    {
        const int LatoNebbia = 128;
        const int LatoTessitura = 512;

        [SerializeField] DatiMappa dati;
        [SerializeField] ConfigMappa config;
        [SerializeField] MappaCitta mappa;
        [SerializeField] ControlloreLucio lucio;
        [SerializeField] TaccuinoLucio taccuino;

        VisualElement radice;
        VisualElement cornice;
        VisualElement nebbia;
        VisualElement segni;
        Label segnoObiettivo;
        VisualElement segnoLucio;
        GestoreMissione gestoreMissione;
        Texture2D tessitura;
        float latoCornice;
        bool pronto;

        /// <summary>Chi possiede la schermata decide cosa fare quando si preme il pulsante del taccuino.</summary>
        public event Action TaccuinoRichiesto;

        public bool Aperta { get; private set; }
        public MappaCitta Citta => mappa;

        public void Imposta(DatiMappa dati, ConfigMappa config, MappaCitta mappa, ControlloreLucio lucio)
        {
            this.dati = dati;
            this.config = config;
            this.mappa = mappa;
            this.lucio = lucio;
        }

        void Start()
        {
            if (mappa == null) mappa = FindAnyObjectByType<MappaCitta>();
            if (lucio == null) lucio = FindAnyObjectByType<ControlloreLucio>();
            if (taccuino == null) taccuino = FindAnyObjectByType<TaccuinoLucio>();
            if (mappa == null || dati == null || dati.Pianta == null || config == null)
            {
                enabled = false;
                return;
            }
            var albero = GetComponent<UIDocument>().rootVisualElement;
            if (albero == null) return;
            radice = albero.Q("radice");
            cornice = albero.Q("cornice");
            nebbia = albero.Q("nebbia");
            segni = albero.Q("segni");
            segnoObiettivo = albero.Q<Label>("obiettivo");
            segnoLucio = albero.Q("lucio");
            if (radice == null || cornice == null || nebbia == null || segni == null) return;
            var pianta = albero.Q("pianta");
            if (pianta != null) pianta.style.backgroundImage = dati.Pianta;
            var voceTaccuino = albero.Q<Button>("taccuino");
            if (voceTaccuino != null)
            {
                voceTaccuino.clicked += () => TaccuinoRichiesto?.Invoke();
                voceTaccuino.style.display = taccuino != null ? DisplayStyle.Flex : DisplayStyle.None;
            }
            radice.RegisterCallback<GeometryChangedEvent>(_ => AdattaCornice());
            radice.style.display = DisplayStyle.None;
            pronto = true;
        }

        /// <summary>Accende la mappa e la ridisegna con quello che le torri hanno scoperto finora.</summary>
        public void Mostra()
        {
            if (!pronto) return;
            if (!Aperta)
            {
                Aperta = true;
                mappa.Osservata += SuOsservazione;
            }
            radice.style.display = DisplayStyle.Flex;
            AdattaCornice();
            AggiornaNebbia();
            AggiornaSegni();
            AggiornaSegnoObiettivo();
            AggiornaSegnoLucio();
        }

        public void Nascondi()
        {
            if (Aperta)
            {
                Aperta = false;
                mappa.Osservata -= SuOsservazione;
            }
            if (radice != null) radice.style.display = DisplayStyle.None;
        }

        void OnDisable() => Nascondi();

        void Update()
        {
            if (!Aperta) return;
            AggiornaSegnoObiettivo();
            AggiornaSegnoLucio();
        }

        /// <summary>Il segno dell'obiettivo attivo sulla pianta; nascosto quando l'obiettivo non ha un posto.</summary>
        void AggiornaSegnoObiettivo()
        {
            if (segnoObiettivo == null) return;
            if (gestoreMissione == null) gestoreMissione = UnityEngine.Object.FindAnyObjectByType<GestoreMissione>();
            if (gestoreMissione == null || !gestoreMissione.PosizioneObiettivo(out var posizione))
            {
                segnoObiettivo.style.display = DisplayStyle.None;
                return;
            }
            var uv = dati.Proiezione.InUv(new Vector2(posizione.x, posizione.z));
            segnoObiettivo.style.display = DisplayStyle.Flex;
            segnoObiettivo.style.left = Length.Percent(Mathf.Clamp(uv.x, 0.03f, 0.97f) * 100f);
            segnoObiettivo.style.top = Length.Percent((1f - Mathf.Clamp(uv.y, 0.03f, 0.97f)) * 100f);
        }

        void SuOsservazione(CimaTorre torre, IReadOnlyList<PuntoInteresse> nuovi)
        {
            if (!Aperta) return;
            AggiornaNebbia();
            AggiornaSegni();
        }

        /// <summary>La pianta sta nel quadrato più grande che entra nella finestra: le proporzioni non cambiano mai.</summary>
        void AdattaCornice()
        {
            if (radice == null || cornice == null) return;
            var larghezza = radice.resolvedStyle.width;
            var altezza = radice.resolvedStyle.height;
            if (larghezza <= 0f || altezza <= 0f) return;
            var lato = Mathf.Min(larghezza, altezza) * 0.78f;
            if (Mathf.Approximately(lato, latoCornice)) return;
            latoCornice = lato;
            cornice.style.width = lato;
            cornice.style.height = lato;
        }

        /// <summary>La nebbia delle zone non scoperte, rifatta dalle torri già osservate.</summary>
        void AggiornaNebbia()
        {
            var lato = config != null ? config.LatoNebbia : LatoNebbia;
            var sfumatura = config != null ? config.SfumaturaNebbia : 40f;
            var raggi = RaggiDelleTorri();
            var griglia = NebbiaMappa.DaScoperte(dati.Proiezione, lato, sfumatura, mappa.Scoperte, mappa.Punti, raggi);
            var latoTessitura = config != null ? config.LatoTessituraNebbia : LatoTessitura;
            var colore = config != null ? config.ColoreNebbia : (Color)new Color32(0xe8, 0xdc, 0xc0, 0xff);
            var opacita = config != null ? config.OpacitaNebbia : 0.88f;
            var pixel = TessituraNebbia.Crea(griglia, latoTessitura, latoTessitura, colore, opacita);
            if (tessitura == null || tessitura.width != latoTessitura)
            {
                if (tessitura != null) Destroy(tessitura);
                tessitura = new Texture2D(latoTessitura, latoTessitura, TextureFormat.RGBA32, false)
                {
                    name = "Nebbia della mappa",
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear,
                };
                nebbia.style.backgroundImage = tessitura;
            }
            tessitura.SetPixels32(pixel);
            tessitura.Apply();
        }

        /// <summary>Quanta parte della mappa è ancora sotto la nebbia (0-1): le prove la leggono prima e dopo una torre.</summary>
        public float FrazioneCoperta()
        {
            if (!pronto) return 1f;
            var griglia = NebbiaMappa.DaScoperte(dati.Proiezione, config.LatoNebbia, config.SfumaturaNebbia, mappa.Scoperte,
                mappa.Punti, RaggiDelleTorri());
            var coperte = 0;
            for (var y = 0; y < griglia.Lato; y++)
                for (var x = 0; x < griglia.Lato; x++)
                    if (griglia.Copertura(x, y) >= 0.5f) coperte++;
            return coperte / (float)(griglia.Lato * griglia.Lato);
        }

        /// <summary>Il raggio con cui ogni torre scopre: quello della sua cima, o quello della config se non c'è in scena.</summary>
        Dictionary<string, float> RaggiDelleTorri()
        {
            var raggi = new Dictionary<string, float>();
            var predefinito = config != null ? config.RaggioScoperta : 300f;
            foreach (var punto in mappa.Punti)
                if (punto.Tipo is TipoPunto.Torre or TipoPunto.Campanile or TipoPunto.Luogo) raggi[punto.Nome] = predefinito;
            foreach (var torre in TorreOsservazione.Attive)
            {
                if (torre == null) continue;
                var cima = torre.Cima;
                if (!string.IsNullOrEmpty(cima.Nome) && cima.Raggio > 0f) raggi[cima.Nome] = cima.Raggio;
            }
            return raggi;
        }

        void AggiornaSegni()
        {
            segni.Clear();
            var tipi = new Dictionary<string, TipoPunto>();
            var scoperti = new List<SegnoMappa>();
            foreach (var punto in mappa.Punti)
            {
                if (!mappa.Scoperte.PuntoScoperto(punto.Nome)) continue;
                tipi[punto.Nome] = punto.Tipo;
                scoperti.Add(new SegnoMappa(punto.Nome, dati.Proiezione.InUv(punto.Posizione), Priorita(punto.Tipo)));
            }
            var disposizione = new DisposizioneSegni(config);
            foreach (var posato in disposizione.Disponi(scoperti))
            {
                var segno = new Label(posato.Nome) { pickingMode = PickingMode.Ignore };
                segno.AddToClassList("segno");
                if (tipi.TryGetValue(posato.Nome, out var tipo)) segno.AddToClassList(ClasseDelTipo(tipo));
                var uv = new Vector2(disposizione.CentroInTela(posato.Nome, posato.Uv.x), posato.Uv.y);
                Posiziona(segno, uv, posato.Riga);
                segni.Add(segno);
            }
            // I luoghi del taccuino scoperti hanno il loro rombo d'inchiostro, senza nome: il nome è nella scheda.
            if (taccuino == null) return;
            foreach (var centro in SegniTaccuino.DaMostrare(taccuino.Posti, taccuino.HaScoperto))
            {
                var rombo = new VisualElement { pickingMode = PickingMode.Ignore };
                rombo.AddToClassList("segno--taccuino");
                Posiziona(rombo, dati.Proiezione.InUv(centro), 0);
                segni.Add(rombo);
            }
        }

        /// <summary>Torri e campanili prima, poi i luoghi, poi le porte: a parità di posto vince il nome che conta di più.</summary>
        static int Priorita(TipoPunto tipo) => tipo switch
        {
            TipoPunto.Torre or TipoPunto.Campanile => 0,
            TipoPunto.Luogo => 1,
            TipoPunto.Porta or TipoPunto.Torresotto => 2,
            _ => 3,
        };

        static string ClasseDelTipo(TipoPunto tipo) => tipo switch
        {
            TipoPunto.Porta or TipoPunto.Torresotto => "segno--porta",
            TipoPunto.Torre or TipoPunto.Campanile => "segno--torre",
            _ => "segno--luogo",
        };

        void AggiornaSegnoLucio()
        {
            if (segnoLucio == null || lucio == null) return;
            var posizione = lucio.transform.position;
            Posiziona(segnoLucio, dati.Proiezione.InUv(new Vector2(posizione.x, posizione.z)), 0);
            segnoLucio.style.rotate = new Rotate(Angle.Degrees(lucio.transform.eulerAngles.y));
        }

        /// <summary>
        /// Mette un segno sulla pianta: la posizione del mondo diventa uv, quindi percentuale del riquadro, e ogni fila di nomi
        /// scende di un poco per non finire addosso a quella sopra.
        /// </summary>
        void Posiziona(VisualElement segno, Vector2 uv, int riga)
        {
            segno.style.left = Length.Percent(Mathf.Clamp01(uv.x) * 100f);
            segno.style.top = Length.Percent((1f - Mathf.Clamp01(uv.y)) * 100f + config.SfalsamentoSegni * riga * 100f);
        }
    }
}
