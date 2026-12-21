using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OmbreDiBologna
{
    /// <summary>
    /// La neve sui tetti: al cambio di data di <see cref="CalendarioCitta"/> e all'arrivo di un quartiere additivo scambia
    /// il materiale dei coppi con quello innevato nei renderer, avanti e indietro, con sharedMaterials e senza copie.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NeveCitta : MonoBehaviour
    {
        [SerializeField] Material coppi;
        [SerializeField] Material coppiNeve;
        [SerializeField] Material orto;
        [SerializeField] Material ortoNeve;
        /// <summary>Testo di Dati/neve-1506.tsv, scritto dal builder: nella build quel file non c'è.</summary>
        [SerializeField, HideInInspector] string periodi = string.Empty;
        [SerializeField] bool attiva;
        /// <summary>Tinte della neve a terra: terra chiara, selciato un poco più chiaro e freddo (piazze e suolo la stessa).</summary>
        static readonly Color TintaTerra = new(1.9f, 1.95f, 2.05f, 1f);
        static readonly Color TintaSelciato = new(1.25f, 1.3f, 1.4f, 1f);
        static readonly int ColoreBase = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock blocco;
        List<IntervalloNeve> intervalli;

        public bool Attiva => attiva;

        public void Imposta(Material coppi, Material coppiNeve, Material orto = null, Material ortoNeve = null)
        {
            this.coppi = coppi;
            this.coppiNeve = coppiNeve;
            this.orto = orto;
            this.ortoNeve = ortoNeve;
        }

        /// <summary>Dà i periodi di neve (il testo del file dei dati) e li controlla subito.</summary>
        public void ImpostaPeriodi(string testo)
        {
            intervalli = LettoreNeve.Leggi(testo);
            periodi = testo;
        }

        void OnEnable()
        {
            SceneManager.sceneLoaded += SuScenaCaricata;
            if (CalendarioCitta.Corrente != null) Applica(CalendarioCitta.Corrente.Data);
        }

        void OnDisable()
        {
            SceneManager.sceneLoaded -= SuScenaCaricata;
        }

        void SuScenaCaricata(Scene scena, LoadSceneMode modo)
        {
            if (CalendarioCitta.Corrente != null) Applica(CalendarioCitta.Corrente.Data);
        }

        /// <summary>Scambia i materiali dei tetti secondo la data; i renderer già a posto non si toccano.</summary>
        public void Applica(DataStorica data)
        {
            if (coppi == null || coppiNeve == null) return;
            intervalli ??= LettoreNeve.Leggi(periodi);
            attiva = PeriodoNeve.CeNeve(data, intervalli);
            foreach (var renderer in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var materiali = renderer.sharedMaterials;
                var cambiato = false;
                for (var i = 0; i < materiali.Length; i++)
                {
                    if (attiva && materiali[i] == coppi)
                    {
                        materiali[i] = coppiNeve;
                        cambiato = true;
                    }
                    else if (attiva && orto != null && materiali[i] == orto)
                    {
                        materiali[i] = ortoNeve;
                        cambiato = true;
                    }
                    else if (!attiva && materiali[i] == coppiNeve)
                    {
                        materiali[i] = coppi;
                        cambiato = true;
                    }
                    else if (!attiva && ortoNeve != null && materiali[i] == ortoNeve)
                    {
                        materiali[i] = orto;
                        cambiato = true;
                    }
                }
                if (cambiato) renderer.sharedMaterials = materiali;
                ApplicaTinta(renderer, attiva);
            }
        }

        /// <summary>Con la neve schiarisce terra battuta, selciato e piazze con MaterialPropertyBlock; gli orti cambiano materiale.</summary>
        void ApplicaTinta(Renderer renderer, bool neve)
        {
            var tinta = renderer.name switch
            {
                "Terra battuta" => TintaTerra,
                "Piazze" or "Suolo" => TintaSelciato,
                _ => (Color?)null,
            };
            if (tinta == null) return;
            if (!neve)
            {
                renderer.SetPropertyBlock(null);
                return;
            }
            blocco ??= new MaterialPropertyBlock();
            blocco.Clear();
            blocco.SetColor(ColoreBase, tinta.Value);
            renderer.SetPropertyBlock(blocco);
        }
    }
}
