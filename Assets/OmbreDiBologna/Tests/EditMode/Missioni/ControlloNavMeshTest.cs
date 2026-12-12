using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>
    /// Il controllo che il builder fa sugli agenti della missione: un agente sta fuori dalla NavMesh quando il punto più
    /// vicino del reticolo è più lontano di metà della sua altezza. Nella missione 5 l'uomo di Ferracane sul cammino dei
    /// tetti stava 18 m sopra il piano e Ferracane 28 m fuori dal riquadro cotto: la build Web li segnalava a ogni avvio.
    /// </summary>
    public class ControlloNavMeshTest
    {
        static AgenteDaControllare Agente(string nome, Vector3 posizione, float altezza) =>
            new(nome, posizione, altezza);

        static float SempreVicino(Vector3 punto) => 0f;

        [Test]
        public void UnAgenteSullaNavMesh_NonEFuori()
        {
            var agenti = new List<AgenteDaControllare> { Agente("Guardia", Vector3.zero, 1.8f) };

            var fuori = ControlloNavMesh.FuoriNavMesh(agenti, SempreVicino);

            Assert.IsEmpty(fuori);
        }

        [Test]
        public void UnAgentePiuLontanoDiMezzaAltezza_EFuori()
        {
            var agenti = new List<AgenteDaControllare> { Agente("Uomo di Ferracane 0", new Vector3(0f, 18.05f, 0f), 1.8f) };

            var fuori = ControlloNavMesh.FuoriNavMesh(agenti, punto => punto.y);

            Assert.AreEqual(1, fuori.Count);
            StringAssert.Contains("Uomo di Ferracane 0", fuori[0]);
            StringAssert.Contains("18", fuori[0], "il messaggio dice quanto sta lontano");
        }

        [Test]
        public void ProprioAMezzaAltezza_NonEFuori()
        {
            // Mezza altezza è il limite: a 0,9 m un agente di 1,8 m si arrampica ancora sulla NavMesh.
            var agenti = new List<AgenteDaControllare> { Agente("Al limite", Vector3.zero, 1.8f) };

            Assert.IsEmpty(ControlloNavMesh.FuoriNavMesh(agenti, _ => 0.9f));
            Assert.AreEqual(1, ControlloNavMesh.FuoriNavMesh(agenti, _ => 0.91f).Count);
        }

        [Test]
        public void NessunPuntoTrovato_EFuori()
        {
            var agenti = new List<AgenteDaControllare> { Agente("Lontano", Vector3.zero, 1.8f) };

            var fuori = ControlloNavMesh.FuoriNavMesh(agenti, _ => float.PositiveInfinity);

            Assert.AreEqual(1, fuori.Count);
            StringAssert.Contains("nessun punto", fuori[0]);
        }

        [Test]
        public void IlMessaggio_DiceNomePosizioneEDistanza()
        {
            var agenti = new List<AgenteDaControllare>
            {
                Agente("Giovanni Ferracane", new Vector3(531.85f, 0f, 311.91f), 1.7f),
            };

            var fuori = ControlloNavMesh.FuoriNavMesh(agenti, _ => 27.1f);

            Assert.AreEqual(1, fuori.Count);
            StringAssert.Contains("Giovanni Ferracane", fuori[0]);
            StringAssert.Contains("531.9", fuori[0]);
            StringAssert.Contains("311.9", fuori[0]);
            StringAssert.Contains("27.1", fuori[0]);
            StringAssert.Contains("0.85", fuori[0], "il limite è metà altezza");
        }

        [Test]
        public void UnAllestimentoSenzaAgenti_NonHaRighe()
        {
            // L'epilogo non ha NavMesh e non deve avere agenti: nessuna riga vuol dire che va bene così.
            Assert.IsEmpty(ControlloNavMesh.AgentiSenzaNavMesh(new List<AgenteDaControllare>()));
        }

        [Test]
        public void UnAgenteInUnAllestimentoSenzaNavMesh_SiElenca()
        {
            // La Compagnia dell'epilogo si accende senza NavMesh: un suo agente darebbe "Failed to create agent".
            var agenti = new List<AgenteDaControllare> { Agente("Spettatore", new Vector3(531.85f, 0f, 311.91f), 1.7f) };

            var rimasti = ControlloNavMesh.AgentiSenzaNavMesh(agenti);

            Assert.AreEqual(1, rimasti.Count);
            StringAssert.Contains("Spettatore", rimasti[0]);
            StringAssert.Contains("531.9", rimasti[0]);
            StringAssert.Contains("NavMeshAgent", rimasti[0]);
        }

        [Test]
        public void UnColliderInvisibileInQuota_EFuori()
        {
            // La scatola dei tetti resta in scena come pavimento invisibile a 18 m: va tolta dopo la cottura.
            var collider = new List<ColliderDaControllare> { new("Cottura dei tetti", new Vector3(0f, 18.05f, 0f)) };

            var nascosti = ControlloNavMesh.ColliderInvisibili(collider);

            Assert.AreEqual(1, nascosti.Count);
            StringAssert.Contains("Cottura dei tetti", nascosti[0]);
            StringAssert.Contains("18", nascosti[0], "il messaggio dice la quota");
        }

        [Test]
        public void IlPianoATerra_NonEFuori()
        {
            // Il piano a terra sta a filo del selciato e resta in scena: non è un collider in quota.
            var collider = new List<ColliderDaControllare> { new("Area", new Vector3(0f, -0.5f, 0f)) };

            Assert.IsEmpty(ControlloNavMesh.ColliderInvisibili(collider));
        }

        [Test]
        public void PiuAgentiFuori_SiElencanoTutti()
        {
            var agenti = new List<AgenteDaControllare>
            {
                Agente("Primo", Vector3.zero, 1.8f),
                Agente("Secondo", Vector3.zero, 1.8f),
                Agente("Terzo", Vector3.zero, 1.8f),
            };
            var distanze = new Dictionary<string, float> { ["Primo"] = 0f, ["Secondo"] = 4f, ["Terzo"] = 9f };
            var indice = 0;

            var fuori = ControlloNavMesh.FuoriNavMesh(agenti, _ =>
            {
                var distanza = distanze[indice == 0 ? "Primo" : indice == 1 ? "Secondo" : "Terzo"];
                indice++;
                return distanza;
            });

            Assert.AreEqual(2, fuori.Count);
            StringAssert.Contains("Secondo", fuori[0]);
            StringAssert.Contains("Terzo", fuori[1]);
        }
    }
}
