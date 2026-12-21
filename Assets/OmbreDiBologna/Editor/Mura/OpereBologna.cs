using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Mura, porte, torresotti, canali, mulini, tintorie e suolo di Bologna 1506: prima si calcolano sulla pianta (servono
    /// alla disposizione delle case, che non deve coprirli), poi si posano nella scena comune, un gruppo per opera, ognuno con
    /// la sua mesh unita. Le porte si posano due volte: la prima dà i punti dove le mura si raddrizzano, la seconda le mette
    /// sulle mura dritte. I tuffi stanno in un gruppo a parte che non si unisce: il bersaglio è un oggetto vuoto.
    /// </summary>
    public sealed class OpereBologna
    {
        const string FilePorte = "Assets/OmbreDiBologna/Dati/porte-1506.tsv";
        const string Prefisso = "Bologna_";

        public AnelloMura Anello;
        public List<PortaPosata> Porte = new();
        public ReteCanali Rete;
        public List<TrattoCanale> Fossato = new();
        public Opifici Opifici;

        ConfigMura mura;
        ConfigCanali canali;
        ConfigMateriali stile;
        FonteMateriali fonte = FonteMateriali.Config;
        int uniti;

        public static OpereBologna Calcola(PiantaStorica pianta, ConfigPianta configPianta, ConfigMura mura, ConfigCanali canali)
        {
            var (anello, porte) = PostiPorte.PosaTutte(LettoreLuoghi.Porte(File.ReadAllText(FilePorte)), pianta, mura, configPianta.Scala);
            var rete = CostruzioneCanali.Costruisci(pianta, anello.Barriera, canali, configPianta.Scala);
            return new OpereBologna
            {
                Anello = anello, Porte = porte, Rete = rete, Fossato = CerchiaMura.Fossato(anello),
                Opifici = DisposizioneOpifici.Disponi(rete, canali), mura = mura, canali = canali,
            };
        }

        /// <summary>Dove non possono restare case: casseri, torresotti, mulini e cortili dei tintori.</summary>
        public List<List<Vector2>> Ingombri() =>
            Porte.Where(p => p.Impronta.Count >= 3).Select(p => p.Impronta)
                .Concat(Opifici.Mulini.Select(m => m.Impronta))
                .Concat(Opifici.Tintorie.Select(t => t.Impronta))
                .ToList();

        public string Costruisci(Transform radice, ConfigCitta citta, MaterialiCitta materiali, ArchivioMeshUnite archivio,
            ConfigMateriali stile = null, FonteMateriali fonte = FonteMateriali.Config)
        {
            this.stile = stile;
            this.fonte = fonte;
            var campagna = MaterialiPalestra.TintaUnita("Mura_Campagna", mura.Campagna);
            var suolo = Suolo(radice, materiali.Selciato, campagna, archivio);
            var tuffi = Gruppo("Tuffi", radice);
            // Bologna è una città di mattone: con la guida di stile mura, porte, torresotti, mulini e casotti prendono la
            // texture del mattone, non una tinta.
            var mattone = stile != null
                ? MaterialiStile.Superficie("Mura_Mattone", stile, TipoSuperficie.Mattone, fonte, Color.white)
                : MaterialiPalestra.TintaUnita("Mura_Mattone", mura.Mattone);
            var murature = Murature(radice, citta, materiali, tuffi, archivio, mattone);
            var opere = Acque(radice, citta, materiali, tuffi, archivio, mattone);
            CostruttoreMura.Barriera(radice, Anello, mura);
            return $"{murature}; {opere}; suolo di {suolo.Rettangoli} rettangoli con {suolo.CelleScavate} celle scavate; " +
                   $"{tuffi.childCount} tuffi";
        }

        SuoloBologna.Esito Suolo(Transform radice, Material selciato, Material campagna, ArchivioMeshUnite archivio)
        {
            var raster = SuoloBologna.Scava(Anello, Rete, Fossato, Opifici, canali);
            var passo = stile != null ? stile.MetriDi(SceltaUv.Superficie(selciato.name)) : 4f;
            var esito = SuoloBologna.Mesh(raster, archivio, Prefisso + "Suolo", passo);
            var go = new GameObject("Suolo") { isStatic = true };
            SenzaBatching(go);
            go.transform.SetParent(radice, false);
            go.AddComponent<MeshFilter>().sharedMesh = esito.Mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { selciato, campagna };
            go.AddComponent<MeshCollider>().sharedMesh = esito.Mesh;
            return esito;
        }

        string Murature(Transform radice, ConfigCitta citta, MaterialiCitta materiali, Transform tuffi, ArchivioMeshUnite archivio,
            Material mattone)
        {
            var ferro = MaterialiPalestra.TintaUnita("Mura_Ferro", mura.Ferro);
            var costruttore = new CostruttoreMura(mura, citta, new CostruttoreMura.Materiali(mattone, materiali.Pietra, materiali.Legno, ferro),
                canali.Superficie);
            var gruppo = Gruppo("Mura e porte", radice);
            foreach (var cortina in costruttore.Cortine(gruppo, Anello, Porte, tuffi)) Unisci(cortina, archivio);
            foreach (var porta in Porte.Where(p => p.Tipo is TipoPorta.Porta or TipoPorta.Murata)) Unisci(costruttore.Porta(gruppo, porta, Anello), archivio);
            var torresotti = Porte.Where(p => p.Tipo == TipoPorta.Torresotto).ToList();
            foreach (var torresotto in torresotti) Unisci(costruttore.Torresotto(gruppo, torresotto), archivio);
            var grate = Gruppo("Grate", gruppo);
            foreach (var varco in Rete.Varchi) costruttore.Grata(grate, varco, Porte, canali.Fondo);
            if (grate.childCount > 0) Unisci(grate, archivio);
            costruttore.TogliProvvisorie();
            var sulleMura = Porte.Count(p => p.Tipo is TipoPorta.Porta or TipoPorta.Murata);
            return $"{sulleMura} porte, {torresotti.Count} torresotti, {costruttore.Merli} merli, {costruttore.Scale} scale, " +
                   $"{Rete.Varchi.Count} grate";
        }

        string Acque(Transform radice, ConfigCitta citta, MaterialiCitta materiali, Transform tuffi, ArchivioMeshUnite archivio,
            Material mattone)
        {
            // L'acqua resta trasparente: la tinta dà solo l'alfa, il colore e le onde vengono dalla texture generata.
            var texture = stile != null ? MaterialiCitta.Texture(stile, TipoSuperficie.Acqua, fonte) : null;
            var coloreAcqua = texture != null ? new Color(1f, 1f, 1f, canali.Acqua.a) : canali.Acqua;
            var stemmi = MaterialiStile.Lit("Canali_Stemmi", TextureMateriali.TexturePannello(GeneratoreTexture.NomeStemmi), Color.white);
            var mat = new CostruttoreCanali.Materiali(
                MaterialiPalestra.Trasparente("Canali_Acqua", coloreAcqua, texture), MaterialiPalestra.TintaUnita("Canali_Sponda", canali.Sponda),
                materiali.Legno, materiali.Pietra, mattone,
                MaterialiPalestra.Trasparente("Canali_Robbia", canali.Robbia, texture),
                MaterialiPalestra.Trasparente("Canali_Guado", canali.Guado, texture),
                materiali.Atlante, materiali.Cornice, materiali.Coppi, stemmi);
            var costruttore = new CostruttoreCanali(canali, citta, mat);
            var gruppo = Gruppo("Canali e fossato", radice);
            var acqua = Gruppo("Acqua", gruppo);
            costruttore.Acque(acqua, Rete.Tratti, canali.Fondo);
            costruttore.Acque(acqua, Fossato, -mura.ProfonditaFossato);
            Unisci(acqua, archivio);
            acqua.Find(UnioneIsolato.NomeAspetto).GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var argini = Gruppo("Sponde, testate e volte", gruppo);
            var sponde = costruttore.Sponde(argini, Rete.Tratti.Concat(Fossato).ToList(), canali.Fondo);
            costruttore.Testate(argini, Rete.Capi);
            costruttore.Volte(argini, Rete.Volte);
            Unisci(argini, archivio);
            for (var i = 0; i < Opifici.Mulini.Count; i++) Unisci(costruttore.Mulino(gruppo, Opifici.Mulini[i], i, tuffi), archivio);
            for (var i = 0; i < Opifici.Tintorie.Count; i++) Unisci(costruttore.Tintoria(gruppo, Opifici.Tintorie[i], i, tuffi), archivio);
            var puntiTuffi = new List<Vector2>();
            foreach (Transform tuffo in tuffi) puntiTuffi.Add(new Vector2(tuffo.position.x, tuffo.position.z));
            var dettagli = DisposizioneDettagliCanali.Disponi(Rete, Opifici, canali, puntiTuffi);
            var gruppoDettagli = Gruppo("Dettagli dei canali", gruppo);
            var segnalibri = Gruppo("Nomi dei dettagli canali", gruppo);
            var contati = DettagliCanali.Costruisci(gruppoDettagli, dettagli, canali, mat, segnalibri);
            if (gruppoDettagli.childCount > 0) Unisci(gruppoDettagli, archivio);
            costruttore.TogliProvvisorie();
            return $"{Rete.Tratti.Count} tratti di canale ({Rete.Pezzi.Count(p => p.Fuori)} pezzi fuori dalle mura), {Fossato.Count} di fossato, " +
                   $"{sponde} sponde, {Rete.Capi.Count} testate, {Rete.Volte.Count} volte, {Opifici.Mulini.Count} mulini, {Opifici.Tintorie.Count} tintorie, " +
                   $"{contati} dettagli dei canali";
        }

        /// <summary>Mesh unita del gruppo, poi appigli in un gruppo solo e box collider sui pezzi.</summary>
        void Unisci(Transform gruppo, ArchivioMeshUnite archivio)
        {
            gruppo.gameObject.isStatic = true;
            UnioneIsolato.Unisci(gruppo, $"{Prefisso}Opera_{uniti++}", archivio, stile);
            CompattaIsolato.Compatta(gruppo);
        }

        static Transform Gruppo(string nome, Transform genitore)
        {
            var gruppo = new GameObject(nome).transform;
            gruppo.SetParent(genitore, false);
            return gruppo;
        }

        /// <summary>Come gli isolati: statico ma senza static batching, che rovina le normali compresse.</summary>
        static void SenzaBatching(GameObject go)
        {
            var flag = GameObjectUtility.GetStaticEditorFlags(go);
            GameObjectUtility.SetStaticEditorFlags(go, flag & ~StaticEditorFlags.BatchingStatic);
        }
    }
}
