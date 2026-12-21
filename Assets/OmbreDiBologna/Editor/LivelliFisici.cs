using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>Livelli fisici del progetto, aggiunti al TagManager se mancano.</summary>
    public static class LivelliFisici
    {
        public const string Giocatore = LivelliGioco.Giocatore;
        public const string Guardie = LivelliGioco.Guardie;
        public const string Folla = LivelliGioco.Folla;
        public const string Dettagli = LivelliGioco.Dettagli;
        /// <summary>Indice del livello Dettagli nel TagManager.</summary>
        public const int IndiceDettagli = 11;
        const int PrimoLivelloUtente = 8;
        const string PercorsoTagManager = "ProjectSettings/TagManager.asset";

        public static int Assicura(string nome)
        {
            var esistente = LayerMask.NameToLayer(nome);
            if (esistente >= 0) return esistente;
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath(PercorsoTagManager)[0]);
            var livelli = tagManager.FindProperty("layers");
            for (var i = PrimoLivelloUtente; i < livelli.arraySize; i++)
            {
                var livello = livelli.GetArrayElementAtIndex(i);
                if (!string.IsNullOrEmpty(livello.stringValue)) continue;
                livello.stringValue = nome;
                tagManager.ApplyModifiedPropertiesWithoutUndo();
                return i;
            }
            throw new System.InvalidOperationException($"Nessun livello libero per \"{nome}\".");
        }

        public static void ImpostaRicorsivo(GameObject radice, int livello)
        {
            foreach (var t in radice.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = livello;
        }
    }
}
