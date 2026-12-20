using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le impostazioni d'import degli asset esterni, tutte da codice: texture con l'override WebGL compresso,
    /// modelli con LOD e rig umanoide, materiali URP Simple Lit rimappati sugli FBX, clip ridotte all'elenco.
    /// Applica solo ciò che cambia, così una seconda esecuzione non tocca nulla.
    /// </summary>
    public static class ImpostazioniEsterni
    {
        public const string CartellaMateriali = AssetGenerati.Radice + "/Esterni/Materiali";

        public static bool Texture(string percorso, string tipo, int limite, ConfigEsterni config)
        {
            var importatore = AssetImporter.GetAtPath(percorso) as TextureImporter;
            if (importatore == null) throw new InvalidDataException($"Manca l'importer di texture {percorso}.");
            var cielo = tipo == LettoreEsterni.TipoCielo;
            var particella = tipo == LettoreEsterni.TipoParticella;
            var cambiato = false;
            cambiato |= Cambia(importatore.textureType, TextureImporterType.Default, v => importatore.textureType = v);
            if (cielo)
            {
                cambiato |= Cambia(importatore.textureShape, TextureImporterShape.TextureCube, v => importatore.textureShape = v);
                cambiato |= Cambia(importatore.generateCubemap, TextureImporterGenerateCubemap.Cylindrical,
                    v => importatore.generateCubemap = v);
                cambiato |= Cambia(importatore.sRGBTexture, false, v => importatore.sRGBTexture = v);
                cambiato |= Cambia(importatore.wrapMode, TextureWrapMode.Clamp, v => importatore.wrapMode = v);
                cambiato |= Cambia(importatore.mipmapEnabled, true, v => importatore.mipmapEnabled = v);
                cambiato |= Cambia(importatore.filterMode, FilterMode.Trilinear, v => importatore.filterMode = v);
            }
            else
            {
                cambiato |= Cambia(importatore.sRGBTexture, true, v => importatore.sRGBTexture = v);
                cambiato |= Cambia(importatore.mipmapEnabled, true, v => importatore.mipmapEnabled = v);
                cambiato |= Cambia(importatore.wrapMode, particella ? TextureWrapMode.Clamp : TextureWrapMode.Repeat,
                    v => importatore.wrapMode = v);
                cambiato |= Cambia(importatore.filterMode, FilterMode.Bilinear, v => importatore.filterMode = v);
                cambiato |= Cambia(importatore.anisoLevel, particella ? 0 : 2, v => importatore.anisoLevel = v);
                cambiato |= Cambia(importatore.npotScale, TextureImporterNPOTScale.None, v => importatore.npotScale = v);
                if (particella)
                    cambiato |= Cambia(importatore.alphaIsTransparency, true, v => importatore.alphaIsTransparency = v);
            }
            cambiato |= Cambia(importatore.maxTextureSize, limite, v => importatore.maxTextureSize = v);
            // Il cielo è un cubemap HDR: sul Web il formato automatico non comprime e pesa troppo,
            // quindi va in DXT1 (0,5 byte per pixel, sei facce), compatibile con WebGL.
            var formato = cielo ? TextureImporterFormat.DXT1 : TextureImporterFormat.Automatic;
            var limiteWeb = cielo ? config.LatoCieliWeb : limite;
            var piattaforma = importatore.GetPlatformTextureSettings("WebGL");
            if (!piattaforma.overridden || piattaforma.maxTextureSize != limiteWeb ||
                piattaforma.textureCompression != TextureImporterCompression.Compressed ||
                piattaforma.format != formato)
            {
                piattaforma.name = "WebGL";
                piattaforma.overridden = true;
                piattaforma.maxTextureSize = limiteWeb;
                piattaforma.textureCompression = TextureImporterCompression.Compressed;
                piattaforma.format = formato;
                importatore.SetPlatformTextureSettings(piattaforma);
                cambiato = true;
            }
            if (cambiato) importatore.SaveAndReimport();
            return cambiato;
        }

        /// <summary>
        /// Riaggancia texture e colori a tutti i materiali già generati: dopo il rimappaggio degli FBX i materiali
        /// incorporati non si caricano più, quindi serve ripassare dai file .mat in Generati/Esterni/Materiali.
        /// </summary>
        public static void AggiornaMateriali(ConfigEsterni config, IReadOnlyDictionary<string, string> texturePerNome)
        {
            if (!Directory.Exists(CartellaMateriali)) return;
            foreach (var percorso in Directory.GetFiles(CartellaMateriali, "*.mat"))
            {
                var nome = Path.GetFileNameWithoutExtension(percorso);
                var taglio = nome.IndexOf('_');
                if (taglio <= 0) continue;
                AssicuraMateriale(nome[..taglio], nome[(taglio + 1)..], config, texturePerNome);
            }
        }

        public static bool Modello(string percorso, string tipo, string fonte, ConfigEsterni config,
            IReadOnlyDictionary<string, string> texturePerNome)
        {
            var importatore = AssetImporter.GetAtPath(percorso) as ModelImporter;
            if (importatore == null) throw new InvalidDataException($"Manca il ModelImporter di {percorso}.");
            var cambiato = false;
            cambiato |= Cambia(importatore.generateMeshLods, true, v => importatore.generateMeshLods = v);
            // Corpi base, abiti e acconciature si leggono in peso d'osso per togliere il corpo sotto i vestiti.
            if (tipo is LettoreEsterni.TipoPersonaggio or LettoreEsterni.TipoDettaglio)
                cambiato |= Cambia(importatore.isReadable, true, v => importatore.isReadable = v);
            var umano = tipo == LettoreEsterni.TipoPersonaggio || tipo == LettoreEsterni.TipoAnimazione;
            var tipoRig = umano ? ModelImporterAnimationType.Human : ModelImporterAnimationType.Generic;
            cambiato |= Cambia(importatore.animationType, tipoRig, v => importatore.animationType = v);
            if (umano)
            {
                cambiato |= Cambia(importatore.avatarSetup, ModelImporterAvatarSetup.CreateFromThisModel,
                    v => importatore.avatarSetup = v);
                cambiato |= ApplicaOssaUmanoidi(importatore, percorso);
            }
            if (cambiato) importatore.SaveAndReimport();

            if (tipo == LettoreEsterni.TipoAnimazione)
                cambiato |= ApplicaClip(importatore, config);

            cambiato |= RimappaMateriali(importatore, percorso, fonte, config, texturePerNome);
            return cambiato;
        }

        /// <summary>
        /// Le ossa di Quaternius hanno i nomi dello mannequin Unreal (pelvis, hand_l, thigh_l...): l'automapping di
        /// Unity non riconosce tutte le ossa richieste, quindi la mappa si dà a mano.
        /// </summary>
        static bool ApplicaOssaUmanoidi(ModelImporter importatore, string percorso)
        {
            var descrizione = importatore.humanDescription;
            var scheletro = descrizione.skeleton != null && descrizione.skeleton.Length > 0
                ? descrizione.skeleton
                : ScheletroDaPrefab(percorso);
            var nomi = new HashSet<string>(scheletro.Select(s => s.name), StringComparer.Ordinal);
            var ossa = MappaOssa().Where(o => nomi.Contains(o.boneName)).ToArray();
            var uguali = descrizione.human != null && descrizione.human.Length == ossa.Length &&
                ossa.All(o => descrizione.human.Any(h => h.humanName == o.humanName && h.boneName == o.boneName));
            if (uguali && descrizione.skeleton != null && descrizione.skeleton.Length == scheletro.Length) return false;
            descrizione.skeleton = scheletro;
            descrizione.human = ossa;
            descrizione.upperArmTwist = 0.5f;
            descrizione.lowerArmTwist = 0.5f;
            descrizione.upperLegTwist = 0.5f;
            descrizione.lowerLegTwist = 0.5f;
            descrizione.armStretch = 0.05f;
            descrizione.legStretch = 0.05f;
            descrizione.feetSpacing = 0f;
            descrizione.hasTranslationDoF = false;
            importatore.humanDescription = descrizione;
            return true;
        }

        static SkeletonBone[] ScheletroDaPrefab(string percorso)
        {
            var radice = AssetDatabase.LoadAssetAtPath<GameObject>(percorso);
            if (radice == null) return Array.Empty<SkeletonBone>();
            return radice.GetComponentsInChildren<Transform>(true).Select(t => new SkeletonBone
            {
                name = t.name,
                position = t.localPosition,
                rotation = t.localRotation,
                scale = t.localScale,
            }).ToArray();
        }

        static HumanBone[] MappaOssa()
        {
            var coppie = new[]
            {
                ("Hips", "pelvis"), ("Spine", "spine_01"), ("Chest", "spine_02"), ("UpperChest", "spine_03"),
                ("Neck", "neck_01"), ("Head", "Head"),
                ("LeftShoulder", "clavicle_l"), ("LeftUpperArm", "upperarm_l"), ("LeftLowerArm", "lowerarm_l"),
                ("LeftHand", "hand_l"),
                ("RightShoulder", "clavicle_r"), ("RightUpperArm", "upperarm_r"), ("RightLowerArm", "lowerarm_r"),
                ("RightHand", "hand_r"),
                ("LeftUpperLeg", "thigh_l"), ("LeftLowerLeg", "calf_l"), ("LeftFoot", "foot_l"),
                ("LeftToes", "ball_l"),
                ("RightUpperLeg", "thigh_r"), ("RightLowerLeg", "calf_r"), ("RightFoot", "foot_r"),
                ("RightToes", "ball_r"),
            };
            return coppie.Select(c => new HumanBone
            {
                humanName = c.Item1,
                boneName = c.Item2,
                limit = new HumanLimit { useDefaultValues = true },
            }).ToArray();
        }

        static string NomeBreve(string takeName)
        {
            var taglio = takeName.LastIndexOf('|');
            return taglio >= 0 ? takeName[(taglio + 1)..] : takeName;
        }

        static bool ApplicaClip(ModelImporter importatore, ConfigEsterni config)
        {
            var ammessi = new HashSet<string>(config.ClipAnimazioni, StringComparer.Ordinal);
            var disponibili = importatore.defaultClipAnimations;
            var scelte = disponibili.Where(c => ammessi.Contains(NomeBreve(c.takeName))).Select(c =>
            {
                var breve = NomeBreve(c.takeName);
                c.name = breve;
                c.loopTime = breve.EndsWith("_Loop", StringComparison.Ordinal);
                return c;
            }).ToArray();
            var attuali = importatore.clipAnimations;
            if (UgualiClip(attuali, scelte)) return false;
            importatore.clipAnimations = scelte;
            importatore.SaveAndReimport();
            return true;
        }

        static bool UgualiClip(ModelImporterClipAnimation[] a, ModelImporterClipAnimation[] b)
        {
            if (a == null || b == null) return (a?.Length ?? 0) == (b?.Length ?? 0);
            if (a.Length != b.Length) return false;
            for (var i = 0; i < a.Length; i++)
                if (NomeBreve(a[i].takeName) != NomeBreve(b[i].takeName) || a[i].name != b[i].name ||
                    a[i].loopTime != b[i].loopTime) return false;
            return true;
        }

        static bool RimappaMateriali(ModelImporter importatore, string percorso, string fonte, ConfigEsterni config,
            IReadOnlyDictionary<string, string> texturePerNome)
        {
            AssetGenerati.AssicuraCartella(CartellaMateriali);
            var incorporati = AssetDatabase.LoadAllAssetsAtPath(percorso).OfType<Material>()
                .Where(m => m != null).GroupBy(m => m.name).Select(g => g.First()).ToList();
            if (incorporati.Count == 0) return false;
            var mappa = importatore.GetExternalObjectMap();
            var cambiato = false;
            foreach (var incorporato in incorporati)
            {
                var materiale = AssicuraMateriale(fonte, incorporato.name, config, texturePerNome);
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), incorporato.name);
                if (mappa.TryGetValue(id, out var gia) && gia == materiale) continue;
                importatore.AddRemap(id, materiale);
                cambiato = true;
            }
            if (cambiato) importatore.SaveAndReimport();
            return cambiato;
        }

        static Material AssicuraMateriale(string fonte, string nome, ConfigEsterni config,
            IReadOnlyDictionary<string, string> texturePerNome)
        {
            var percorso = $"{CartellaMateriali}/{Sanifica(fonte)}_{Sanifica(nome)}.mat";
            var shader = Shader.Find(config.ShaderMateriale) ?? throw new InvalidOperationException(
                $"Manca lo shader {config.ShaderMateriale}.");
            var percorsoTexture = TrovaTexture(nome, texturePerNome);
            var texture = string.IsNullOrEmpty(percorsoTexture) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(percorsoTexture);
            var colore = config.ColoreMateriale(nome, texture != null);
            var materiale = AssetDatabase.LoadAssetAtPath<Material>(percorso);
            if (materiale == null)
            {
                materiale = new Material(shader) { name = Path.GetFileNameWithoutExtension(percorso) };
                Imposta(materiale, texture, colore);
                AssetDatabase.CreateAsset(materiale, percorso);
                return materiale;
            }
            if (materiale.shader != shader || materiale.GetTexture("_BaseMap") != texture ||
                materiale.GetColor("_BaseColor") != colore)
            {
                materiale.shader = shader;
                Imposta(materiale, texture, colore);
                EditorUtility.SetDirty(materiale);
            }
            return materiale;
        }

        static void Imposta(Material materiale, Texture2D texture, Color colore)
        {
            if (materiale.HasProperty("_BaseColor")) materiale.SetColor("_BaseColor", colore);
            if (materiale.HasProperty("_BaseMap")) materiale.SetTexture("_BaseMap", texture);
            foreach (var proprieta in new[] { "_BumpMap", "_SpecGlossMap", "_MetallicGlossMap", "_OcclusionMap" })
                if (materiale.HasProperty(proprieta)) materiale.SetTexture(proprieta, null);
        }

        static string TrovaTexture(string nomeMateriale, IReadOnlyDictionary<string, string> texturePerNome)
        {
            var nome = nomeMateriale.StartsWith("MI_", StringComparison.Ordinal) ? nomeMateriale.Substring(3) : nomeMateriale;
            if (nome.EndsWith("_Vertex", StringComparison.Ordinal)) nome = nome[..^"_Vertex".Length];
            if (nome.EndsWith("_Wear", StringComparison.Ordinal)) nome = nome[..^"_Wear".Length];
            var chiave = nome switch
            {
                "Banner" => "T_Trim_Cloth_BaseColor",
                "Vine" => "T_VineLeaf",
                "Superhero_Male" => "T_Superhero_Male_Ligh",
                "Superhero_Female" => "T_Superhero_Female_Light_BaseColor",
                "Eyes" => "T_Eye_Brown",
                _ => $"T_{nome}_BaseColor",
            };
            return texturePerNome.TryGetValue(chiave, out var percorso) ? percorso : null;
        }

        static string Sanifica(string nome)
        {
            foreach (var c in Path.GetInvalidFileNameChars()) nome = nome.Replace(c, '_');
            return nome.Replace(' ', '_');
        }

        static bool Cambia<T>(T attuale, T voluto, Action<T> applica)
        {
            if (EqualityComparer<T>.Default.Equals(attuale, voluto)) return false;
            applica(voluto);
            return true;
        }
    }
}
