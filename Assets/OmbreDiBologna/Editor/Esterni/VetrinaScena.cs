using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Gli utensili della vetrina esterni: materiali in memoria (niente asset salvati), posa dei personaggi con
    /// <see cref="AnimationClip.SampleAnimation"/>, inquadratura e misura di triangoli per LOD e byte di texture.
    /// </summary>
    internal static class VetrinaScena
    {
        public static Material MaterialeSuperficie(ContestoVetrina contesto, TipoSuperficie tipo, Color tinta, Vector2 ripetizione)
        {
            var materiale = new Material(Shader.Find(MaterialiStile.ShaderLit));
            materiale.SetColor(MaterialiStile.ColoreBase, tinta);
            materiale.SetFloat(MaterialiStile.Levigatezza, MaterialiStile.LevigatezzaOpaca);
            var texture = MaterialiCitta.Texture(contesto.Stile, tipo, FonteMateriali.Config);
            if (texture != null) materiale.SetTexture(MaterialiStile.TextureBase, texture);
            materiale.SetTextureScale(MaterialiStile.TextureBase, ripetizione);
            return materiale;
        }

        public static Material MaterialeUnlit(Color colore)
        {
            var materiale = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            if (materiale.HasProperty("_BaseColor")) materiale.SetColor("_BaseColor", colore);
            return materiale;
        }

        public static Material MaterialeCielo(ConfigEsterni config, string percorso)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture>(percorso) ??
                          throw new InvalidOperationException($"Manca l'HDRI {percorso}.");
            // Skybox/Panoramic vuole una texture 2D: se l'importatore l'ha fatto cubemap serve Skybox/Cubemap.
            var shader = texture is Cubemap ? config.ShaderCieloCubo : config.ShaderCielo;
            var materiale = new Material(Shader.Find(shader) ??
                                         throw new InvalidOperationException($"Manca lo shader {shader}."));
            if (materiale.HasProperty("_MainTex")) materiale.SetTexture("_MainTex", texture);
            if (materiale.HasProperty("_Tex")) materiale.SetTexture("_Tex", texture);
            if (materiale.HasProperty("_Mapping")) materiale.SetFloat("_Mapping", 0f);
            if (materiale.HasProperty("_Exposure")) materiale.SetFloat("_Exposure", 1f);
            return materiale;
        }

        public static Material MaterialeParticella(ConfigEsterni config, Texture texture)
        {
            var materiale = new Material(Shader.Find(config.ShaderParticella) ??
                                         throw new InvalidOperationException($"Manca lo shader {config.ShaderParticella}."));
            if (materiale.HasProperty("_BaseMap")) materiale.SetTexture("_BaseMap", texture);
            if (materiale.HasProperty("_BaseColor")) materiale.SetColor("_BaseColor", Color.white);
            if (materiale.HasProperty("_Surface")) materiale.SetFloat("_Surface", 1f);
            if (materiale.HasProperty("_Blend")) materiale.SetFloat("_Blend", 0f);
            if (materiale.HasProperty("_Cull")) materiale.SetFloat("_Cull", (float)CullMode.Off);
            if (materiale.HasProperty("_SrcBlend")) materiale.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (materiale.HasProperty("_DstBlend")) materiale.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (materiale.HasProperty("_ZWrite")) materiale.SetFloat("_ZWrite", 0f);
            materiale.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            materiale.SetOverrideTag("RenderType", "Transparent");
            materiale.renderQueue = (int)RenderQueue.Transparent;
            return materiale;
        }

        /// <summary>Il selciato del gioco: piano di <paramref name="lato"/> metri con la texture del 9.1 ripetuta come in città.</summary>
        public static GameObject CreaSuolo(ContestoVetrina contesto, float lato)
        {
            var suolo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            suolo.name = "Selciato";
            suolo.transform.localScale = new Vector3(lato / 10f, 1f, lato / 10f);
            var metri = Mathf.Max(0.01f, contesto.Stile.MetriDi(TipoSuperficie.Selciato));
            var ripetizione = lato / metri;
            suolo.GetComponent<Renderer>().sharedMaterial = MaterialeSuperficie(contesto, TipoSuperficie.Selciato,
                Color.white, new Vector2(ripetizione, ripetizione));
            return suolo;
        }

        /// <summary>Il muro intonacato dei dettagli, con la faccia davanti in z = 0.</summary>
        public static GameObject MuroIntonacato(ContestoVetrina contesto, float larghezza, float altezza)
        {
            var muro = GameObject.CreatePrimitive(PrimitiveType.Cube);
            muro.name = "Muro intonacato";
            muro.transform.localScale = new Vector3(larghezza, altezza, contesto.Config.SpessoreMuroDettagli);
            muro.transform.position = new Vector3(0f, altezza * 0.5f, contesto.Config.SpessoreMuroDettagli * 0.5f);
            var metri = Mathf.Max(0.01f, contesto.Stile.MetriDi(TipoSuperficie.Intonaco));
            muro.GetComponent<Renderer>().sharedMaterial = MaterialeSuperficie(contesto, TipoSuperficie.Intonaco,
                Color.white, new Vector2(larghezza / metri, altezza / metri));
            return muro;
        }

        /// <summary>Istanzia il prefab alleggerito dell'asset se c'è, altrimenti l'asset esterno diretto.</summary>
        public static GameObject Istanzia(string relativo)
        {
            var percorso = AlleggeritiEsterni.Esiste(relativo)
                ? AlleggeritiEsterni.Percorso(relativo)
                : $"{VetrinaEsterni.CartellaEsterni}/{relativo}";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(percorso) ??
                         throw new InvalidOperationException($"Manca l'asset {percorso}.");
            var oggetto = Object.Instantiate(prefab);
            oggetto.name = Path.GetFileNameWithoutExtension(relativo);
            oggetto.transform.position = Vector3.zero;
            return oggetto;
        }

        /// <summary>
        /// Istanzia il personaggio composto (corpo base, abito e acconciatura sullo stesso scheletro, dal prefab
        /// alleggerito) e lo mette in posa con la clip data.
        /// </summary>
        public static GameObject CreaPersonaggio(ContestoVetrina contesto, string abito, string acconciatura, string clip)
        {
            var personaggio = Istanzia(abito);
            var animator = personaggio.GetComponent<Animator>();
            if (animator == null) animator = personaggio.AddComponent<Animator>();
            if (animator.avatar == null)
            {
                var baseRelativa = PersonaggiEsterni.FiguraDi(abito, out var corpo, out _) ? corpo : abito;
                animator.avatar = AssetDatabase.LoadAllAssetsAtPath($"{VetrinaEsterni.CartellaEsterni}/{baseRelativa}")
                    .OfType<Avatar>().FirstOrDefault();
            }
            if (!contesto.Clip.TryGetValue(clip, out var trovata))
                throw new InvalidOperationException($"Manca la clip {clip}.");
            Posa(personaggio, trovata, contesto.Config.FrazionePosa);
            return personaggio;
        }

        /// <summary>La posa a una frazione della durata della clip, poi il corpo torna in origine (lo sposta la vetrina).</summary>
        public static void Posa(GameObject personaggio, AnimationClip clip, float frazione)
        {
            clip.SampleAnimation(personaggio, clip.length * Mathf.Clamp01(frazione));
            personaggio.transform.localPosition = Vector3.zero;
            personaggio.transform.localRotation = Quaternion.identity;
        }

        public static Bounds Ingombro(IEnumerable<GameObject> oggetti)
        {
            var renderer = oggetti.SelectMany(g => g.GetComponentsInChildren<Renderer>(true)).ToList();
            if (renderer.Count == 0) throw new InvalidOperationException("Nessun renderer da inquadrare.");
            var confini = renderer[0].bounds;
            for (var i = 1; i < renderer.Count; i++) confini.Encapsulate(renderer[i].bounds);
            return confini;
        }

        /// <summary>Orientamento della telecamera e distanza che fanno stare tutto l'ingombro nell'inquadratura.</summary>
        public static void Inquadra(Camera camera, Bounds confini, Vector3 direzione, ConfigEsterni config, float aspetto)
        {
            var centro = confini.center;
            var verso = direzione.normalized;
            var rotazione = Quaternion.LookRotation(-verso, Vector3.up);
            var destra = rotazione * Vector3.right;
            var su = rotazione * Vector3.up;
            var avanti = rotazione * Vector3.forward;
            float larghezza = 0f, altezza = 0f, profondita = 0f;
            for (var i = 0; i < 8; i++)
            {
                var angolo = centro + Vector3.Scale(confini.extents, new Vector3(
                    (i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                var scarto = angolo - centro;
                larghezza = Mathf.Max(larghezza, Mathf.Abs(Vector3.Dot(scarto, destra)));
                altezza = Mathf.Max(altezza, Mathf.Abs(Vector3.Dot(scarto, su)));
                profondita = Mathf.Max(profondita, Vector3.Dot(scarto, avanti));
            }
            var tanV = Mathf.Tan(config.CampoVisivo * 0.5f * Mathf.Deg2Rad);
            var tanH = tanV * aspetto;
            var richiesta = Mathf.Max(altezza / tanV, larghezza / tanH);
            var distanza = (richiesta + profondita) * config.MargineInquadratura;
            camera.fieldOfView = config.CampoVisivo;
            camera.transform.SetPositionAndRotation(centro - avanti * distanza, rotazione);
        }

        public static void Scatta(Camera camera, string percorso, ConfigEsterni config)
        {
            var bersaglio = new RenderTexture(config.LarghezzaFoto, config.AltezzaFoto, 24);
            camera.targetTexture = bersaglio;
            // Il primo render in batchmode scalda luci e ambiente: senza, la prima foto resta in controluce.
            camera.Render();
            camera.Render();
            RenderTexture.active = bersaglio;
            var immagine = new Texture2D(config.LarghezzaFoto, config.AltezzaFoto, TextureFormat.RGB24, false);
            immagine.ReadPixels(new Rect(0, 0, config.LarghezzaFoto, config.AltezzaFoto), 0, 0);
            immagine.Apply();
            File.WriteAllBytes(percorso, immagine.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(bersaglio);
            Object.DestroyImmediate(immagine);
        }

        /// <summary>
        /// I triangoli di ogni LOD sommati su tutte le mesh dell'oggetto (MeshFilter e SkinnedMeshRenderer), anche non
        /// leggibili. Una mesh con meno LOD ripete l'ultimo agli indici più alti, come fa il renderer.
        /// </summary>
        public static int[] TriangoliPerLod(GameObject oggetto)
        {
            var lodi = new List<int[]>();
            var viste = new HashSet<Mesh>();
            foreach (var filtro in oggetto.GetComponentsInChildren<MeshFilter>(true))
                if (filtro.sharedMesh != null && viste.Add(filtro.sharedMesh))
                    lodi.Add(AlleggeritiEsterni.Lodi(filtro.sharedMesh));
            foreach (var smr in oggetto.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr.sharedMesh != null && viste.Add(smr.sharedMesh))
                    lodi.Add(AlleggeritiEsterni.Lodi(smr.sharedMesh));
            if (lodi.Count == 0) return Array.Empty<int>();
            var livelli = lodi.Max(l => l.Length);
            var lods = new int[livelli];
            for (var lod = 0; lod < livelli; lod++)
            {
                var triangoli = 0;
                foreach (var l in lodi) triangoli += l[Mathf.Min(lod, l.Length - 1)];
                lods[lod] = triangoli;
            }
            return lods;
        }

        /// <summary>Stima onesta del peso: lato e formato (DXT1/DXT5 con mipmap), sei facce per un Cubemap.</summary>
        public static long ByteTexture(Texture texture, string tipo)
        {
            if (texture == null) return 0;
            var lato = Mathf.Max(texture.width, texture.height);
            var conAlfa = tipo == LettoreEsterni.TipoParticella;
            var byteStimati = BilancioTexture.Megabyte(lato, conAlfa) * 1024f * 1024f;
            var facce = texture is Cubemap ? 6 : 1;
            return (long)Mathf.Round(byteStimati * facce);
        }
    }
}
