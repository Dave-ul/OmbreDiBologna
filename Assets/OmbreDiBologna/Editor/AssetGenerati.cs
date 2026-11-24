using System.IO;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>Cartelle e asset in Assets/OmbreDiBologna/Generati.</summary>
    public static class AssetGenerati
    {
        public const string Radice = "Assets/OmbreDiBologna/Generati";
        public const string CartellaConfig = Radice + "/Config";
        public const string CartellaMateriali = Radice + "/Materiali";
        public const string CartellaScene = "Assets/OmbreDiBologna/Scene";

        public static void AssicuraCartella(string percorso)
        {
            if (AssetDatabase.IsValidFolder(percorso)) return;
            Directory.CreateDirectory(percorso);
            AssetDatabase.ImportAsset(percorso);
        }

        /// <summary>Carica la configurazione o la crea con i valori predefiniti; le regolazioni fatte a mano restano.</summary>
        public static T Configurazione<T>(string nome) where T : ScriptableObject
        {
            AssicuraCartella(CartellaConfig);
            var percorso = $"{CartellaConfig}/{nome}.asset";
            var esistente = AssetDatabase.LoadAssetAtPath<T>(percorso);
            if (esistente != null) return esistente;
            var nuova = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(nuova, percorso);
            return nuova;
        }

        /// <summary>Salva l'asset al percorso, sostituendo il contenuto di quello che c'era.</summary>
        public static T Salva<T>(T asset, string percorso) where T : Object
        {
            var esistente = AssetDatabase.LoadAssetAtPath<T>(percorso);
            if (esistente == null)
            {
                AssetDatabase.CreateAsset(asset, percorso);
                return asset;
            }
            EditorUtility.CopySerialized(asset, esistente);
            Object.DestroyImmediate(asset);
            EditorUtility.SetDirty(esistente);
            return esistente;
        }
    }
}
