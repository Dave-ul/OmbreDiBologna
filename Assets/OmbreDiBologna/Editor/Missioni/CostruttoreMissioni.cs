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
        public const string PercorsoLIngressoDelPapa = Cartella + "/LIngressoDelPapa.asset";
        public const string PercorsoIlLumeDellAsinelli = Cartella + "/IlLumeDellAsinelli.asset";
        public const string PercorsoIlGuasto = Cartella + "/IlGuasto.asset";
        public const string PercorsoIlBancoDiTorrani = Cartella + "/IlBancoDiTorrani.asset";
        public const string PercorsoIlRitornoRocca = Cartella + "/IlRitornoRocca.asset";
        public const string PercorsoIlRitornoStatua = Cartella + "/IlRitornoStatua.asset";

        [MenuItem("Ombre/Rigenera le missioni")]
        public static void Genera()
        {
            AssetGenerati.AssicuraCartella(Cartella);
            AssetGenerati.Configurazione<ConfigMissioni>("ConfigMissioni");
            AssetGenerati.Salva(MissioniDelGioco.IlBando(), PercorsoIlBando);
            AssetGenerati.Salva(MissioniDelGioco.LaNotteDellaFuga(), PercorsoLaNotteDellaFuga);
            AssetGenerati.Salva(MissioniDelGioco.LIngressoDelPapa(), PercorsoLIngressoDelPapa);
            AssetGenerati.Salva(MissioniDelGioco.IlLumeDellAsinelli(), PercorsoIlLumeDellAsinelli);
            AssetGenerati.Salva(MissioniDelGioco.IlGuasto(), PercorsoIlGuasto);
            AssetGenerati.Salva(MissioniDelGioco.IlBancoDiTorrani(), PercorsoIlBancoDiTorrani);
            AssetGenerati.Salva(MissioniDelGioco.IlRitornoRocca(), PercorsoIlRitornoRocca);
            AssetGenerati.Salva(MissioniDelGioco.IlRitornoStatua(), PercorsoIlRitornoStatua);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Missioni salvate: {PercorsoIlBando}, {PercorsoLaNotteDellaFuga}, {PercorsoLIngressoDelPapa}, " +
                      $"{PercorsoIlLumeDellAsinelli}, {PercorsoIlGuasto}, {PercorsoIlBancoDiTorrani}, " +
                      $"{PercorsoIlRitornoRocca}, {PercorsoIlRitornoStatua}");
        }

        public static void DaRigaDiComando() => Genera();
    }
}
