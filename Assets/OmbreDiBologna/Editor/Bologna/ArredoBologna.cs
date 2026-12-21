using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Posa l'arredo delle strade nel 1506 (prompt 9.3, passo D): botti, casse, secchi, panche, cataste, sacchi,
    /// carri, pozzi, panni stesi, stenditoi e edicole votive attorno ai lumi. I posti vengono da
    /// <see cref="DisposizioneArredo"/>; i pezzi finiscono nelle celle della mesh unita con livello Dettagli, i
    /// pochi solidi hanno un BoxCollider basso a parte.
    /// </summary>
    public static class ArredoBologna
    {
        const string NomeRadice = "Arredo delle strade";
        const string PrefissoMesh = "Bologna_Arredo";
        const string CartellaPrefab = "Assets/OmbreDiBologna/Generati/Esterni/Alleggeriti/Quaternius/Oggetti/";
        const int TriangoliMassimiPrefab = 300;
        /// <summary>I posti scritti per le fotografie: sta fra i file rigenerati dal builder, fuori da git.</summary>
        public const string FilePosti = "Assets/OmbreDiBologna/Generati/MeshUnite/PostiArredo.tsv";
        static readonly Color BluTela = new(0.17f, 0.27f, 0.42f);
        static readonly Color RossaTela = new(0.5f, 0.14f, 0.12f);
        static readonly Color BiancaTela = new(0.82f, 0.8f, 0.74f);
        static readonly Color AvorioTela = new(0.85f, 0.79f, 0.6f);
        static readonly string[] NomiPuntiMissione =
        {
            "Partenza", "Nerina", "Sassoferri", "Bice", "Marescotti", "Torrani", "Michelangelo", "Ermes", "Ferracane",
            "Gherardo", "Corteo", "Inseguitore", "Ser Anselmo", "Papa", "Scala", "Piolo",
        };

        public static string Costruisci(Transform radice, PiantaStorica pianta, CittaStorica disposta, OpereBologna opere,
            CostruttoreLuoghi luoghi, ConfigCitta citta, MaterialiCitta materiali, ConfigMateriali stile, FonteMateriali fonte,
            ArchivioMeshUnite archivio, ConfigArredo config, ConfigDettagli dettagli)
        {
            if (config == null) config = ConfigArredo.Predefinita();
            var errori = config.Errori();
            if (errori.Count > 0) throw new System.InvalidOperationException("ConfigArredo: " + string.Join(" ", errori));
            var configAtmosfera = AssetGenerati.Configurazione<ConfigAtmosfera>("ConfigAtmosfera");
            var dati = new DatiArredo
            {
                Pianta = pianta, Citta = disposta,
                Lumi = PostiLuci.Lumi(disposta.Isolati.SelectMany(i => i.Case), citta.ProfonditaPortico, configAtmosfera),
                Tintorie = opere.Opifici.Tintorie,
                IngombriLuoghi = opere.Ingombri().Concat(luoghi.Ingombri()).ToList(),
                ConfigCitta = citta, ConfigDettagli = dettagli,
            };
            RaccogliPuntiMissione(dati);
            var posti = DisposizioneArredo.Disponi(dati, config);
            if (posti.Count == 0) return "nessun oggetto";
            var tinte = new Dictionary<MaterialeArredo, Material>
            {
                [MaterialeArredo.Legno] = materiali.Cornice,
                [MaterialeArredo.Pietra] = materiali.Cornice,
                [MaterialeArredo.Coppi] = materiali.Coppi,
                [MaterialeArredo.Mattone] = materiali.Mattone,
                [MaterialeArredo.Atlante] = materiali.Atlante,
                [MaterialeArredo.TelaBlu] = MaterialiPalestra.TintaUnita("Arredo_TelaBlu", BluTela),
                [MaterialeArredo.TelaRossa] = MaterialiPalestra.TintaUnita("Arredo_TelaRossa", RossaTela),
                [MaterialeArredo.TelaBianca] = MaterialiPalestra.TintaUnita("Arredo_TelaBianca", BiancaTela),
                [MaterialeArredo.TelaAvorio] = MaterialiPalestra.TintaUnita("Arredo_TelaAvorio", AvorioTela),
            };
            var gruppo = new GameObject(NomeRadice) { isStatic = true }.transform;
            gruppo.SetParent(radice, false);
            var provvisorie = new List<Mesh>();
            var falliti = new List<string>();
            Prefabbricati.Clear();
            var usatiPrefab = 0;
            var usatiCodice = 0;
            foreach (var posto in posti)
                CreaPosto(gruppo, posto, config, materiali, tinte, provvisorie, falliti, ref usatiPrefab, ref usatiCodice);
            var configDettagli = dettagli ?? AssetGenerati.Configurazione<ConfigDettagli>("ConfigDettagli");
            UnioneIsolato.Unisci(gruppo, PrefissoMesh, archivio, stile, configDettagli);
            foreach (var mesh in provvisorie) Object.DestroyImmediate(mesh);
            CreaCollider(gruppo, posti);
            ScriviPosti(posti, config);
            var perTipo = string.Join(", ", posti.GroupBy(p => p.Tipo).OrderBy(g => g.Key.ToString())
                .Select(g => $"{g.Key} {g.Count()}"));
            var conPrefab = Prefabbricati.Where(p => p.Value.Dati != null)
                .Select(p => $"{p.Key} livello {p.Value.Livello} ({p.Value.Triangoli} triangoli)");
            var stenditoi = posti.Count(p => p.Tipo == TipoArredo.Stenditoi);
            var edicole = posti.Count(p => p.Tipo == TipoArredo.Edicola);
            var lumi = dati.Lumi.Count(l => l.Tipo == TipoLuce.Lume);
            var reso = $"{posti.Count} oggetti ({perTipo}); edicole {edicole} su {lumi} lumi; " +
                       $"stenditoi {stenditoi} su {dati.Tintorie.Count} tintorie; " +
                       $"prefab Quaternius {usatiPrefab} oggetti da " +
                       $"{conPrefab.Count()} tipi ({string.Join(", ", conPrefab)}), forme da codice {usatiCodice}";
            if (falliti.Count > 0) reso += $"; forme da codice perché: {string.Join(", ", falliti.Distinct())}";
            return reso;
        }

        static void RaccogliPuntiMissione(DatiArredo dati)
        {
            void Aggiungi(Vector3 p) => dati.PuntiVietati.Add(new Vector2(p.x, p.z));
            foreach (var comportamento in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (comportamento is IBersaglioMissione bersaglio) Aggiungi(bersaglio.Posizione);
                if (comportamento is PuntoTuffo tuffo)
                {
                    var d = tuffo.Dati;
                    Aggiungi(d.Partenza);
                    Aggiungi(d.Bersaglio);
                }
            }
            foreach (var guardia in Object.FindObjectsByType<Guardia>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Aggiungi(guardia.transform.position);
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (NomiPuntiMissione.Any(n => t.name.Contains(n))) Aggiungi(t.position);
                if (t.name.StartsWith("Area") && t.parent != null && t.parent.name.Contains("NavMesh"))
                {
                    var box = t.GetComponent<BoxCollider>();
                    if (box != null)
                    {
                        var b = box.bounds;
                        dati.RiquadriNavMesh.Add(new Rettangolo(b.min.x, b.min.z, b.max.x, b.max.z));
                    }
                }
            }
        }

        static void CreaPosto(Transform gruppo, PostoArredo posto, ConfigArredo config, MaterialiCitta materiali,
            Dictionary<MaterialeArredo, Material> tinte, List<Mesh> provvisorie, List<string> falliti,
            ref int usatiPrefab, ref int usatiCodice)
        {
            var radice = new GameObject(posto.Tipo.ToString()).transform;
            radice.SetParent(gruppo, false);
            radice.localPosition = new Vector3(posto.Posizione.x, 0f, posto.Posizione.y);
            radice.localRotation = Quaternion.Euler(0f, posto.Imbardata, 0f);
            if (provaPrefab(posto, config, materiali, radice, provvisorie, falliti, ref usatiPrefab)) return;
            usatiCodice++;
            foreach (var parte in FormeArredo.Crea(posto.Tipo, posto, config))
                Pezzo(radice, parte.Nome, parte.Dati, RuoloDi(parte.Materiale), tinte[parte.Materiale], provvisorie, parte.Riquadro);
        }

        static RuoloMateriale RuoloDi(MaterialeArredo materiale) => materiale switch
        {
            MaterialeArredo.Coppi => RuoloMateriale.Coppi,
            MaterialeArredo.Mattone => RuoloMateriale.Mattone,
            MaterialeArredo.Pietra => RuoloMateriale.Pietra,
            MaterialeArredo.Atlante => RuoloMateriale.Atlante,
            _ => RuoloMateriale.Legno,
        };

        sealed class Prefabbricato
        {
            public DatiMesh Dati;
            public int Livello;
            public int Triangoli;
            public string Motivo;
        }

        /// <summary>I prefabbricati già letti, per voce: la mesh si legge una volta sola per tipo.</summary>
        static readonly Dictionary<string, Prefabbricato> Prefabbricati = new();

        /// <summary>Prova a usare la mesh di un prefab Quaternius: il livello più ricco entro 300 triangoli.</summary>
        static bool provaPrefab(PostoArredo posto, ConfigArredo config, MaterialiCitta materiali, Transform radice,
            List<Mesh> provvisorie, List<string> falliti, ref int usati)
        {
            var voce = VocePrefab(posto.Tipo);
            if (voce == null) return false;
            if (!Prefabbricati.TryGetValue(voce, out var preparato))
            {
                preparato = PreparaPrefab(voce, posto, config);
                Prefabbricati[voce] = preparato;
            }
            if (preparato.Dati == null)
            {
                falliti.Add(preparato.Motivo);
                return false;
            }
            var pezzo = new DettaglioMesh { Nome = voce, Ruolo = RuoloMateriale.Legno, Dati = preparato.Dati, Dettaglio = true };
            PezziDettaglio.Crea(radice, pezzo, materiali.Cornice, provvisorie, true);
            usati++;
            return true;
        }

        /// <summary>
        /// Botti e sacchi no: i livelli leggeri di quei modelli, ridotti da Unity, perdono la forma.
        /// </summary>
        static string VocePrefab(TipoArredo tipo) => tipo switch
        {
            TipoArredo.Cassa => "Crate_Wooden",
            TipoArredo.Secchio => "Bucket_Wooden_1",
            TipoArredo.Panca => "Bench",
            _ => null,
        };

        /// <summary>La matrice del MeshFilter rispetto alla radice del prefab, con la radice tenuta come origine.</summary>
        public static Matrix4x4 MatriceFiltro(Transform radice, Transform filtro) => filtro.localToWorldMatrix;

        static Prefabbricato PreparaPrefab(string voce, PostoArredo posto, ConfigArredo config)
        {
            var prefab = CaricaPrefab(voce);
            if (prefab == null) return new Prefabbricato { Motivo = $"{voce}: prefab assente" };
            var istanza = Object.Instantiate(prefab);
            try
            {
                Mesh migliore = null;
                Matrix4x4 matrice = Matrix4x4.identity;
                var livello = -1;
                var triangoli = 0;
                var minimo = 0;
                foreach (var filtro in istanza.GetComponentsInChildren<MeshFilter>(true))
                {
                    var mesh = filtro.sharedMesh;
                    if (mesh == null) continue;
                    var lodi = AlleggeritiEsterni.Lodi(mesh);
                    var scelto = SceltaLodArredo.Livello(lodi, TriangoliMassimiPrefab);
                    if (scelto < 0)
                    {
                        var leggero = SceltaLodArredo.TriangoliMinimi(lodi);
                        if (minimo == 0 || leggero < minimo) minimo = leggero;
                        continue;
                    }
                    if (migliore == null || lodi[scelto] > triangoli)
                    {
                        migliore = mesh;
                        matrice = MatriceFiltro(istanza.transform, filtro.transform);
                        livello = scelto;
                        triangoli = lodi[scelto];
                    }
                }
                if (migliore == null)
                    return new Prefabbricato
                    {
                        Motivo = minimo > 0
                            ? $"{voce}: il livello più leggero ha {minimo} triangoli (tetto {TriangoliMassimiPrefab})"
                            : $"{voce}: mesh non leggibile",
                    };
                return new Prefabbricato
                {
                    Dati = DatiDelPrefab(migliore, livello, matrice, posto, config, MisuraUnitaria(posto, config)),
                    Livello = livello, Triangoli = triangoli,
                };
            }
            finally
            {
                Object.DestroyImmediate(istanza);
            }
        }

        public static GameObject CaricaPrefab(string voce)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CartellaPrefab + voce + ".fbx.prefab");
            if (prefab != null) return prefab;
            foreach (var guid in AssetDatabase.FindAssets(voce + " t:Prefab", new[] { CartellaPrefab.TrimEnd('/') }))
            {
                var percorso = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileName(percorso).StartsWith(voce + "."))
                    return AssetDatabase.LoadAssetAtPath<GameObject>(percorso);
            }
            return null;
        }

        /// <summary>
        /// Il livello scelto portato nello spazio del posto: la panca gira di 90 gradi se il lato lungo è su Z,
        /// la scala resta uniforme (le proporzioni non si stirano) e il fondo appoggia a quota zero.
        /// </summary>
        static Vector2 MisuraUnitaria(PostoArredo posto, ConfigArredo c) => posto.Tipo switch
        {
            TipoArredo.Botte => new Vector2(c.LatoBotte, c.LatoBotte),
            TipoArredo.Cassa => new Vector2(c.LatoCassa, c.ProfonditaCassa),
            TipoArredo.Secchio => new Vector2(c.LatoSecchio, c.LatoSecchio),
            TipoArredo.Panca => new Vector2(c.LunghezzaPanca, c.ProfonditaPanca),
            TipoArredo.SaccoCesta => new Vector2(c.LarghezzaSacco, c.ProfonditaSacco),
            _ => posto.Misura,
        };

        static DatiMesh DatiDelPrefab(Mesh mesh, int livello, Matrix4x4 matrice, PostoArredo posto, ConfigArredo config,
            Vector2 misura)
        {
            var (punti, normali) = GeometriaPrefabArredo.Trasforma(mesh, matrice);
            if (punti.Length == 0) return new DatiMesh();
            var prima = new Bounds(punti[0], Vector3.zero);
            foreach (var punto in punti) prima.Encapsulate(punto);
            var rotazione = SceltaLodArredo.GiraDiNovanta(prima.size, posto.Tipo)
                ? Quaternion.Euler(0f, 90f, 0f)
                : Quaternion.identity;
            var trasformati = new Vector3[punti.Length];
            var normaliRuotate = new Vector3[punti.Length];
            var confini = new Bounds(rotazione * punti[0], Vector3.zero);
            for (var i = 0; i < punti.Length; i++)
            {
                trasformati[i] = rotazione * punti[i];
                confini.Encapsulate(trasformati[i]);
                normaliRuotate[i] = rotazione * normali[i];
            }
            var scala = Mathf.Min(misura.x / Mathf.Max(0.001f, confini.size.x),
                Mathf.Min(posto.Altezza / Mathf.Max(0.001f, confini.size.y), misura.y / Mathf.Max(0.001f, confini.size.z)));
            var centro = new Vector3(confini.center.x, confini.min.y, confini.center.z);
            for (var i = 0; i < trasformati.Length; i++) trasformati[i] = (trasformati[i] - centro) * scala;
            var dati = new DatiMesh();
            for (var sotto = 0; sotto < mesh.subMeshCount; sotto++)
            {
                var indici = mesh.GetIndices(sotto, livello);
                for (var i = 0; i + 2 < indici.Length; i += 3)
                {
                    var a = indici[i];
                    var b = indici[i + 1];
                    var c = indici[i + 2];
                    if (a >= trasformati.Length || b >= trasformati.Length || c >= trasformati.Length) continue;
                    dati.TriangoloConNormali(trasformati[a], trasformati[b], trasformati[c], normaliRuotate[a], normaliRuotate[b],
                        normaliRuotate[c], new Vector2(trasformati[a].x, trasformati[a].y),
                        new Vector2(trasformati[b].x, trasformati[b].y), new Vector2(trasformati[c].x, trasformati[c].y));
                }
            }
            return dati;
        }

        /// <summary>
        /// Scrive i posti per le fotografie, sciogliendo i gruppi di botti e casse in unità: la foto dell'oggetto
        /// n-esimo deve puntare a un barile, non al centro del gruppo.
        /// </summary>
        static void ScriviPosti(List<PostoArredo> posti, ConfigArredo config)
        {
            var unitari = new List<PostoArredo>();
            foreach (var posto in posti)
            {
                if (posto.Quantita <= 1 || posto.Tipo is not (TipoArredo.Botte or TipoArredo.Cassa))
                {
                    posto.Centro = CentroVisivo(posto, config);
                    unitari.Add(posto);
                    continue;
                }
                var passo = posto.Misura.x / posto.Quantita;
                var destra = Quaternion.Euler(0f, posto.Imbardata, 0f) * Vector3.right;
                for (var i = 0; i < posto.Quantita; i++)
                {
                    var scarto = -posto.Misura.x * 0.5f + passo * (i + 0.5f);
                    unitari.Add(new PostoArredo
                    {
                        Tipo = posto.Tipo, Posizione = posto.Posizione + new Vector2(destra.x, destra.z) * scarto,
                        Imbardata = posto.Imbardata, Misura = new Vector2(passo / 1.05f, posto.Misura.y),
                        Altezza = posto.Altezza, Seme = posto.Seme, Quota = posto.Quota, Centro = CentroVisivo(posto, config),
                    });
                }
            }
            var cartella = System.IO.Path.GetDirectoryName(FilePosti);
            if (!string.IsNullOrEmpty(cartella)) System.IO.Directory.CreateDirectory(cartella);
            System.IO.File.WriteAllText(FilePosti, PostiArredo.Scrivi(unitari));
        }

        /// <summary>Dove sta il centro visivo dell'oggetto da terra, per inquadrarlo nella foto.</summary>
        static float CentroVisivo(PostoArredo posto, ConfigArredo c) => posto.Tipo switch
        {
            TipoArredo.Edicola => (posto.Quota > 0f ? posto.Quota : c.QuotaEdicola) + c.AltezzaEdicola * 0.5f,
            TipoArredo.PanniStesi => c.AltezzaPanniStesi - c.AltezzaPanno * 0.5f,
            TipoArredo.Stenditoi => c.AltezzaStenditoi * 0.5f,
            TipoArredo.Pozzo => c.AltezzaColliderPozzo,
            _ => posto.Altezza * 0.5f,
        };

        static void Pezzo(Transform genitore, string nome, DatiMesh mesh, RuoloMateriale ruolo, Material materiale,
            List<Mesh> provvisorie, string riquadro = null)
        {
            var pezzo = new DettaglioMesh { Nome = nome, Ruolo = ruolo, Dati = mesh, Riquadro = riquadro ?? string.Empty, Dettaglio = true };
            PezziDettaglio.Crea(genitore, pezzo, materiale, provvisorie);
        }

        static void CreaCollider(Transform gruppo, List<PostoArredo> posti)
        {
            foreach (var posto in posti.Where(p => p.Solido))
            {
                var go = new GameObject("Collider " + posto.Tipo);
                go.transform.SetParent(gruppo, false);
                go.transform.localPosition = new Vector3(posto.Posizione.x, 0f, posto.Posizione.y);
                go.transform.localRotation = Quaternion.Euler(0f, posto.Imbardata, 0f);
                var altezza = Mathf.Min(posto.Altezza, 1.1f);
                var box = go.AddComponent<BoxCollider>();
                box.size = new Vector3(posto.Misura.x, altezza, posto.Misura.y);
                box.center = new Vector3(0f, altezza * 0.5f, 0f);
            }
        }
    }
}
