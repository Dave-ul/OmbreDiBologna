using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il cortile della missione 2 deve restare fuori dalla vista: le ronde lontane da Ermes e il registro non visibile dal
    /// punto da cui entrano gli uomini dell'Ordine. A scala 1 il cortile tocca le scuderie e il varco sta dentro la vista
    /// delle guardie, quindi le due regole si provano sui posti veri del piano.
    /// </summary>
    public class PianoMissioneFugaTest
    {
        ConfigCanali canali;
        ConfigAcqua acqua;

        [SetUp]
        public void Prepara()
        {
            canali = ScriptableObject.CreateInstance<ConfigCanali>();
            acqua = ScriptableObject.CreateInstance<ConfigAcqua>();
        }

        [TearDown]
        public void Pulisci()
        {
            Object.DestroyImmediate(canali);
            Object.DestroyImmediate(acqua);
        }

        /// <summary>Il palazzo con le scuderie di fronte, come a Strada San Donato: il cortile arriva fino alle stalle.</summary>
        PostiMissioneFuga Piano() => PianoMissioneFuga.Calcola(
            new ImprontaLuogo(new Vector2(0f, 0f), 180f, 40f, 18f),
            new ImprontaLuogo(new Vector2(0f, -16f), 0f, 40f, 9f),
            null, canali, acqua, 1f);

        [Test]
        public void LeRondeDelCortile_RestanoFuoriDallaVistaDiErmes()
        {
            var posti = Piano();
            Assert.That(posti.RondeCortile.Length, Is.EqualTo(2), "due ronde, una per lato");
            Assert.That(PianoMissioneFuga.DistanzaMinimaRondeDaErmes(posti),
                Is.GreaterThanOrEqualTo(PianoMissioneFuga.DistanzaMinimaDaErmes),
                "una ronda più vicina di 8 m a Ermes lo fa vedere e la missione non si fa senza allarme");
        }

        [Test]
        public void GliUominiDellOrdine_EntranoDaFuoriLaVistaDelRegistro()
        {
            // Se partissero dal varco vedrebbero il registro dal primo fotogramma: la lettura finirebbe in allarme.
            var posti = Piano();
            var guardie = ScriptableObject.CreateInstance<ConfigGuardie>();
            var distanza = Vector2.Distance(new Vector2(posti.IngressoOrdine.x, posti.IngressoOrdine.z),
                new Vector2(posti.Registro.x, posti.Registro.z));
            Assert.That(distanza, Is.GreaterThan(guardie.DistanzaVista),
                "l'ingresso degli uomini dell'Ordine sta oltre la vista delle guardie dal registro");
            Object.DestroyImmediate(guardie);
        }

        [Test]
        public void LeRondeDelCortile_StannoDentroIlCortile()
        {
            var posti = Piano();
            var mezzo = PianoMissioneFuga.LatoCortile * 0.5f;
            foreach (var ronda in posti.RondeCortile)
                foreach (var tappa in ronda)
                {
                    var scarto = new Vector2(tappa.Posizione.x, tappa.Posizione.z) -
                                 new Vector2(posti.Cortile.x, posti.Cortile.z);
                    Assert.That(Mathf.Abs(scarto.x), Is.LessThan(mezzo), "dentro i muri laterali");
                    Assert.That(Mathf.Abs(scarto.y), Is.LessThan(mezzo), "dentro i muri laterali");
                }
        }
    }
}
