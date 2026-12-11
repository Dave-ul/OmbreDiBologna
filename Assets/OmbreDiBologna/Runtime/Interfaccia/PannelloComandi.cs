using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace OmbreDiBologna
{
    /// <summary>
    /// La schermata dei comandi, una sola per il menu e per la pausa: le righe vengono da <see cref="ElencoComandi"/>, quindi
    /// non possono dire un tasto diverso da quello che il gioco ascolta. I gruppi si dividono in due colonne per stare in
    /// 1280x720 senza uscire dallo schermo: a sinistra movimento, furtività e interfaccia (la colonna corta), a destra
    /// combattimento e attrezzi. Aperta e chiusa da chi la possiede (il menu o <see cref="SchermateGioco"/>).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    [DisallowMultipleComponent]
    public sealed class PannelloComandi : MonoBehaviour
    {
        VisualElement radice;
        VisualElement colonnaSinistra;
        VisualElement colonnaDestra;
        bool costruito;

        /// <summary>Chi possiede la schermata decide cosa fare quando si preme Indietro.</summary>
        public event Action IndietroRichiesto;

        /// <summary>Se la schermata è a video (per le prove).</summary>
        public bool Aperta { get; private set; }

        void Start()
        {
            var albero = GetComponent<UIDocument>().rootVisualElement;
            if (albero == null) return;
            radice = albero.Q("radice");
            colonnaSinistra = albero.Q("colonna-sinistra");
            colonnaDestra = albero.Q("colonna-destra");
            var indietro = albero.Q<Button>("indietro");
            if (radice == null || colonnaSinistra == null || colonnaDestra == null || indietro == null)
            {
                enabled = false;
                return;
            }
            indietro.clicked += () => IndietroRichiesto?.Invoke();
            Nascondi();
        }

        public void Mostra()
        {
            if (!costruito)
            {
                costruito = true;
                Riempi();
            }
            Aperta = true;
            if (radice != null) radice.style.display = DisplayStyle.Flex;
        }

        public void Nascondi()
        {
            Aperta = false;
            if (radice != null) radice.style.display = DisplayStyle.None;
        }

        void Riempi()
        {
            List<RigaComando> righe;
            try
            {
                righe = ElencoComandi.DellaMappa();
            }
            catch (Exception errore)
            {
                Debug.LogError($"Comandi non letti: {errore.Message}");
                return;
            }
            GruppoComandi? gruppoScritto = null;
            foreach (var riga in righe)
            {
                var colonna = ASinistra(riga.Gruppo) ? colonnaSinistra : colonnaDestra;
                if (gruppoScritto != riga.Gruppo)
                {
                    gruppoScritto = riga.Gruppo;
                    var titolo = new Label(NomeGruppo(riga.Gruppo)) { pickingMode = PickingMode.Ignore };
                    titolo.AddToClassList("gruppo-comandi");
                    colonna.Add(titolo);
                }
                colonna.Add(Riga(riga));
            }
        }

        static VisualElement Riga(RigaComando riga)
        {
            var contenitore = new VisualElement { pickingMode = PickingMode.Ignore };
            contenitore.AddToClassList("riga-comando");
            var azione = new Label(riga.Etichetta) { pickingMode = PickingMode.Ignore };
            azione.AddToClassList("azione-comando");
            var tasti = new Label(riga.Tasti) { pickingMode = PickingMode.Ignore };
            tasti.AddToClassList("tasti-comando");
            contenitore.Add(azione);
            contenitore.Add(tasti);
            return contenitore;
        }

        /// <summary>Interfaccia sta sotto Furtività, nella colonna corta: in quella destra non ci starebbe.</summary>
        static bool ASinistra(GruppoComandi gruppo) =>
            gruppo is GruppoComandi.Movimento or GruppoComandi.Furtivita or GruppoComandi.Interfaccia;

        static string NomeGruppo(GruppoComandi gruppo) => gruppo switch
        {
            GruppoComandi.Movimento => "Movimento",
            GruppoComandi.Furtivita => "Furtività",
            GruppoComandi.Combattimento => "Combattimento",
            GruppoComandi.AttrezziEDistrazioni => "Attrezzi e distrazioni",
            _ => "Interfaccia",
        };
    }
}
