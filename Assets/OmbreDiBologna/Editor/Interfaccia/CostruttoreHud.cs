using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// L'HUD in scena: il tema runtime di default, le impostazioni del pannello, il documento UXML e il GameObject "Hud" con
    /// <see cref="HudLucio"/> collegato a Lucio. Lo chiamano i costruttori di scena prima del salvataggio; PanelSettings e tema
    /// stanno in Generati/Interfaccia (il tema è un .tss che importa quello di default di Unity).
    /// </summary>
    public static class CostruttoreHud
    {
        public const string Cartella = AssetGenerati.Radice + "/Interfaccia";
        const string PercorsoTema = Cartella + "/TemaHud.tss";
        const string PercorsoPannello = Cartella + "/PanelSettings.asset";
        const string PercorsoUxml = "Assets/OmbreDiBologna/Dati/Interfaccia/Hud.uxml";
        const string ContenutoTema = "@import url(\"unity-theme://default\");\n";

        public static HudLucio Costruisci(GameObject lucio)
        {
            AssetGenerati.AssicuraCartella(Cartella);
            var pannello = Pannello();
            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(PercorsoUxml)
                       ?? throw new InvalidOperationException($"Manca {PercorsoUxml}");
            var hud = new GameObject("Hud");
            var documento = hud.AddComponent<UIDocument>();
            documento.panelSettings = pannello;
            documento.visualTreeAsset = uxml;
            var componente = hud.AddComponent<HudLucio>();
            componente.Imposta(
                lucio != null ? lucio.GetComponent<ControlloreLucio>() : null,
                lucio != null ? lucio.GetComponent<NotorietaLucio>() : null,
                lucio != null ? lucio.GetComponent<AttrezziLucio>() : null,
                AssetGenerati.Configurazione<ConfigHud>("Hud"),
                Camera.main);
            return componente;
        }

        /// <summary>Il pannello dell'HUD con il suo tema: lo usano anche la mappa e i menu, sulle stesse impostazioni.</summary>
        public static PanelSettings Pannello()
        {
            AssetGenerati.AssicuraCartella(Cartella);
            return AssicuraPannello(AssicuraTema());
        }

        /// <summary>Il tema runtime di default di Unity, importato da un .tss nostro (come fa il menu di PanelSettings).</summary>
        static ThemeStyleSheet AssicuraTema()
        {
            if (!File.Exists(PercorsoTema)) File.WriteAllText(PercorsoTema, ContenutoTema);
            AssetDatabase.ImportAsset(PercorsoTema);
            return AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(PercorsoTema)
                   ?? throw new InvalidOperationException($"{PercorsoTema} non è un ThemeStyleSheet.");
        }

        static PanelSettings AssicuraPannello(ThemeStyleSheet tema)
        {
            var pannello = AssetDatabase.LoadAssetAtPath<PanelSettings>(PercorsoPannello);
            if (pannello == null)
            {
                pannello = ScriptableObject.CreateInstance<PanelSettings>();
                pannello.themeStyleSheet = tema;
                AssetDatabase.CreateAsset(pannello, PercorsoPannello);
                return pannello;
            }
            if (pannello.themeStyleSheet == tema) return pannello;
            pannello.themeStyleSheet = tema;
            EditorUtility.SetDirty(pannello);
            return pannello;
        }
    }
}
