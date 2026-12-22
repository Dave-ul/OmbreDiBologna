using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OmbreDiBologna.Editor;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Tests
{
    /// <summary>Le clip vere, campionate sulla figura vera passando per l'Animator.</summary>
    public class ClipDaCodiceTest
    {
        const int Campioni = 12;
        const float ErroreMassimo = 0.03f;
        /// <summary>Fra una posa chiave e l'altra il bersaglio può uscire di poco dalla portata: il braccio resta teso.</summary>
        const float ErroreInPassaggio = 0.1f;

        FiguraDiProva figura;
        CampioneAnimazione campione;

        [OneTimeSetUp]
        public void Prepara()
        {
            if (AssetDatabase.LoadAssetAtPath<AnimationClip>($"{CostruttoreAnimazioni.Cartella}/Idle_Loop.anim") == null)
                Assert.Ignore("Mancano gli asset di Quaternius (fuori da git): si importano con ImportaEsterni.");
            figura = new FiguraDiProva(RuoloFigura.Lucio);
            campione = new CampioneAnimazione(figura.Oggetto);
        }

        [OneTimeTearDown]
        public void Pulisci()
        {
            campione?.Dispose();
            figura?.Dispose();
        }

        static AnimationClip Clip(string nome) =>
            AssetDatabase.LoadAssetAtPath<AnimationClip>($"{CostruttoreAnimazioni.Cartella}/{nome}.anim");

        static ConfigArrampicata Arrampicata =>
            AssetDatabase.LoadAssetAtPath<ConfigArrampicata>($"{AssetGenerati.CartellaConfig}/ConfigArrampicata.asset");

        [Test]
        public void ManiEPiedi_StannoDoveDiceLaPosa()
        {
            var fuori = new List<string>();
            foreach (var definizione in PoseFigura.Tutte(Arrampicata))
            {
                var clip = Clip(definizione.Nome);
                Assert.IsNotNull(clip, definizione.Nome);
                var chiavi = definizione.Pose.Select(p => (Tempo: p.Tempo, Massimo: ErroreMassimo));
                var passaggi = Enumerable.Range(0, Campioni + 1).Select(c => (Tempo: definizione.Durata * c / Campioni, Massimo: ErroreInPassaggio));
                foreach (var (tempo, massimo) in chiavi.Concat(passaggi))
                {
                    campione.Metti(clip, tempo);
                    var posa = definizione.Al(tempo);
                    foreach (var (osso, dato) in new[] { ("hand_l", Dato.ManoS), ("hand_r", Dato.ManoD), ("foot_l", Dato.PiedeS), ("foot_r", Dato.PiedeD) })
                    {
                        var errore = Vector3.Distance(campione.Osso(osso).position, posa[dato]);
                        if (errore > massimo) fuori.Add($"{definizione.Nome} {tempo:0.00}s {osso}: {errore * 100f:0.0} cm");
                    }
                }
            }
            Assert.IsEmpty(fuori, string.Join("\n", fuori));
        }

        [Test]
        public void InCiclo_LaFineRiprendeLInizio()
        {
            foreach (var definizione in PoseFigura.Tutte(Arrampicata).Where(d => d.Ciclo))
            {
                campione.Metti(Clip(definizione.Nome), 0f);
                var prima = campione.Osso("hand_r").position;
                campione.Metti(Clip(definizione.Nome), definizione.Durata - 1e-3f);
                Assert.Less(Vector3.Distance(prima, campione.Osso("hand_r").position), ErroreMassimo, definizione.Nome);
            }
        }

        [Test]
        public void TutteLeClipDiQuaternius_GuardanoAvanti()
        {
            foreach (var nome in new[] { "Idle_Loop", "Walk_Loop", "Jog_Fwd_Loop", "Sprint_Loop", "Crouch_Fwd_Loop", "Sword_Idle", "Swim_Idle_Loop", "Sitting_Idle_Loop" })
            {
                campione.Metti(Clip(nome), 0f);
                Assert.Greater(Vector3.ProjectOnPlane(campione.Osso("spine_03").forward, Vector3.up).normalized.z, 0.6f, nome);
            }
        }

        [Test]
        public void ChiCade_FinisceATerra()
        {
            var morte = Clip("Death01");
            campione.Metti(morte, morte.length);
            Assert.Less(campione.Osso("pelvis").position.y, 0.25f);
            var vittima = Clip("LayToIdle");
            campione.Metti(vittima, 0f);
            Assert.Less(campione.Osso("pelvis").position.y, 0.25f);
            campione.Metti(vittima, vittima.length);
            Assert.Greater(campione.Osso("pelvis").position.y, 0.7f);
        }

        [Test]
        public void Radice_RestaNellaPosa()
        {
            foreach (var percorso in AssetDatabase.FindAssets("t:AnimationClip", new[] { CostruttoreAnimazioni.Cartella }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var dati = AnimationUtility.GetAnimationClipSettings(AssetDatabase.LoadAssetAtPath<AnimationClip>(percorso));
                Assert.IsTrue(dati.loopBlendPositionY && dati.loopBlendOrientation && dati.loopBlendPositionXZ, percorso);
            }
        }

        [Test]
        public void Velocita_NaturaliCrescenti()
        {
            var config = CostruttoreAnimazioni.Config();
            for (var i = 1; i < config.Locomozione.Length; i++)
                Assert.Greater(config.Locomozione[i].VelocitaNaturale, config.Locomozione[i - 1].VelocitaNaturale + 0.3f, config.Locomozione[i].NomeStato);
            Assert.Greater(config.Accovacciata[1].VelocitaNaturale, 0.3f);
        }
    }
}
