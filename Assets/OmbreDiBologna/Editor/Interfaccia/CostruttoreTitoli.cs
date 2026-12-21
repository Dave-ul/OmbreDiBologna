using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// I titoli di coda: copia Docs/crediti.md in Generati/Titoli/Crediti.txt (un TextAsset che finisce nella build) e monta
    /// il documento UXML con <see cref="TitoliCoda"/> nella scena comune di Bologna. Lo chiama <see cref="CostruttoreBologna"/>.
    /// </summary>
    public static class CostruttoreTitoli
    {
        public const string Cartella = AssetGenerati.Radice + "/Titoli";
        public const string PercorsoCrediti = Cartella + "/Crediti.txt";
        const string FileCrediti = "Docs/crediti.md";
        const string PercorsoUxml = "Assets/OmbreDiBologna/Dati/Interfaccia/Titoli.uxml";

        /// <summary>Copia i crediti, se sono cambiati, e torna il TextAsset da dare ai titoli.</summary>
        public static TextAsset Prepara()
        {
            if (!File.Exists(FileCrediti))
                throw new InvalidOperationException($"Manca {FileCrediti}: i titoli di coda non hanno testo.");
            AssetGenerati.AssicuraCartella(Cartella);
            var testo = File.ReadAllText(FileCrediti);
            if (!File.Exists(PercorsoCrediti) || File.ReadAllText(PercorsoCrediti) != testo)
            {
                File.WriteAllText(PercorsoCrediti, testo);
                AssetDatabase.ImportAsset(PercorsoCrediti);
            }
            return AssetDatabase.LoadAssetAtPath<TextAsset>(PercorsoCrediti)
                   ?? throw new InvalidOperationException($"{PercorsoCrediti} non è un TextAsset.");
        }

        public static TitoliCoda Costruisci(Transform radice, TextAsset crediti)
        {
            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(PercorsoUxml)
                       ?? throw new InvalidOperationException($"Manca {PercorsoUxml}");
            var go = new GameObject("Titoli di coda");
            go.transform.SetParent(radice, false);
            var documento = go.AddComponent<UIDocument>();
            documento.panelSettings = CostruttoreHud.Pannello();
            documento.visualTreeAsset = uxml;
            documento.sortingOrder = CostruttoreSchermate.OrdinamentoTitoli;
            var titoli = go.AddComponent<TitoliCoda>();
            titoli.Imposta(crediti);
            var config = AssetGenerati.Configurazione<ConfigEpilogo>("ConfigEpilogo");
            if (config != null) titoli.ImpostaTempi(config.SecondiTestoFinale, config.DissolvenzaTestoFinale);
            return titoli;
        }
    }
}
