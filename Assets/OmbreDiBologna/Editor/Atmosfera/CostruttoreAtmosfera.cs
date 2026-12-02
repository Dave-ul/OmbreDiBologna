using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Luce e atmosfera della scena comune di Bologna: la luna, i tre Volume globali (base, notte, alba) con i profili in
    /// Generati/Atmosfera, i lumi votivi sulle case, le fiaccole alle porte aperte e ai palazzi del governo, e il
    /// <see cref="CicloGiornoNotte"/> che li muove con l'ora.
    /// </summary>
    public static class CostruttoreAtmosfera
    {
        public const string Cartella = AssetGenerati.Radice + "/Atmosfera";
        const int PrioritaBase = 0;
        const int PrioritaNotte = 1;
        const int PrioritaAlba = 2;
        static readonly Vector3 Tabernacolo = new(0.36f, 0.5f, 0.1f);
        static readonly Vector3 FiammaLume = new(0.06f, 0.09f, 0.06f);
        static readonly Vector3 FiammaFiaccola = new(0.14f, 0.2f, 0.14f);
        static readonly Vector3 Asta = new(0.05f, 0.6f, 0.05f);
        static readonly Vector3 CorpoLanterna = new(0.3f, 0.5f, 0.3f);
        static readonly Vector3 FiammaLanterna = new(0.12f, 0.2f, 0.12f);
        const float CimaLanterna = 0.62f;
        /// <summary>La luce sta un poco davanti alla fiamma, perché il muro dietro non la copra tutta.</summary>
        const float AvantiLuce = 0.25f;
        const float SottoFiammaLume = 0.17f;

        public sealed class Ingressi
        {
            public Light Sole;
            public float Latitudine;
            public IEnumerable<Casa> Case;
            public float ProfonditaPortico;
            public IReadOnlyList<PortaPosata> Porte;
            public ConfigMura Mura;
            public IReadOnlyList<CostruttoreLuoghi.Posato> Luoghi;
            public Material Legno;
        }

        public static string Costruisci(Transform radice, Ingressi ingressi, ConfigAtmosfera config)
        {
            var gruppo = BlocchiPalestra.Gruppo("Luce e atmosfera", radice);
            var luna = Luna(gruppo, config);
            Volume("Volume base", gruppo, Profilo("Base", ProfiliVolume.ComponiBase, config), PrioritaBase, 1f);
            var notte = Volume("Volume notte", gruppo, Profilo("Notte", ProfiliVolume.ComponiNotte, config), PrioritaNotte, 0f);
            var alba = Volume("Volume alba", gruppo, Profilo("Alba", ProfiliVolume.ComponiAlba, config), PrioritaAlba, 0f);

            var fiamma = MaterialiPalestra.Emissivo("Atmosfera_Fiamma", config.ColoreFiamma, config.EmissioneFiamma);
            var lumi = PostiLuci.Lumi(ingressi.Case, ingressi.ProfonditaPortico, config);
            var gruppoLumi = BlocchiPalestra.Gruppo("Lumi votivi", gruppo);
            for (var i = 0; i < lumi.Count; i++) Lume($"Lume {i}", gruppoLumi, lumi[i], config, ingressi.Legno, fiamma);
            var fiaccole = Fiaccole(ingressi, config);
            var gruppoFiaccole = BlocchiPalestra.Gruppo("Fiaccole", gruppo);
            foreach (var (nome, posto) in fiaccole) Fiaccola(nome, gruppoFiaccole, posto, config, ingressi.Legno, fiamma);

            var ciclo = gruppo.gameObject.AddComponent<CicloGiornoNotte>();
            ciclo.Imposta(config, ingressi.Latitudine, ingressi.Sole, luna, notte, alba);
            ciclo.PortaAllOra(config.OraIniziale);
            AssetDatabase.SaveAssets();
            return $"{lumi.Count} lumi votivi, {fiaccole.Count} fiaccole, si parte alle {config.OraIniziale:0.#} " +
                   $"(sole a {ciclo.Sole.Elevazione:0}°)";
        }

        /// <summary>
        /// Lanterna a piede libero (scrittoio, palo nel cortile, riva): corpo di legno, fiamma e luce calda che trema.
        /// Usa lo stesso <see cref="LuceNotturna"/> dei lumi e delle fiaccole, quindi si accende col buio.
        /// </summary>
        public static GameObject Lanterna(string nome, Transform genitore, Vector3 posizione, ConfigAtmosfera config,
            Material legno, Material fiamma)
        {
            var radice = new GameObject(nome).transform;
            radice.SetParent(genitore, false);
            radice.position = posizione;
            Pezzo("Corpo", radice, Vector3.up * (CorpoLanterna.y * 0.5f), Quaternion.identity, CorpoLanterna, legno);
            var cima = Vector3.up * CimaLanterna;
            var fuoco = Pezzo("Fiamma", radice, cima, Quaternion.identity, FiammaLanterna, fiamma);
            Accendi(radice, cima, fuoco, config.IntensitaLanterna, config.RaggioLanterna, config.TremolioLanterna, config);
            return radice.gameObject;
        }

        static List<(string Nome, PostoLuce Posto)> Fiaccole(Ingressi ingressi, ConfigAtmosfera config)
        {
            var fiaccole = new List<(string, PostoLuce)>();
            foreach (var porta in ingressi.Porte)
            {
                var posti = PostiLuci.Fiaccole(porta, ingressi.Mura.SporgenzaDentro, ingressi.Mura.LarghezzaVarco, config);
                fiaccole.AddRange(posti.Select((p, i) => ($"Fiaccola di {porta.Nome} {i}", p)));
            }
            foreach (var nome in config.LuoghiConFiaccole)
            {
                var luogo = ingressi.Luoghi.FirstOrDefault(l => l.Dati.Nome == nome)
                            ?? throw new InvalidOperationException($"ConfigAtmosfera: il luogo con le fiaccole \"{nome}\" non è in Dati/luoghi-1506.tsv.");
                fiaccole.AddRange(PostiLuci.Fiaccole(luogo.Impronta, config).Select((p, i) => ($"Fiaccola di {nome} {i}", p)));
            }
            return fiaccole;
        }

        static Light Luna(Transform gruppo, ConfigAtmosfera config)
        {
            var luna = new GameObject("Luna").AddComponent<Light>();
            luna.transform.SetParent(gruppo, false);
            luna.type = LightType.Directional;
            luna.shadows = LightShadows.Soft;
            luna.color = config.ColoreLuna;
            luna.intensity = config.IntensitaLuna;
            return luna;
        }

        static Volume Volume(string nome, Transform gruppo, VolumeProfile profilo, int priorita, float peso)
        {
            var volume = new GameObject(nome).AddComponent<Volume>();
            volume.transform.SetParent(gruppo, false);
            volume.isGlobal = true;
            volume.priority = priorita;
            volume.weight = peso;
            volume.sharedProfile = profilo;
            return volume;
        }

        /// <summary>Profilo rifatto da zero: gli override vanno nell'asset con AddObjectToAsset, altrimenti non si salvano.</summary>
        static VolumeProfile Profilo(string nome, Action<VolumeProfile, ConfigAtmosfera> componi, ConfigAtmosfera config)
        {
            AssetGenerati.AssicuraCartella(Cartella);
            var percorso = $"{Cartella}/Volume_{nome}.asset";
            AssetDatabase.DeleteAsset(percorso);
            var profilo = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profilo, percorso);
            componi(profilo, config);
            foreach (var componente in profilo.components)
            {
                componente.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(componente, profilo);
            }
            EditorUtility.SetDirty(profilo);
            return profilo;
        }

        /// <summary>Tabernacolo di legno sul muro con la fiamma sotto l'immagine.</summary>
        static void Lume(string nome, Transform gruppo, PostoLuce posto, ConfigAtmosfera config, Material legno, Material fiamma)
        {
            var radice = Radice(nome, gruppo, posto);
            Pezzo("Tabernacolo", radice, new Vector3(0f, 0f, Tabernacolo.z * 0.5f - config.SporgenzaLume), Quaternion.identity, Tabernacolo, legno);
            var sotto = Vector3.down * SottoFiammaLume;
            var fuoco = Pezzo("Fiamma", radice, sotto, Quaternion.identity, FiammaLume, fiamma);
            Accendi(radice, sotto, fuoco, config.IntensitaLume, config.RaggioLume, config.TremolioLume, config);
        }

        /// <summary>Asta inclinata che esce dal muro, con la fiamma in cima nel punto del posto.</summary>
        static void Fiaccola(string nome, Transform gruppo, PostoLuce posto, ConfigAtmosfera config, Material legno, Material fiamma)
        {
            var radice = Radice(nome, gruppo, posto);
            var piede = new Vector3(0f, -Asta.y * 0.8f, -config.SporgenzaFiaccola);
            var verso = (Vector3.zero - piede).normalized;
            Pezzo("Asta", radice, piede + verso * (Asta.y * 0.5f), Quaternion.FromToRotation(Vector3.up, verso), Asta, legno);
            var cima = Vector3.up * (FiammaFiaccola.y * 0.5f);
            var fuoco = Pezzo("Fiamma", radice, cima, Quaternion.identity, FiammaFiaccola, fiamma);
            Accendi(radice, cima, fuoco, config.IntensitaFiaccola, config.RaggioFiaccola, config.TremolioFiaccola, config);
        }

        static Transform Radice(string nome, Transform gruppo, PostoLuce posto)
        {
            var radice = new GameObject(nome).transform;
            radice.SetParent(gruppo, false);
            radice.SetPositionAndRotation(posto.Posizione, Quaternion.LookRotation(posto.Avanti, Vector3.up));
            return radice;
        }

        static Renderer Pezzo(string nome, Transform radice, Vector3 centro, Quaternion rotazione, Vector3 dimensioni, Material materiale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nome;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(radice, false);
            go.transform.SetLocalPositionAndRotation(centro, rotazione);
            go.transform.localScale = dimensioni;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = materiale;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }

        static void Accendi(Transform radice, Vector3 fiamma, Renderer fuoco, float intensita, float raggio, float tremolio, ConfigAtmosfera config)
        {
            var luce = new GameObject("Luce").AddComponent<Light>();
            luce.transform.SetParent(radice, false);
            luce.transform.localPosition = fiamma + Vector3.forward * AvantiLuce;
            luce.type = LightType.Point;
            luce.range = raggio;
            luce.color = config.ColoreFiamma;
            luce.intensity = intensita;
            luce.shadows = LightShadows.None;
            radice.gameObject.AddComponent<LuceNotturna>().Imposta(luce, fuoco, intensita, tremolio);
        }
    }
}
