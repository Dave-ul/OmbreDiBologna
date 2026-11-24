using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    public class TragittoTest
    {
        const float Tolleranza = 1e-4f;
        static readonly Vector3 Da = new(0f, 1f, 0f);
        static readonly Vector3 A = new(2f, 3f, 0f);
        const float Durata = 0.5f;

        [Test]
        public void Dritto_ParteDallInizioEFinisceAllArrivo()
        {
            var tragitto = Tragitto.Dritto(Da, A, Durata);
            Assert.AreEqual(0f, Vector3.Distance(Da, tragitto.Punto(0f)), Tolleranza);
            Assert.AreEqual(0f, Vector3.Distance(A, tragitto.Punto(Durata)), Tolleranza);
            Assert.AreEqual(0f, Vector3.Distance(A, tragitto.Punto(Durata * 3f)), Tolleranza);
        }

        [Test]
        public void Dritto_AMetaTempo_EAMetaStrada()
        {
            var tragitto = Tragitto.Dritto(Da, A, Durata);
            Assert.AreEqual(0f, Vector3.Distance((Da + A) * 0.5f, tragitto.Punto(Durata * 0.5f)), Tolleranza);
        }

        [Test]
        public void AdArco_AMetaTempo_SaleDellAltezzaDellArco()
        {
            const float arco = 0.4f;
            var tragitto = Tragitto.AdArco(Da, A, arco, Durata);
            var atteso = (Da + A) * 0.5f + Vector3.up * arco;
            Assert.AreEqual(0f, Vector3.Distance(atteso, tragitto.Punto(Durata * 0.5f)), Tolleranza);
        }

        [Test]
        public void Scavalco_PrimaSaleEPoiAvanza()
        {
            var arrivo = new Vector3(0f, 3f, 1f);
            var tragitto = Tragitto.Scavalco(Da, arrivo, 0.3f, Durata);
            var aMeta = tragitto.Punto(Durata * 0.5f);
            var salita = (aMeta.y - Da.y) / (arrivo.y - Da.y);
            var avanzamento = (aMeta.z - Da.z) / (arrivo.z - Da.z);
            Assert.Greater(salita, avanzamento);
        }

        [Test]
        public void Finito_SoloDopoLaDurata()
        {
            var tragitto = Tragitto.Dritto(Da, A, Durata);
            Assert.IsFalse(tragitto.Finito(Durata * 0.9f));
            Assert.IsTrue(tragitto.Finito(Durata));
        }

        [Test]
        public void DurataNulla_EFinitoSubitoAllArrivo()
        {
            var tragitto = Tragitto.Dritto(Da, A, 0f);
            Assert.IsTrue(tragitto.Finito(0f));
            Assert.AreEqual(0f, Vector3.Distance(A, tragitto.Punto(0f)), Tolleranza);
        }
    }
}
