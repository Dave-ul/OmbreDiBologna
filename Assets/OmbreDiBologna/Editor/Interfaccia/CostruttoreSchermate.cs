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

        /// <summary>Monta pausa, opzioni e (se serve) salvataggio; torna le schermate per il resoconto.</summary>
        public static SchermateGioco Costruisci(ControlloreLucio lucio, bool conSalvataggio)
        {
            var hud = Object.FindAnyObjectByType<HudLucio>();
            var gestore = new GameObject("Opzioni di gioco").AddComponent<GestoreOpzioni>();
            gestore.Imposta(AssetGenerati.Configurazione<ConfigOpzioni>("ConfigOpzioni"), lucio, hud);

            var documentoOpzioni = CreaDocumento("Opzioni", PercorsoOpzioni);
            var opzioni = documentoOpzioni.gameObject.AddComponent<PannelloOpzioni>();
            opzioni.Imposta(gestore);

            var salvataggio = conSalvataggio ? CreaSalvataggio(lucio) : null;
            var documentoPausa = CreaDocumento("Pausa", PercorsoPausa);
            var schermate = documentoPausa.gameObject.AddComponent<SchermateGioco>();
            schermate.Imposta(lucio, hud, Object.FindAnyObjectByType<MappaLucio>(), opzioni, salvataggio);
            return schermate;
        }

        /// <summary>Un documento UXML con il pannello dell'interfaccia; lo usano anche il menu e la mappa.</summary>
        public static UIDocument CreaDocumento(string nome, string percorsoUxml)
        {
            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(percorsoUxml)
                       ?? throw new InvalidOperationException($"Manca {percorsoUxml}");
            var go = new GameObject(nome);
            var documento = go.AddComponent<UIDocument>();
            documento.panelSettings = CostruttoreHud.Pannello();
            documento.visualTreeAsset = uxml;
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
