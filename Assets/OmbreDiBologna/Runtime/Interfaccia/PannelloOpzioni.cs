using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace OmbreDiBologna
{
    /// <summary>
    /// Il pannello delle opzioni, uno solo per il menu principale e per la pausa: sensibilità, volume, dimensione dei testi,
    /// sottotitoli e Ripristina. Ogni modifica si applica subito; il file si scrive alla chiusura del pannello.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    [DisallowMultipleComponent]
    public sealed class PannelloOpzioni : MonoBehaviour
    {
        [SerializeField] GestoreOpzioni gestore;

        VisualElement radice;
        Slider sensibilita;
        Slider volume;
        Slider testi;
        Toggle sottotitoli;
        bool aggiornandoWidget;

        public bool Aperto { get; private set; }

        /// <summary>Chi applica e salva le opzioni; serve alle prove per i limiti della config.</summary>
        public GestoreOpzioni Gestore => gestore;

        public void ImpostaSensibilita(float valore)
        {
            if (sensibilita != null) sensibilita.value = valore;
        }

        public void ImpostaVolume(float valore)
        {
            if (volume != null) volume.value = valore;
        }

        public void ImpostaDimensioneTesti(float valore)
        {
            if (testi != null) testi.value = valore;
        }

        public void ImpostaSottotitoli(bool acceso)
        {
            if (sottotitoli != null) sottotitoli.value = acceso;
        }

        /// <summary>Avvisa quando il pannello si chiude: chi lo ha aperto riprende il suo stato.</summary>
        public event Action Chiuso;

        public void Imposta(GestoreOpzioni gestore) => this.gestore = gestore;

        void Start()
        {
            if (gestore == null) gestore = FindAnyObjectByType<GestoreOpzioni>();
            var albero = GetComponent<UIDocument>().rootVisualElement;
            if (gestore == null || albero == null || !PrendiElementi(albero))
            {
                enabled = false;
                return;
            }
            var config = gestore.Config;
            sensibilita.lowValue = config.SensibilitaMinima;
            sensibilita.highValue = config.SensibilitaMassima;
            volume.lowValue = config.VolumeMinimo;
            volume.highValue = config.VolumeMassimo;
            testi.lowValue = config.DimensioneTestiMinima;
            testi.highValue = config.DimensioneTestiMassima;
            sensibilita.RegisterValueChangedCallback(_ => ApplicaCambiamenti());
            volume.RegisterValueChangedCallback(_ => ApplicaCambiamenti());
            testi.RegisterValueChangedCallback(_ => ApplicaCambiamenti());
            sottotitoli.RegisterValueChangedCallback(_ => ApplicaCambiamenti());
            albero.Q<Button>("ripristina").clicked += Ripristina;
            albero.Q<Button>("chiudi").clicked += Nascondi;
            Nascondi();
        }

        bool PrendiElementi(VisualElement albero)
        {
            radice = albero.Q("radice");
            sensibilita = albero.Q<Slider>("sensibilita");
            volume = albero.Q<Slider>("volume");
            testi = albero.Q<Slider>("testi");
            sottotitoli = albero.Q<Toggle>("sottotitoli");
            return radice != null && sensibilita != null && volume != null && testi != null && sottotitoli != null;
        }

        public void Mostra()
        {
            if (radice == null || Aperto) return;
            Aperto = true;
            CopiaSuiWidget(gestore.Dati);
            radice.style.display = DisplayStyle.Flex;
        }

        /// <summary>Nasconde il pannello e, se era aperto, salva le opzioni in opzioni.json.</summary>
        public void Nascondi()
        {
            if (radice != null) radice.style.display = DisplayStyle.None;
            if (!Aperto) return;
            Aperto = false;
            gestore.Salva(Correnti());
            Chiuso?.Invoke();
        }

        void Ripristina()
        {
            CopiaSuiWidget(DatiOpzioni.Predefinite(gestore.Config));
            gestore.Applica(Correnti());
        }

        void ApplicaCambiamenti()
        {
            if (aggiornandoWidget || !Aperto) return;
            gestore.Applica(Correnti());
        }

        void CopiaSuiWidget(DatiOpzioni opzioni)
        {
            if (opzioni == null) return;
            aggiornandoWidget = true;
            sensibilita.value = opzioni.Sensibilita;
            volume.value = opzioni.Volume;
            testi.value = opzioni.DimensioneTesti;
            sottotitoli.value = opzioni.Sottotitoli;
            aggiornandoWidget = false;
        }

        DatiOpzioni Correnti() => new()
        {
            Versione = DatiOpzioni.VersioneAttuale,
            Sensibilita = sensibilita.value,
            Volume = volume.value,
            Sottotitoli = sottotitoli.value,
            DimensioneTesti = testi.value,
            // Il pannello non tocca gli sblocchi: quello del menu resta com'è.
            SbloccaTutto = gestore.Dati.SbloccaTutto,
        };
    }
}
