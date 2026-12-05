using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Dati/altezze-1506.tsv per i builder di Bologna 1506: si legge e si controlla contro luoghi, torri, campanili e porte prima
    /// di costruire (un errore ferma il builder), e dà copie delle configurazioni di città, mura e canali con le altezze della
    /// tabella. Le copie non toccano gli asset in Generati/Config: le regolazioni fatte a mano restano, le altezze vengono dal file.
    /// </summary>
    public sealed class AltezzeBologna
    {
        const string CartellaDati = "Assets/OmbreDiBologna/Dati";
        public const string File = "altezze-1506.tsv";

        public readonly TabellaAltezze Tabella;
        public readonly ConfigAltezze Config;
        public readonly AltezzeCase Case;

        AltezzeBologna(TabellaAltezze tabella, ConfigAltezze config, AltezzeCase case_)
        {
            Tabella = tabella;
            Config = config;
            Case = case_;
        }

        /// <summary>Legge e controlla la tabella; lancia InvalidOperationException con tutti gli errori trovati.</summary>
        public static AltezzeBologna Carica()
        {
            var tabella = LettoreAltezze.Leggi(Leggi(File));
            var edifici = ControlloAltezze.EdificiDaFile(Leggi("luoghi-1506.tsv"), Leggi("torri-1506.tsv"),
                Leggi("campanili-1506.tsv"), Leggi("porte-1506.tsv"));
            var errori = ControlloAltezze.Errori(tabella, edifici);
            var config = AssetGenerati.Configurazione<ConfigAltezze>("ConfigAltezze");
            errori.AddRange(config.Errori().Select(e => "ConfigAltezze: " + e));
            if (errori.Count > 0) throw new InvalidOperationException($"{File}: " + string.Join("; ", errori));
            return new AltezzeBologna(tabella, config, AltezzeCase.Da(tabella, config));
        }

        static string Leggi(string file) => System.IO.File.ReadAllText(Path.Combine(CartellaDati, file));

        /// <summary>Copia di ConfigCitta con portico, piani e sottotetto della tabella.</summary>
        public ConfigCitta Citta()
        {
            var copia = Copia(AssetGenerati.Configurazione<ConfigCitta>("ConfigCitta"));
            Case.Applica(copia);
            return copia;
        }

        /// <summary>Copie di ConfigMura e ConfigCanali con casseri, torresotti, mulini e casotti della tabella.</summary>
        public (ConfigMura, ConfigCanali) Opere()
        {
            var mura = Copia(AssetGenerati.Configurazione<ConfigMura>("ConfigMura"));
            var canali = Copia(AssetGenerati.Configurazione<ConfigCanali>("ConfigCanali"));
            AltezzeOpere.Applica(Tabella, mura, canali);
            return (mura, canali);
        }

        /// <summary>Le torri e i campanili dei loro file, con l'altezza della tabella.</summary>
        public float Altezza(string nome) => Tabella.Altezza(nome);

        /// <summary>
        /// Ogni casa, corpo d'angolo e torre della città disposta, più le mura, contro la sua riga: lancia se qualcosa sta fuori
        /// dalla tolleranza, se no dà il riassunto per il resoconto del builder.
        /// </summary>
        public string Confronta(CittaStorica disposta, ConfigMura mura, ConfigCanali canali)
        {
            var scarti = ConfrontoAltezze.Citta(disposta, Tabella, Case, Config);
            scarti.AddRange(AltezzeOpere.Confronta(Tabella, mura, canali, Config));
            var fuori = scarti.Where(s => !s.Dentro).ToList();
            if (fuori.Count > 0)
                throw new InvalidOperationException($"{File}: {fuori.Count} edifici fuori tolleranza su {scarti.Count}: " +
                                                    string.Join("; ", fuori.Take(20)));
            var piani = disposta.Isolati.SelectMany(i => i.Case).GroupBy(c => c.Piani).OrderBy(g => g.Key)
                .Select(g => $"{g.Key} piani {g.Count()}");
            var massimo = scarti.Count == 0 ? 0f : scarti.Max(s => s.Scarto);
            return $"{scarti.Count} altezze nella tolleranza (scarto massimo {massimo:0.00} m; {string.Join(", ", piani)})";
        }

        /// <summary>Le copie non sono asset: non si salvano e lo scarico degli asset inutilizzati non le distrugge.</summary>
        static T Copia<T>(T originale) where T : ScriptableObject
        {
            var copia = Object.Instantiate(originale);
            copia.name = originale.name;
            copia.hideFlags = HideFlags.DontSave;
            return copia;
        }
    }
}
