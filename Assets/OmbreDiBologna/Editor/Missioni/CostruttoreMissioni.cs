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
        public const string PercorsoEpilogo = Cartella + "/LEpilogo.asset";
        public const string CartellaDati = "Assets/OmbreDiBologna/Dati";
        public const string PercorsoConto = CartellaDati + "/conto-nerina.json";
        public const string PercorsoFinali = CartellaDati + "/finali-epilogo.json";

        [MenuItem("Ombre/Rigenera le missioni")]
        public static void Genera()
        {
            AssetGenerati.AssicuraCartella(Cartella);
            AssetGenerati.Configurazione<ConfigMissioni>("ConfigMissioni");
            AssetGenerati.Configurazione<ConfigConto>("ConfigConto");
            AssetGenerati.Configurazione<ConfigEpilogo>("ConfigEpilogo");
            AssetGenerati.Salva(MissioniDelGioco.IlBando(), PercorsoIlBando);
            AssetGenerati.Salva(MissioniDelGioco.LaNotteDellaFuga(), PercorsoLaNotteDellaFuga);
            AssetGenerati.Salva(MissioniDelGioco.LIngressoDelPapa(), PercorsoLIngressoDelPapa);
            AssetGenerati.Salva(MissioniDelGioco.IlLumeDellAsinelli(), PercorsoIlLumeDellAsinelli);
            AssetGenerati.Salva(MissioniDelGioco.IlGuasto(), PercorsoIlGuasto);
            AssetGenerati.Salva(MissioniDelGioco.IlBancoDiTorrani(), PercorsoIlBancoDiTorrani);
            AssetGenerati.Salva(MissioniDelGioco.IlRitornoRocca(), PercorsoIlRitornoRocca);
            AssetGenerati.Salva(MissioniDelGioco.IlRitornoStatua(), PercorsoIlRitornoStatua);
            AssetGenerati.Salva(MissioniDelGioco.Epilogo(), PercorsoEpilogo);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Missioni salvate: {PercorsoIlBando}, {PercorsoLaNotteDellaFuga}, {PercorsoLIngressoDelPapa}, " +
                      $"{PercorsoIlLumeDellAsinelli}, {PercorsoIlGuasto}, {PercorsoIlBancoDiTorrani}, " +
                      $"{PercorsoIlRitornoRocca}, {PercorsoIlRitornoStatua}, {PercorsoEpilogo}");
        }

        /// <summary>
        /// Dà al gestore della missione il conto di Nerina e i testi finali, tutti TextAsset già in Dati: da qui il gestore
        /// valuta i fatti, salva il conto v5 e sceglie la battuta e il dialogo dell'epilogo.
        /// </summary>
        public static void PreparaConto(GestoreMissione gestore)
        {
            if (gestore == null) return;
            var configConto = AssetGenerati.Configurazione<ConfigConto>("ConfigConto");
            var conto = AssetDatabase.LoadAssetAtPath<TextAsset>(PercorsoConto);
            var finali = AssetDatabase.LoadAssetAtPath<TextAsset>(PercorsoFinali);
            if (conto == null) Debug.LogWarning($"Manca {PercorsoConto}: il conto di Nerina non si salva.");
            gestore.ImpostaConto(configConto, conto, finali, MissioniRitorno.Dialoghi());
        }

        public static void DaRigaDiComando() => Genera();
    }
}
