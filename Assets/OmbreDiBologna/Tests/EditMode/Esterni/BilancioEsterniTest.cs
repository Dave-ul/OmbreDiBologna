using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il bilancio puro degli asset esterni del 9.2: tetti per categoria, confronto, LOD mancanti, righe vuote
    /// rifiutate e ordinamento con i fuori in fondo al TSV.
    /// </summary>
    public class BilancioEsterniTest
    {
        const float Megabyte = 1024f * 1024f;
        const string ConfigMaterialiAsset = "Assets/OmbreDiBologna/Generati/Config/ConfigMateriali.asset";
        const string ConfigEsterniAsset = "Assets/OmbreDiBologna/Generati/Config/ConfigEsterni.asset";

        static TettiEsterni Tetti => new(3000f, 800f, 150f, 1500f, 800f, 8f);

        static RigaMisuraEsterno Riga(string asset, string tipo, int[] lods = null, long byteTexture = 0) =>
            new()
            {
                Asset = asset,
                Tipo = tipo,
                TriangoliLod = lods ?? Array.Empty<int>(),
                ByteTexture = byteTexture,
            };

        [Test]
        public void Tetti_DallaConfigurazione()
        {
            var materiali = AssetDatabase.LoadAssetAtPath<ConfigMateriali>(ConfigMaterialiAsset);
            var esterni = AssetDatabase.LoadAssetAtPath<ConfigEsterni>(ConfigEsterniAsset);
            Assert.IsNotNull(materiali, $"Manca {ConfigMaterialiAsset}.");
            Assert.IsNotNull(esterni, $"Manca {ConfigEsterniAsset}.");
            var tetti = TettiEsterni.Da(materiali, esterni);
            Assert.AreEqual(3000f, tetti.FiguraVicina);
            Assert.AreEqual(800f, tetti.FiguraMedia);
            Assert.AreEqual(150f, tetti.FiguraSagoma);
            Assert.AreEqual(1500f, tetti.Oggetto);
            Assert.AreEqual(800f, tetti.Dettaglio);
            Assert.AreEqual(8f, tetti.TextureMegabyte);
        }

        [Test]
        public void Dentro_MisuraSottoITetti()
        {
            var esito = BilancioEsterni.Calcola(new[]
            {
                Riga("Male_Peasant.fbx", LettoreEsterni.TipoPersonaggio, new[] { 2500, 700, 140 }),
                Riga("Barrel.fbx", LettoreEsterni.TipoOggetto, new[] { 420 }),
                Riga("Door_1_Round.fbx", LettoreEsterni.TipoDettaglio, new[] { 300 }),
                Riga("fire_01.png", LettoreEsterni.TipoParticella, byteTexture: (long)Megabyte),
                Riga("kloofendal.hdr", LettoreEsterni.TipoCielo, byteTexture: (long)(2f * Megabyte)),
            }, Tetti);
            CollectionAssert.IsEmpty(esito.Fuori);
            CollectionAssert.IsEmpty(esito.LodiMancanti);
            Assert.AreEqual(3, esito.Confronti[0].Voci.Count);
            Assert.AreEqual(BilancioEsterni.VoceLod0, esito.Confronti[0].Voci[0].Nome);
            Assert.AreEqual(2500f, esito.Confronti[0].Voci[0].Misurato);
            Assert.AreEqual(3000f, esito.Confronti[0].Voci[0].Tetto);
            Assert.AreEqual(700f, esito.Confronti[0].Voci[1].Misurato);
            Assert.AreEqual(800f, esito.Confronti[0].Voci[1].Tetto);
            Assert.AreEqual(140f, esito.Confronti[0].Voci[2].Misurato);
            Assert.AreEqual(150f, esito.Confronti[0].Voci[2].Tetto);
            Assert.AreEqual(1500f, esito.Confronti[1].Voci[0].Tetto);
            Assert.AreEqual(800f, esito.Confronti[2].Voci[0].Tetto);
            Assert.AreEqual(3f, esito.TextureTotali.Misurato, 0.0001f);
            Assert.AreEqual(8f, esito.TextureTotali.Tetto);
            Assert.IsFalse(esito.TextureTotali.Fuori);
        }

        [Test]
        public void Fuori_OltreITetti()
        {
            var esito = BilancioEsterni.Calcola(new[]
            {
                Riga("Male_Ranger.fbx", LettoreEsterni.TipoPersonaggio, new[] { 3400, 900, 180 }),
                Riga("Chest_Wood.fbx", LettoreEsterni.TipoOggetto, new[] { 1600 }),
                Riga("Window_Wide_Round1.fbx", LettoreEsterni.TipoDettaglio, new[] { 900 }),
                Riga("sandstone_blocks_05.png", LettoreEsterni.TipoTexture, byteTexture: (long)(9f * Megabyte)),
            }, Tetti);
            Assert.IsTrue(esito.Confronti[0].Voci.All(v => v.Fuori), "i tre LOD del personaggio sono fuori");
            Assert.AreEqual(6, esito.Fuori.Count);
            Assert.IsTrue(esito.TextureTotali.Fuori, "9 MB contro 8");
            Assert.AreEqual(9f, esito.TextureTotali.Misurato, 0.0001f);
            Assert.AreEqual("LOD0\t3400\t3000\tfuori", BilancioGrafico.Riga(esito.Confronti[0].Voci[0]));
            Assert.IsTrue(esito.Confronti[1].Fuori);
            Assert.AreEqual(1600f, esito.Confronti[1].Voci[0].Misurato);
            Assert.AreEqual(1500f, esito.Confronti[1].Voci[0].Tetto);
            Assert.IsTrue(esito.Confronti[2].Fuori);
            Assert.AreEqual(900f, esito.Confronti[2].Voci[0].Misurato);
            Assert.AreEqual(800f, esito.Confronti[2].Voci[0].Tetto);
        }

        [Test]
        public void AlLimite_EDentro()
        {
            var esito = BilancioEsterni.Calcola(new[]
            {
                Riga("Female_Peasant.fbx", LettoreEsterni.TipoPersonaggio, new[] { 3000, 800, 150 }),
                Riga("Barrel.fbx", LettoreEsterni.TipoOggetto, new[] { 1500 }),
                Riga("Door_1_Flat.fbx", LettoreEsterni.TipoDettaglio, new[] { 800 }),
                Riga("T_Prova.png", LettoreEsterni.TipoTexture, byteTexture: (long)(8f * Megabyte)),
            }, Tetti);
            CollectionAssert.IsEmpty(esito.Fuori);
            Assert.IsFalse(esito.TextureTotali.Fuori, "uguale al tetto è dentro");
            Assert.AreEqual(8f, esito.TextureTotali.Misurato, 0.0001f);
        }

        [Test]
        public void LodMancanti_UnSoloLod()
        {
            var esito = BilancioEsterni.Calcola(new[]
            {
                Riga("Female_Ranger.fbx", LettoreEsterni.TipoPersonaggio, new[] { 2500 }),
                Riga("T_Prova.png", LettoreEsterni.TipoTexture, byteTexture: (long)Megabyte),
            }, Tetti);
            var confronto = esito.Confronti[0];
            Assert.AreEqual(1, confronto.Voci.Count, "resta il solo LOD0");
            Assert.IsFalse(confronto.Voci[0].Fuori);
            CollectionAssert.AreEqual(new[] { BilancioEsterni.VoceLodMedio, BilancioEsterni.VoceLodUltimo }, confronto.LodiMancanti);
            Assert.IsTrue(confronto.Fuori, "un LOD mancante mette l'asset fuori");
            CollectionAssert.Contains(esito.LodiMancanti.ToList(), "Female_Ranger.fbx: LOD medio");
            CollectionAssert.Contains(esito.LodiMancanti.ToList(), "Female_Ranger.fbx: LOD ultimo");
            Assert.IsTrue(esito.RigheOrdinate.Any(r => r.EndsWith("\tLOD medio\t-\t800\tmancante")), "LOD medio mancante nel TSV");
            Assert.IsTrue(esito.RigheOrdinate.Any(r => r.EndsWith("\tLOD ultimo\t-\t150\tmancante")), "LOD ultimo mancante nel TSV");
            Assert.IsTrue(esito.RigheOrdinate.Last().StartsWith("Female_Ranger.fbx\t"), "le righe mancanti stanno in fondo");
            CollectionAssert.Contains(esito.RigheAsset.ToList(), "Female_Ranger.fbx\tpersonaggio\t2500\t0");
        }

        [Test]
        public void LodMancanti_NessunLod()
        {
            var confronto = BilancioEsterni.Confronta(
                Riga("Superhero_Male_FullBody.fbx", LettoreEsterni.TipoPersonaggio), Tetti);
            CollectionAssert.IsEmpty(confronto.Voci);
            CollectionAssert.AreEqual(new[] { BilancioEsterni.VoceLod0, BilancioEsterni.VoceLodMedio, BilancioEsterni.VoceLodUltimo },
                confronto.LodiMancanti);
            Assert.IsTrue(confronto.Fuori);
        }

        [Test]
        public void RigaVuota_Rifiutata()
        {
            Assert.Throws<FormatException>(() => BilancioEsterni.Calcola(new[] { new RigaMisuraEsterno() }, Tetti));
            Assert.Throws<FormatException>(() => BilancioEsterni.Calcola(new[]
            {
                Riga("  ", LettoreEsterni.TipoOggetto, new[] { 100 }),
            }, Tetti));
            Assert.Throws<FormatException>(() => BilancioEsterni.Calcola(new[]
            {
                Riga("Barrel.fbx", "vaso", new[] { 100 }),
            }, Tetti));
            Assert.Throws<FormatException>(() => BilancioEsterni.Calcola(new[] { (RigaMisuraEsterno)null }, Tetti));
            Assert.Throws<FormatException>(() => BilancioEsterni.Calcola(new[]
            {
                Riga("Barrel.fbx", LettoreEsterni.TipoOggetto, new[] { -1 }),
            }, Tetti));
            Assert.Throws<FormatException>(() => BilancioEsterni.Calcola(new[]
            {
                Riga("Barrel.fbx", LettoreEsterni.TipoOggetto, byteTexture: -1),
            }, Tetti));
        }

        [Test]
        public void Ordinamento_FuoriInFondo()
        {
            var esito = BilancioEsterni.Calcola(new[]
            {
                Riga("A.fbx", LettoreEsterni.TipoOggetto, new[] { 100 }),
                Riga("B.fbx", LettoreEsterni.TipoDettaglio, new[] { 900 }),
                Riga("C.fbx", LettoreEsterni.TipoOggetto, new[] { 200 }),
                Riga("D.png", LettoreEsterni.TipoTexture, byteTexture: (long)Megabyte),
            }, Tetti);
            var righe = esito.RigheOrdinate;
            Assert.AreEqual(4, righe.Count);
            Assert.IsTrue(righe[0].StartsWith("A.fbx\t"), righe[0]);
            Assert.IsTrue(righe[1].StartsWith("C.fbx\t"), righe[1]);
            Assert.IsTrue(righe[2].StartsWith(BilancioEsterni.AssetTotale + "\t"), righe[2]);
            Assert.IsTrue(righe[3].StartsWith("B.fbx\t"), righe[3]);
            Assert.IsTrue(righe[3].EndsWith("\tfuori"), righe[3]);
            Assert.AreEqual(4, esito.RigheAsset.Count, "una riga di dati per asset");
            CollectionAssert.Contains(esito.RigheAsset.ToList(), "D.png\ttexture\t\t1048576");
            CollectionAssert.Contains(esito.RigheAsset.ToList(), "A.fbx\toggetto\t100\t0");
            var primoFuori = righe.ToList().FindIndex(r => r.EndsWith("\tfuori") || r.EndsWith("\tmancante"));
            Assert.GreaterOrEqual(primoFuori, 0);
            for (var i = primoFuori; i < righe.Count; i++)
                Assert.IsFalse(righe[i].Contains("\tdentro"), $"riga dentro dopo una fuori: {righe[i]}");
            Assert.AreEqual(
                "A.fbx\toggetto\t100\t0\ttriangoli\t100\t1500\tdentro",
                righe[0]);
        }

        [Test]
        public void Ordinamento_TextureTotaliFuoriInFondo()
        {
            var esito = BilancioEsterni.Calcola(new[]
            {
                Riga("A.fbx", LettoreEsterni.TipoOggetto, new[] { 100 }),
                Riga("T.png", LettoreEsterni.TipoTexture, byteTexture: (long)(9f * Megabyte)),
            }, Tetti);
            Assert.AreEqual(2, esito.RigheOrdinate.Count);
            Assert.IsTrue(esito.RigheOrdinate[0].StartsWith("A.fbx\t"));
            Assert.IsTrue(esito.RigheOrdinate[1].StartsWith(BilancioEsterni.AssetTotale + "\t"));
            Assert.IsTrue(esito.RigheOrdinate[1].EndsWith("\tfuori"), "il totale fuori sta in fondo");
        }

        [Test]
        public void Testo_IntestazioneESezioneFuori()
        {
            var esito = BilancioEsterni.Calcola(new[]
            {
                Riga("Male_Ranger.fbx", LettoreEsterni.TipoPersonaggio, new[] { 3400, 900, 180 }),
                Riga("T.png", LettoreEsterni.TipoTexture, byteTexture: (long)(9f * Megabyte)),
            }, Tetti);
            Assert.IsTrue(esito.Testo.StartsWith(BilancioEsterni.IntestazioneAsset + "\n"), esito.Testo);
            Assert.IsTrue(esito.Testo.Contains(BilancioEsterni.Intestazione));
            Assert.IsTrue(esito.Testo.Contains("Male_Ranger.fbx\tpersonaggio\t3400/900/180\t0"), "una riga per asset");
            Assert.IsTrue(esito.Testo.Contains("# fuori bilancio"));
            Assert.IsTrue(esito.Testo.Contains("LOD0\t3400\t3000\tfuori"));
            Assert.IsTrue(esito.Testo.Contains("texture totali\t9\t8\tfuori"));
        }
    }
}
