using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Scrive in Generati l'asset della prima missione, costruito da <see cref="MissioniDelGioco.IlBando"/>, e la configurazione
    /// delle missioni. Il passo C lo darà alle scene; qui basta il file.
    /// </summary>
    public static class CostruttoreMissioni
    {
        public const string Cartella = AssetGenerati.Radice + "/Missioni";
        public const string PercorsoIlBando = Cartella + "/IlBando.asset";
        public const string PercorsoLaNotteDellaFuga = Cartella + "/LaNotteDellaFuga.asset";

        [MenuItem("Ombre/Rigenera le missioni")]
        public static void Genera()
        {
            AssetGenerati.AssicuraCartella(Cartella);
            AssetGenerati.Configurazione<ConfigMissioni>("ConfigMissioni");
            AssetGenerati.Salva(MissioniDelGioco.IlBando(), PercorsoIlBando);
            AssetGenerati.Salva(MissioniDelGioco.LaNotteDellaFuga(), PercorsoLaNotteDellaFuga);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Missioni salvate: {PercorsoIlBando}, {PercorsoLaNotteDellaFuga}");
        }

        public static void DaRigaDiComando() => Genera();
    }
}
