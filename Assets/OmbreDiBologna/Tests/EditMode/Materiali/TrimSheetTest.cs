using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class TrimSheetTest
    {
        const float Tolleranza = 1e-4f;
        readonly FasciaTrim fascia = new("Cotto", 0.25f, 0.5f);

        static readonly List<FasciaTrim> Fasce = new() { new("Cotto", 0.25f, 0.5f), new("Macigno", 0.5f, 0.75f) };

        [Test]
        public void Fascia_Lunga4Metri_VNellaFascia()
        {
            var pezzo = MeshDiProva.Quad(Vector3.zero, new Vector3(4f, 0f, 0f), new Vector3(4f, 0.3f, 0f),
                new Vector3(0f, 0.3f, 0f), Vector3.forward);
            var uv = TrimSheet.Fascia(fascia, pezzo.Vertici, pezzo.Normali, 1f);
            Assert.AreEqual(0f, uv[0].x, Tolleranza, "u parte da zero dopo lo spostamento a interi");
            Assert.AreEqual(4f, uv[2].x, Tolleranza, "u segue la lunghezza in metri");
            foreach (var coordinate in uv)
            {
                Assert.GreaterOrEqual(coordinate.y, fascia.VMin - Tolleranza);
                Assert.LessOrEqual(coordinate.y, fascia.VMax + Tolleranza);
            }
            Assert.AreEqual(fascia.VMin, uv[0].y, Tolleranza);
            Assert.AreEqual(fascia.VMax, uv[2].y, Tolleranza);
        }

        [Test]
        public void Fascia_Traslata_RestaPiccola()
        {
            var pezzo = MeshDiProva.Quad(new Vector3(1500f, 0f, 0f), new Vector3(1504f, 0f, 0f),
                new Vector3(1504f, 0.3f, 0f), new Vector3(1500f, 0.3f, 0f), Vector3.forward);
            var uv = TrimSheet.Fascia(fascia, pezzo.Vertici, pezzo.Normali, 0.5f);
            Assert.AreEqual(0f, uv[0].x, Tolleranza);
            Assert.Less(uv[2].x, 4f / 0.5f + 1f);
        }

        [Test]
        public void Fascia_FacciaOrizzontale_AlCentro()
        {
            var sopra = MeshDiProva.Quad(Vector3.zero, new Vector3(0f, 0f, 1f), new Vector3(4f, 0f, 1f),
                new Vector3(4f, 0f, 0f), Vector3.up);
            var uv = TrimSheet.Fascia(fascia, sopra.Vertici, sopra.Normali, 1f);
            foreach (var coordinate in uv) Assert.AreEqual(0.375f, coordinate.y, Tolleranza);
        }

        [Test]
        public void FasciaSconosciuta_Eccezione()
        {
            Assert.Throws<ArgumentException>(() => TrimSheet.Trova(Fasce, "Oro"));
            Assert.AreEqual("Macigno", TrimSheet.Trova(Fasce, "Macigno").Nome);
        }

        [Test]
        public void Fascia_RipetizioneNonValida_Eccezione()
        {
            var pezzo = MeshDiProva.Quad(Vector3.zero, Vector3.one, Vector3.one, Vector3.one, Vector3.forward);
            Assert.Throws<ArgumentException>(() => TrimSheet.Fascia(fascia, pezzo.Vertici, pezzo.Normali, 0f));
            Assert.Throws<ArgumentException>(() => TrimSheet.Fascia(fascia, null, pezzo.Normali, 1f));
        }
    }
}
