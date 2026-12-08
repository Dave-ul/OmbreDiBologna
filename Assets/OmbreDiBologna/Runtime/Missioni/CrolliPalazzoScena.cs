using System;
using UnityEngine;

namespace OmbreDiBologna
{
    /// <summary>
    /// Un tratto del palazzo in scena: il gruppo "Intatto", quello "Macerie" (con i collider che chiudono il passaggio) e la
    /// polvere, con l'istante e il volume che vengono dalla logica pura <see cref="CrolliPalazzo"/>.
    /// </summary>
    [Serializable]
    public sealed class TrattoCrolloScena
    {
        public string Nome;
        public float Istante;
        public float Preavviso;
        public Vector3 Centro;
        public Vector3 MezzaEstensione;
        public Transform Intatto;
        public Transform Macerie;
        public ParticleSystem Polvere;
    }

    /// <summary>
    /// Fa crollare i tratti del palazzo: durante il preavviso il muro trema e alza polvere, al crollo il gruppo "Intatto"
    /// lascia il posto a quello "Macerie", parte il tonfo e chi sta nel volume prende <see cref="ConfigGuasto.DannoDaCrollo"/>.
    /// Tutto il resto (istanti, volumi, danno) è nella logica pura.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CrolliPalazzoScena : MonoBehaviour
    {
        [SerializeField] ConfigGuasto config;
        [SerializeField] BancaAudio banca;
        [SerializeField] TrattoCrolloScena[] tratti = Array.Empty<TrattoCrolloScena>();

        CrolliPalazzo crolli;
        TrattoCrollo[] puri = Array.Empty<TrattoCrollo>();
        Vector3[] baseIntatti = Array.Empty<Vector3>();
        bool[] preavvisati = Array.Empty<bool>();
        bool[] crollati = Array.Empty<bool>();
        bool[] colpiti = Array.Empty<bool>();
        ControlloreLucio lucio;
        AudioSource voce;
        float tempo;
        float ultimoPasso;

        /// <summary>Quanti tratti hanno crollato addosso a Lucio (per le prove).</summary>
        public int Dannati { get; private set; }

        /// <summary>Quanti tratti sono già caduti (per le foto delle macerie).</summary>
        public int Crollati
        {
            get
            {
                var quanti = 0;
                foreach (var caduto in crollati)
                    if (caduto) quanti++;
                return quanti;
            }
        }

        public void Imposta(ConfigGuasto config, BancaAudio banca, TrattoCrolloScena[] tratti)
        {
            this.config = config;
            this.banca = banca;
            this.tratti = tratti ?? Array.Empty<TrattoCrolloScena>();
            Prepara();
        }

        void Awake() => Prepara();

        void Prepara()
        {
            if (config == null) return;
            crolli = new CrolliPalazzo(config);
            puri = new TrattoCrollo[tratti.Length];
            baseIntatti = new Vector3[tratti.Length];
            preavvisati = new bool[tratti.Length];
            crollati = new bool[tratti.Length];
            colpiti = new bool[tratti.Length];
            for (var i = 0; i < tratti.Length; i++)
            {
                var tratto = tratti[i];
                if (tratto == null) continue;
                puri[i] = new TrattoCrollo(tratto.Nome, tratto.Istante, tratto.Preavviso, tratto.Centro,
                    tratto.MezzaEstensione);
                crolli.Aggiungi(puri[i]);
                baseIntatti[i] = tratto.Intatto != null ? tratto.Intatto.localPosition : Vector3.zero;
            }
        }

        void Start()
        {
            lucio = FindAnyObjectByType<ControlloreLucio>();
            foreach (var tratto in tratti)
                if (tratto != null && tratto.Macerie != null) tratto.Macerie.gameObject.SetActive(false);
            if (banca == null) return;
            voce = gameObject.AddComponent<AudioSource>();
            voce.playOnAwake = false;
            voce.spatialBlend = 1f;
            voce.rolloffMode = AudioRolloffMode.Linear;
            voce.minDistance = 4f;
            voce.maxDistance = 60f;
        }

        void Update()
        {
            if (crolli == null) return;
            tempo += Time.deltaTime;
            for (var i = 0; i < tratti.Length; i++)
            {
                if (tratti[i] == null) continue;
                var stato = crolli.StatoDi(puri[i], tempo);
                if (stato == StatoTratto.Preavviso) Trema(i);
                if (stato == StatoTratto.Crollato) Crolla(i);
            }
            Colpisci();
            ultimoPasso = tempo;
        }

        /// <summary>Il muro oscilla di poco e la polvere comincia a salire.</summary>
        void Trema(int indice)
        {
            var tratto = tratti[indice];
            if (tratto.Intatto == null) return;
            var ampiezza = config != null ? config.Tremore : 0f;
            tratto.Intatto.localPosition = baseIntatti[indice] + UnityEngine.Random.insideUnitSphere * ampiezza;
            if (tratto.Polvere != null && !preavvisati[indice])
            {
                preavvisati[indice] = true;
                tratto.Polvere.Emit(config != null ? Mathf.Max(1, config.ParticellePolvere / 3) : 6);
            }
        }

        void Crolla(int indice)
        {
            if (crollati[indice]) return;
            crollati[indice] = true;
            var tratto = tratti[indice];
            if (tratto.Intatto != null) tratto.Intatto.gameObject.SetActive(false);
            if (tratto.Macerie != null) tratto.Macerie.gameObject.SetActive(true);
            if (tratto.Polvere != null)
            {
                tratto.Polvere.transform.position = tratto.Centro + Vector3.up * tratto.MezzaEstensione.y * 0.5f;
                tratto.Polvere.Emit(config != null ? config.ParticellePolvere : 16);
            }
            if (voce != null && banca != null && banca.CadutaCorpo != null)
                voce.PlayOneShot(banca.CadutaCorpo, 1f);
        }

        /// <summary>Chi è dentro il volume di un tratto che è appena crollato prende il danno, una volta sola per tratto.</summary>
        void Colpisci()
        {
            if (lucio == null || config == null) return;
            var piedi = lucio.transform.position;
            for (var i = 0; i < tratti.Length; i++)
            {
                if (tratti[i] == null || colpiti[i] || puri[i].Istante <= ultimoPasso || puri[i].Istante > tempo) continue;
                if (!puri[i].Contiene(piedi)) continue;
                colpiti[i] = true;
                Dannati++;
                lucio.Ferisci(config.DannoDaCrollo);
                Debug.Log($"[Guasto] il tratto {tratti[i].Nome} crolla addosso a Lucio: -{config.DannoDaCrollo} di salute");
            }
        }
    }
}
