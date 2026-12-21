using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le schermate che fermano il gioco in tutte e tre le scene giocabili: il pannello delle opzioni (uno solo, riusato dal
    /// menu principale), la pausa con il suo <see cref="SchermateGioco"/> e il <see cref="GestoreOpzioni"/>. In Bologna anche
    /// il <see cref="SalvataggioGioco"/>, che legge e scrive soldi, notorietà e scorte. Lo chiamano i costruttori di scena.
    /// </summary>
    public static class CostruttoreSchermate
    {
        public const string PercorsoPausa = "Assets/OmbreDiBologna/Dati/Interfaccia/Pausa.uxml";
        public const string PercorsoOpzioni = "Assets/OmbreDiBologna/Dati/Interfaccia/Opzioni.uxml";
        public const string PercorsoComandi = "Assets/OmbreDiBologna/Dati/Interfaccia/Comandi.uxml";
        public const string PercorsoTaccuino = "Assets/OmbreDiBologna/Dati/Interfaccia/Taccuino.uxml";
        public const string PercorsoCaricamento = "Assets/OmbreDiBologna/Dati/Interfaccia/Caricamento.uxml";

        /// <summary>Monta pausa, opzioni e (se serve) salvataggio; torna le schermate per il resoconto.</summary>
        public static SchermateGioco Costruisci(ControlloreLucio lucio, bool conSalvataggio)
        {
            var hud = Object.FindAnyObjectByType<HudLucio>();
            var gestore = new GameObject("Opzioni di gioco").AddComponent<GestoreOpzioni>();
            gestore.Imposta(AssetGenerati.Configurazione<ConfigOpzioni>("ConfigOpzioni"), lucio, hud);

            var documentoOpzioni = CreaDocumento("Opzioni", PercorsoOpzioni, OrdinamentoOpzioni);
            var opzioni = documentoOpzioni.gameObject.AddComponent<PannelloOpzioni>();
            opzioni.Imposta(gestore);

            var salvataggio = conSalvataggio ? CreaSalvataggio(lucio) : null;
            var comandi = CreaPannelloComandi();
            var taccuino = CreaPannelloTaccuino();
            var documentoPausa = CreaDocumento("Pausa", PercorsoPausa, OrdinamentoPausa);
            var schermate = documentoPausa.gameObject.AddComponent<SchermateGioco>();
            schermate.Imposta(lucio, hud, Object.FindAnyObjectByType<MappaLucio>(), opzioni, comandi, taccuino, salvataggio);
            return schermate;
        }

        /// <summary>La schermata dei comandi, un documento a parte; la usano il menu, la pausa e il gioco.</summary>
        public static PannelloComandi CreaPannelloComandi()
        {
            // Sopra il menu e la pausa: se no il velo del menu
            // copre la schermata dei comandi, che sta più in basso nella gerarchia della scena.
            var documento = CreaDocumento("Comandi", PercorsoComandi, OrdinamentoComandi);
            return documento.gameObject.AddComponent<PannelloComandi>();
        }

        /// <summary>
        /// Il pannello del taccuino, se la scena ha un <see cref="TaccuinoLucio"/>; senza, la voce della pausa resta nascosta.
        /// </summary>
        public static PannelloTaccuino CreaPannelloTaccuino()
        {
            var taccuino = Object.FindAnyObjectByType<TaccuinoLucio>();
            if (taccuino == null) return null;
            var documento = CreaDocumento("Taccuino", PercorsoTaccuino, OrdinamentoTaccuino);
            var pannello = documento.gameObject.AddComponent<PannelloTaccuino>();
            pannello.Imposta(taccuino);
            return pannello;
        }

        /// <summary>
        /// La schermata di caricamento: la montano le due scene che si passano il gioco, il menu e Bologna 1506. Lei si
        /// porta dietro il proprio oggetto mentre carica, e la scena nuova ne ha già una pronta.
        /// </summary>
        public static SchermataCaricamento CreaCaricamento()
        {
            var documento = CreaDocumento("Caricamento", PercorsoCaricamento, SchermataCaricamento.OrdinamentoDisegno);
            return documento.gameObject.AddComponent<SchermataCaricamento>();
        }

        /// <summary>
        /// Ordinamento dei documenti sopra l'HUD (0): a pari valore chi sta sopra dipende dall'ordine degli oggetti
        /// nella scena, che cambia a ogni ricostruzione.
        /// </summary>
        public const int OrdinamentoMappa = 4;
        public const int OrdinamentoPausa = 6;
        public const int OrdinamentoOpzioni = 10;
        public const int OrdinamentoTaccuino = 15;
        public const int OrdinamentoComandi = 20;
        public const int OrdinamentoTitoli = 30;

        /// <summary>Un documento UXML con il pannello dell'interfaccia; lo usano anche il menu e la mappa.</summary>
        public static UIDocument CreaDocumento(string nome, string percorsoUxml, int ordinamento = 0)
        {
            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(percorsoUxml)
                       ?? throw new InvalidOperationException($"Manca {percorsoUxml}");
            var go = new GameObject(nome);
            var documento = go.AddComponent<UIDocument>();
            documento.panelSettings = CostruttoreHud.Pannello();
            documento.visualTreeAsset = uxml;
            documento.sortingOrder = ordinamento;
            return documento;
        }

        static SalvataggioGioco CreaSalvataggio(ControlloreLucio lucio)
        {
            var mappa = Object.FindAnyObjectByType<MappaCitta>()
                        ?? throw new InvalidOperationException("Manca la MappaCitta: chiama CostruttoreOsservazione prima.");
            var go = new GameObject("Salvataggio");
            var salvataggio = go.AddComponent<SalvataggioGioco>();
            salvataggio.Imposta(mappa,
                lucio != null ? lucio.GetComponent<NotorietaLucio>() : null,
                lucio != null ? lucio.GetComponent<AttrezziLucio>() : null,
                AssetGenerati.Configurazione<ConfigAttrezzi>("ConfigAttrezzi"));
            return salvataggio;
        }
    }
}
