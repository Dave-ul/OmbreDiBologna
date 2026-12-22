using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Costruisce le animazioni delle figure (prompt 9.5, passo A): estrae le clip usate dagli FBX in asset .anim
    /// (senza curve inutili e con chiavi ridotte), scrive le clip da codice di <see cref="PoseFigura"/>, misura da
    /// codice la velocità naturale della locomozione, fa il controller unico e lo assegna ai prefab delle figure.
    /// </summary>
    public static class CostruttoreAnimazioni
    {
        public const string Cartella = AssetGenerati.Radice + "/Personaggi/Animazioni";
        public const string PercorsoController = Cartella + "/Figura.controller";
        const string Fbx1 = "Assets/OmbreDiBologna/Esterni/Quaternius/Animazioni/UAL1_Standard.fbx";
        const string Fbx2 = "Assets/OmbreDiBologna/Esterni/Quaternius/Animazioni/UAL2_Standard.fbx";
        const string NomeConfig = "ConfigAnimazioni";
        /// <summary>Un piede è in appoggio finché la punta sta entro questa quota dal suo punto più basso (m).</summary>
        public const float QuotaAppoggio = 0.02f;
        const int CampioniPasso = 96;

        /// <summary>Clip di Quaternius per ogni stato singolo (le due miscele stanno a parte).</summary>
        static readonly Dictionary<AnimazioneFigura, string> DaQuaternius = new Dictionary<AnimazioneFigura, string>
        {
            { AnimazioneFigura.Salto, "Jump_Start" },
            { AnimazioneFigura.Volo, "Jump_Loop" },
            { AnimazioneFigura.Atterraggio, "Jump_Land" },
            { AnimazioneFigura.Scivolata, "Slide_Loop" },
            { AnimazioneFigura.Galleggia, "Swim_Idle_Loop" },
            { AnimazioneFigura.Nuoto, "Swim_Fwd_Loop" },
            { AnimazioneFigura.AttaccoSpada, "Sword_Attack" },
            { AnimazioneFigura.InGuardia, "Sword_Idle" },
            { AnimazioneFigura.Schivata, "Sword_Dash" },
            { AnimazioneFigura.Colpito, "Hit_Chest" },
            { AnimazioneFigura.CadutaIndietro, "Death01" },
            { AnimazioneFigura.FurtivoPiombata, "NinjaJump_Land" },
            { AnimazioneFigura.FurtivoVittima, "LayToIdle" },
            { AnimazioneFigura.Lancio, "OverhandThrow" },
            { AnimazioneFigura.Seduto, "Sitting_Idle_Loop" },
            { AnimazioneFigura.BracciaConserte, "Idle_FoldArms_Loop" },
        };

        static VoceLocomozione[] LocomozioneClips => new[]
        {
            new VoceLocomozione { NomeStato = "Fermo", Clip = Clip("Idle_Loop") },
            new VoceLocomozione { NomeStato = "Camminata", Clip = Clip("Walk_Loop") },
            new VoceLocomozione { NomeStato = "CorsaLeggera", Clip = Clip("Jog_Fwd_Loop") },
            new VoceLocomozione { NomeStato = "Corsa", Clip = Clip("Sprint_Loop") },
        };

        static VoceLocomozione[] AccovacciataClips => new[]
        {
            new VoceLocomozione { NomeStato = "Fermo", Clip = Clip("Crouch_Idle_Loop") },
            new VoceLocomozione { NomeStato = "Cammino", Clip = Clip("Crouch_Fwd_Loop") },
        };

        /// <summary>Carica la configurazione già costruita (o la costruisce se manca).</summary>
        public static ConfigAnimazioni Config()
        {
            var config = AssetDatabase.LoadAssetAtPath<ConfigAnimazioni>($"{AssetGenerati.CartellaConfig}/{NomeConfig}.asset");
            if (config == null) config = Costruisci();
            return config;
        }

        static AnimationClip Clip(string nome)
        {
            var percorso = $"{Cartella}/{nome}.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(percorso);
            if (clip == null) throw new InvalidOperationException($"Manca la clip {percorso}: lancia prima CostruttoreAnimazioni.");
            return clip;
        }

        [MenuItem("Ombre/Animazioni/Costruisci")]
        public static ConfigAnimazioni Costruisci()
        {
            AssetGenerati.AssicuraCartella(Cartella);
            var origine = ClipOrigine();
            foreach (var nome in ClipQuaternius())
            {
                if (!origine.TryGetValue(nome, out var sorgente)) throw new InvalidOperationException($"Manca la clip {nome} negli FBX di Quaternius.");
                Salva(Estrai(sorgente, nome));
            }
            var daCodice = PoseFigura.Tutte(AssetGenerati.Configurazione<ConfigArrampicata>("ConfigArrampicata"));
            using (var figura = new FiguraDiProva(RuoloFigura.Lucio))
            using (var autore = new ClipDaCodice(figura.Oggetto, Clip("Idle_Loop")))
                foreach (var definizione in daCodice) Salva(autore.Crea(definizione));
            TogliNonUsate(daCodice);
            AssetDatabase.SaveAssets();

            var config = ConfigPredefinita(daCodice);
            MisuraVelocitaNaturali(config);
            var controller = CreaController(config);
            AssegnaControllerAiPrefab(controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Animazioni] {ClipQuaternius().Count + daCodice.Count} clip, {MemoriaClip() / 1024} KB in memoria");
            return config;
        }

        /// <summary>Per il batchmode: rifà clip, configurazione e controller.</summary>
        public static void DaRigaDiComando() => Costruisci();

        /// <summary>Memoria vera di tutte le clip (byte).</summary>
        public static long MemoriaClip() => AssetDatabase.FindAssets("t:AnimationClip", new[] { Cartella })
            .Sum(id => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(id))));

        /// <summary>Scrive la clip tenendo l'asset che c'è: i riferimenti di controller e configurazione restano buoni.</summary>
        static void Salva(AnimationClip clip)
        {
            var percorso = $"{Cartella}/{clip.name}.anim";
            var esistente = AssetDatabase.LoadAssetAtPath<AnimationClip>(percorso);
            if (esistente == null)
            {
                AssetDatabase.CreateAsset(clip, percorso);
                return;
            }
            EditorUtility.CopySerialized(clip, esistente);
            UnityEngine.Object.DestroyImmediate(clip);
        }

        static void TogliNonUsate(List<ClipPose> daCodice)
        {
            var usate = ClipQuaternius();
            foreach (var definizione in daCodice) usate.Add(definizione.Nome);
            foreach (var file in Directory.GetFiles(Cartella, "*.anim"))
                if (!usate.Contains(Path.GetFileNameWithoutExtension(file))) AssetDatabase.DeleteAsset(file.Replace('\\', '/'));
        }

        /// <summary>Le clip dentro gli FBX, una per nome.</summary>
        static Dictionary<string, AnimationClip> ClipOrigine()
        {
            var mappa = new Dictionary<string, AnimationClip>(StringComparer.Ordinal);
            foreach (var fbx in new[] { Fbx1, Fbx2 })
            foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>())
                if (!clip.name.StartsWith("__preview__", StringComparison.Ordinal)) mappa[clip.name] = clip;
            return mappa;
        }

        static HashSet<string> ClipQuaternius()
        {
            var nomi = new HashSet<string>(StringComparer.Ordinal);
            foreach (var nome in DaQuaternius.Values) nomi.Add(nome);
            foreach (var voce in ConfigAnimazioni.LocomozionePredefinita()) nomi.Add(NomeClipLocomozione(voce.NomeStato));
            foreach (var voce in ConfigAnimazioni.AccovacciataPredefinita()) nomi.Add(NomeClipLocomozioneAccovacciata(voce.NomeStato));
            return nomi;
        }

        static string NomeClipLocomozione(string stato) => stato switch
        {
            "Camminata" => "Walk_Loop",
            "CorsaLeggera" => "Jog_Fwd_Loop",
            "Corsa" => "Sprint_Loop",
            _ => "Idle_Loop",
        };

        static string NomeClipLocomozioneAccovacciata(string stato) =>
            stato == "Cammino" ? "Crouch_Fwd_Loop" : "Crouch_Idle_Loop";

        /// <summary>Copia la clip dell'FBX con meno chiavi, senza curve inutili e con la radice nella posa.</summary>
        static AnimationClip Estrai(AnimationClip sorgente, string nome)
        {
            var clip = new AnimationClip { name = nome, frameRate = sorgente.frameRate };
            var tempi = CurveAnimazione.Tempi(sorgente.length, sorgente.frameRate);
            foreach (var binding in AnimationUtility.GetCurveBindings(sorgente))
            {
                if (binding.type != typeof(Animator) || CurveAnimazione.Inutile(binding.propertyName)) continue;
                var curva = AnimationUtility.GetEditorCurve(sorgente, binding);
                AnimationUtility.SetEditorCurve(clip, binding, CurveAnimazione.Riduci(tempi, tempi.Select(curva.Evaluate).ToArray(),
                    CurveAnimazione.Tolleranza(binding.propertyName)));
            }
            CurveAnimazione.RadiceNellaPosa(clip, sorgente.isLooping || nome.Contains("_Loop"), false);
            return clip;
        }

        static ConfigAnimazioni ConfigPredefinita(List<ClipPose> daCodice)
        {
            var config = AssetGenerati.Configurazione<ConfigAnimazioni>(NomeConfig);
            config.Voci = ConfigAnimazioni.VociPredefinite();
            foreach (var (quale, nome) in DaQuaternius) config.Voce(quale).Clip = Clip(nome);
            foreach (var definizione in daCodice)
            {
                var voce = config.Voce(Enum.Parse<AnimazioneFigura>(definizione.Nome));
                voce.Clip = Clip(definizione.Nome);
                if (definizione.Colpo > 0f) voce.MomentoColpo = definizione.Colpo;
            }
            config.Locomozione = LocomozioneClips;
            config.Accovacciata = AccovacciataClips;
            // Chi viene colpito alle spalle va da in piedi a terra: la clip che si rialza, al contrario.
            var vittima = config.Voce(AnimazioneFigura.FurtivoVittima);
            vittima.Inizio = vittima.Clip.length;
            vittima.Fine = 0f;
            using (var figura = new FiguraDiProva(RuoloFigura.Lucio))
            using (var campione = new CampioneAnimazione(figura.Oggetto))
                foreach (var quale in new[] { AnimazioneFigura.AttaccoSpada, AnimazioneFigura.Lancio })
                    config.Voce(quale).MomentoColpo = ManoPiuAvanti(config.Voce(quale).Clip, campione);
            var combattimento = AssetGenerati.Configurazione<ConfigCombattimento>("ConfigCombattimento");
            config.Voce(AnimazioneFigura.FurtivoColpo).FrazioneColpo = combattimento.MomentoColpoFurtivo / combattimento.DurataFurtivo;
            EditorUtility.SetDirty(config);
            return config;
        }

        /// <summary>Il punto della clip (0-1) in cui la mano destra è più avanti: lì arriva il colpo.</summary>
        static float ManoPiuAvanti(AnimationClip clip, CampioneAnimazione campione)
        {
            var migliore = 0f;
            var avanti = float.MinValue;
            for (var c = 0; c <= CampioniPasso; c++)
            {
                campione.Metti(clip, clip.length * c / CampioniPasso);
                var z = campione.Osso("hand_r").position.z;
                if (z <= avanti) continue;
                avanti = z;
                migliore = c / (float)CampioniPasso;
            }
            return migliore;
        }

        /// <summary>Misura da codice la velocità a cui ogni passo sta fermo a terra.</summary>
        static void MisuraVelocitaNaturali(ConfigAnimazioni config)
        {
            using var figura = new FiguraDiProva(RuoloFigura.Lucio);
            using var campione = new CampioneAnimazione(figura.Oggetto);
            foreach (var voce in config.Locomozione.Concat(config.Accovacciata))
            {
                voce.VelocitaNaturale = IsIdle(voce.Clip) ? 0f : Misura(voce.Clip, campione);
                Debug.Log($"[Animazioni] {voce.Clip.name}: {voce.VelocitaNaturale:0.00} m/s");
            }
            EditorUtility.SetDirty(config);
        }

        static bool IsIdle(AnimationClip clip) =>
            clip.name.IndexOf("Idle", StringComparison.OrdinalIgnoreCase) >= 0;

        /// <summary>
        /// Velocità naturale: quanto corre all'indietro, rispetto al corpo, il piede in appoggio. È in appoggio il piede entro
        /// <see cref="QuotaAppoggio"/> dal suo punto più basso; la mediana toglie i fotogrammi in cui tocca o si stacca.
        /// </summary>
        static float Misura(AnimationClip clip, CampioneAnimazione campione)
        {
            var durata = Mathf.Max(0.01f, clip.length);
            var passo = durata / CampioniPasso;
            var velocita = new List<float>();
            foreach (var nome in new[] { "ball_l", "ball_r" })
            {
                var punti = new Vector3[CampioniPasso + 1];
                for (var c = 0; c <= CampioniPasso; c++)
                {
                    campione.Metti(clip, durata * c / CampioniPasso);
                    punti[c] = campione.Osso(nome).position;
                }
                var basso = punti.Min(p => p.y);
                for (var c = 0; c < CampioniPasso; c++)
                    if (Mathf.Max(punti[c].y, punti[c + 1].y) < basso + QuotaAppoggio)
                        velocita.Add((punti[c].z - punti[c + 1].z) / passo);
            }
            if (velocita.Count == 0) return 0f;
            velocita.Sort();
            return Mathf.Max(0f, velocita[velocita.Count / 2]);
        }

        static AnimatorController CreaController(ConfigAnimazioni config)
        {
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(PercorsoController) != null)
                AssetDatabase.DeleteAsset(PercorsoController);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(PercorsoController);
            controller.AddParameter(config.ParametroVelocita, AnimatorControllerParameterType.Float);
            controller.AddParameter(config.ParametroRitmo, AnimatorControllerParameterType.Float);
            controller.AddParameter("VelocitaAccovacciata", AnimatorControllerParameterType.Float);
            var macchina = controller.layers[0].stateMachine;
            var stati = new Dictionary<AnimazioneFigura, AnimatorState>();
            foreach (AnimazioneFigura quale in Enum.GetValues(typeof(AnimazioneFigura)))
            {
                var voce = config.Voce(quale);
                var nome = voce.NomeStato;
                var stato = macchina.AddState(nome);
                stato.writeDefaultValues = true;
                if (quale == AnimazioneFigura.Locomozione)
                    stato.motion = CreaMiscela(nome, config.Locomozione, config.ParametroVelocita);
                else if (quale == AnimazioneFigura.Accovacciata)
                    stato.motion = CreaMiscela(nome, config.Accovacciata, "VelocitaAccovacciata");
                else stato.motion = voce.Clip;
                if (quale is AnimazioneFigura.Locomozione or AnimazioneFigura.Accovacciata)
                {
                    stato.speedParameterActive = true;
                    stato.speedParameter = config.ParametroRitmo;
                }
                if (voce.GuidataDalProgresso)
                {
                    var parametro = config.ParametroProgressoDi(quale);
                    controller.AddParameter(parametro, AnimatorControllerParameterType.Float);
                    stato.timeParameterActive = true;
                    stato.timeParameter = parametro;
                }
                stati[quale] = stato;
            }
            macchina.defaultState = stati[AnimazioneFigura.Locomozione];
            EditorUtility.SetDirty(controller);
            return controller;
        }

        static BlendTree CreaMiscela(string nome, VoceLocomozione[] voci, string parametro)
        {
            var albero = new BlendTree
            {
                name = nome + " Miscela",
                blendType = BlendTreeType.Simple1D,
                blendParameter = parametro,
                useAutomaticThresholds = false,
            };
            AssetDatabase.AddObjectToAsset(albero, PercorsoController);
            var soglie = new float[voci.Length];
            for (var i = 0; i < voci.Length; i++) soglie[i] = i;
            albero.children = voci.Select((v, i) => new ChildMotion
            {
                motion = v.Clip,
                threshold = soglie[i],
                timeScale = 1f,
                directBlendParameter = "Velocita",
            }).ToArray();
            EditorUtility.SetDirty(albero);
            return albero;
        }

        static void AssegnaControllerAiPrefab(AnimatorController controller)
        {
            var cartella = CostruttoreFigure.Cartella;
            if (!Directory.Exists(cartella)) return;
            foreach (var file in Directory.GetFiles(cartella, "*.prefab"))
            {
                var nome = Path.GetFileNameWithoutExtension(file);
                var taglio = nome.LastIndexOf('_');
                if (taglio <= 0) continue;
                if (!Enum.TryParse<RuoloFigura>(nome[..taglio], out var ruolo)) continue;
                var contenuto = PrefabUtility.LoadPrefabContents(file.Replace('\\', '/'));
                var animator = contenuto.GetComponent<Animator>();
                if (animator != null)
                {
                    animator.runtimeAnimatorController = controller;
                    animator.applyRootMotion = false;
                    animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                    PrefabUtility.SaveAsPrefabAsset(contenuto, file.Replace('\\', '/'));
                }
                PrefabUtility.UnloadPrefabContents(contenuto);
            }
        }
    }
}
