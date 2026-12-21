using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// I luoghi principali di Dati/luoghi-1506.tsv: prima si calcolano le basi sulla pianta (le case sotto si tolgono), poi
    /// ognuno diventa un prefab in Generati/Luoghi (un figlio per parte fissa e per variante, ognuno con la sua mesh unita e
    /// il suo gruppo di appigli) posato nella scena comune. Le varianti di Dati/varianti-1506.tsv vanno sul prefab, e un
    /// <see cref="CalendarioCitta"/> nella scena le accende secondo la data. Il Mercato di Mezzo sono banchi lungo la sua via.
    /// </summary>
    public sealed class CostruttoreLuoghi
    {
        public const string Cartella = AssetGenerati.Radice + "/Luoghi";
        const string CartellaDati = "Assets/OmbreDiBologna/Dati";
        const string Prefisso = "Bologna_Luogo_";
        const char Sostituto = '_';

        public sealed class Posato
        {
            public LuogoDati Dati;
            public ImprontaLuogo Impronta;
        }

        delegate void Ricetta(Transform luogo, ImprontaLuogo impronta, LuogoDati dati, PezziLuoghi pezzi);

        static readonly Dictionary<RicettaLuogo, Ricetta> Ricette = new()
        {
            [RicettaLuogo.SanPetronio] = RicettePiazza.SanPetronio, [RicettaLuogo.PalazzoComunale] = RicettePiazza.PalazzoComunale,
            [RicettaLuogo.TorreOrologio] = RicettePiazza.TorreOrologio, [RicettaLuogo.Podesta] = RicettePiazza.Podesta,
            [RicettaLuogo.Arengo] = RicettePiazza.Arengo, [RicettaLuogo.ReEnzo] = RicettePiazza.ReEnzo,
            [RicettaLuogo.Asinelli] = RicetteTorriEChiese.Asinelli, [RicettaLuogo.Garisenda] = RicetteTorriEChiese.Garisenda,
            [RicettaLuogo.Chiesa] = RicetteTorriEChiese.Chiesa, [RicettaLuogo.Sepolcro] = RicetteTorriEChiese.Sepolcro,
            [RicettaLuogo.SanGiacomo] = RicetteTorriEChiese.SanGiacomo, [RicettaLuogo.PalazzoBentivoglio] = RicetteFortezze.PalazzoBentivoglio,
            [RicettaLuogo.Scuderie] = RicetteFortezze.Scuderie, [RicettaLuogo.Rocca] = RicetteFortezze.Rocca,
        };

        public readonly List<Posato> Luoghi;
        readonly List<VarianteDati> varianti;
        readonly ConfigLuoghi config;
        ConfigMateriali stile;
        ConfigDettagli dettagli;
        readonly HashSet<string> scritti = new();
        int appigli;

        CostruttoreLuoghi(List<Posato> luoghi, List<VarianteDati> varianti, ConfigLuoghi config)
        {
            Luoghi = luoghi;
            this.varianti = varianti;
            this.config = config;
        }

        /// <summary>Le basi sulla pianta; l'altezza di ogni luogo viene da altezze-1506.tsv.</summary>
        public static CostruttoreLuoghi Calcola(ConfigPianta configPianta, ConfigLuoghi config, TabellaAltezze altezze)
        {
            var proiezione = new ProiezioneLocale(configPianta.Origine, configPianta.Scala);
            var dati = LettoreLuoghi.Principali(File.ReadAllText(Path.Combine(CartellaDati, "luoghi-1506.tsv")));
            AltezzeLuoghi.Applica(dati, altezze);
            var luoghi = dati
                .Select(d => new Posato { Dati = d, Impronta = Impronta(d, proiezione, config) })
                .ToList();
            var varianti = LettoreLuoghi.Varianti(File.ReadAllText(Path.Combine(CartellaDati, "varianti-1506.tsv")));
            return new CostruttoreLuoghi(luoghi, varianti, config);
        }

        /// <summary>San Petronio nel 1506 arriva solo alle campate finite: la facciata resta, il resto della base è vuoto.</summary>
        static ImprontaLuogo Impronta(LuogoDati dati, ProiezioneLocale proiezione, ConfigLuoghi config)
        {
            var impronta = ImprontaLuogo.Da(dati, proiezione);
            if (dati.Ricetta != RicettaLuogo.SanPetronio) return impronta;
            var scala = dati.InScalaPianta ? proiezione.Scala : 1f;
            return impronta.Accorciata(Mathf.Min(impronta.Profondita, config.CampateCostruite * config.CampataReale * scala));
        }

        /// <summary>Le basi dei luoghi: lì non restano case.</summary>
        public List<List<Vector2>> Ingombri() => Luoghi.Select(l => l.Impronta.Contorno()).ToList();

        public string Costruisci(Transform radice, PiantaStorica pianta, ConfigCitta citta, MaterialiCitta materiali,
            ArchivioMeshUnite archivio, ConfigMateriali stile = null, FonteMateriali fonte = FonteMateriali.Config,
            ConfigDettagli dettagli = null)
        {
            this.stile = stile;
            this.dettagli = dettagli ?? ConfigDettagli.Predefinita();
            AssetGenerati.AssicuraCartella(Cartella);
            var pezzi = new PezziLuoghi(config, citta, new PezziLuoghi.Materiali(config, materiali, stile, fonte), this.dettagli);
            var tutti = PezziLuoghi.Gruppo("Luoghi principali", radice);
            var gruppi = new Dictionary<string, Transform>();
            var oggi = Missioni.Di(1).Data;
            for (var i = 0; i < Luoghi.Count; i++)
            {
                var luogo = Luoghi[i];
                if (!gruppi.TryGetValue(luogo.Dati.Gruppo, out var gruppo)) gruppi[luogo.Dati.Gruppo] = gruppo = PezziLuoghi.Gruppo(luogo.Dati.Gruppo, tutti);
                var prefab = Prefab(luogo.Dati.Nome, $"{Prefisso}{i}", t => Ricette[luogo.Dati.Ricetta](t, luogo.Impronta, luogo.Dati, pezzi), pezzi, archivio);
                var istanza = Posa(prefab, gruppo, luogo.Impronta.Centro, luogo.Impronta.Fronte);
                istanza.name = luogo.Dati.Nome;
                if (istanza.TryGetComponent<VariantiLuogo>(out var proprie)) proprie.Applica(oggi);
            }
            var banchi = MercatoDiMezzo.Posa(PezziLuoghi.Gruppo("Mercato di Mezzo", tutti), pianta, Luoghi, pezzi, this, archivio);
            new GameObject("Calendario").AddComponent<CalendarioCitta>().transform.SetParent(tutti, false);
            var tolti = TogliPrefabVecchi();
            return $"{Luoghi.Count} luoghi in {gruppi.Count} gruppi, {varianti.Count} varianti, {banchi} banchi del mercato, {appigli} appigli, " +
                   $"{tolti} prefab vecchi tolti";
        }

        /// <summary>
        /// Costruisce il luogo all'origine, unisce le mesh e raccoglie gli appigli figlio per figlio (le varianti si accendono e
        /// si spengono da sole), salva i collider, aggiunge le varianti e lo salva come prefab.
        /// </summary>
        public GameObject Prefab(string nome, string prefissoMesh, Action<Transform> costruisci, PezziLuoghi pezzi, ArchivioMeshUnite archivio)
        {
            var radice = new GameObject(nome);
            costruisci(radice.transform);
            pezzi.InterrompiCornici(radice.transform);
            var figli = radice.transform.Cast<Transform>().ToList();
            for (var j = 0; j < figli.Count; j++)
            {
                figli[j].gameObject.isStatic = true;
                UnioneIsolato.Unisci(figli[j], $"{prefissoMesh}_{j}", archivio, stile, dettagli);
                appigli += CompattaIsolato.Compatta(figli[j]).Appigli;
            }
            pezzi.TogliProvvisorie();
            archivio.SalvaCollisioni(pezzi.Collisioni, prefissoMesh + "_Collisioni");
            pezzi.Collisioni.Clear();
            var proprie = varianti.Where(v => v.Luogo == nome).Select(v => new VariantiLuogo.Variante { Figlio = v.Variante, Periodo = v.Periodo }).ToList();
            if (proprie.Count > 0) radice.AddComponent<VariantiLuogo>().Imposta(proprie);
            var percorso = $"{Cartella}/{NomeFile(nome)}.prefab";
            if (!scritti.Add(percorso)) throw new InvalidOperationException($"Due luoghi con lo stesso file: {percorso}.");
            var prefab = PrefabUtility.SaveAsPrefabAsset(radice, percorso, out var riuscito);
            Object.DestroyImmediate(radice);
            if (!riuscito || prefab == null) throw new InvalidOperationException($"Salvataggio del prefab {percorso} non riuscito.");
            return prefab;
        }

        public static GameObject Posa(GameObject prefab, Transform gruppo, Vector2 centro, float imbardata)
        {
            var istanza = (GameObject)PrefabUtility.InstantiatePrefab(prefab, gruppo);
            istanza.transform.SetPositionAndRotation(PezziOrientati.In3D(centro, 0f), Quaternion.Euler(0f, imbardata, 0f));
            return istanza;
        }

        static string NomeFile(string nome)
        {
            var testo = new StringBuilder(nome.Length);
            foreach (var c in nome.Normalize(NormalizationForm.FormD))
            {
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.NonSpacingMark) continue;
                testo.Append(c < 128 && char.IsLetterOrDigit(c) ? c : Sostituto);
            }
            return testo.ToString();
        }

        int TogliPrefabVecchi()
        {
            var vecchi = AssetDatabase.FindAssets("t:Prefab", new[] { Cartella }).Select(AssetDatabase.GUIDToAssetPath).Where(p => !scritti.Contains(p)).ToList();
            foreach (var percorso in vecchi)
                if (!AssetDatabase.DeleteAsset(percorso)) throw new InvalidOperationException($"Non riesco a cancellare {percorso}.");
            return vecchi.Count;
        }
    }
}
