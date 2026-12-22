using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Trasforma le pose di <see cref="PoseFigura"/> in clip umanoidi: mette le ossa di una figura vera con una IK a due ossa
    /// (<see cref="IkDueOssa"/>), legge la posa con <see cref="HumanPoseHandler"/> e la scrive come curve di muscoli e di radice.
    /// </summary>
    public sealed class ClipDaCodice : System.IDisposable
    {
        const float Fps = 30f;
        /// <summary>Quanto si alza la spalla per arrivare in alto, in gradi.</summary>
        const float AlzataSpalla = 28f;
        const float PugnoChiuso = -0.85f;

        /// <summary>Le ossa del tronco a riposo, dritte davanti (Idle_Loop le tiene un po' di lato): beccheggio in gradi.</summary>
        static readonly (string Osso, float Beccheggio, float Schiena, float Testa)[] Tronco =
        {
            ("pelvis", 9f, 0f, 0f), ("spine_01", 0f, 0.33f, 0f), ("spine_02", 0f, 0.67f, 0f), ("spine_03", 0f, 1f, 0f),
            ("neck_01", 20f, 1f, 0.4f), ("Head", 6f, 1f, 1f),
        };

        /// <summary>Il piede piatto: la punta (asse Y dell'osso) davanti e in basso, la suola (asse Z) sotto.</summary>
        static readonly Quaternion PiedePiatto = Quaternion.LookRotation(new Vector3(0f, -0.9f, -0.43f), new Vector3(0f, -0.43f, 0.9f));

        readonly CampioneAnimazione campione;
        readonly HumanPoseHandler lettore;
        readonly Quaternion[] clavicole = new Quaternion[2];
        readonly int[][] dita = { IndiciDita("Left"), IndiciDita("Right") };

        /// <param name="figura">Una figura in scena, nell'origine e dritta.</param>
        public ClipDaCodice(GameObject figura, AnimationClip riposo)
        {
            campione = new CampioneAnimazione(figura);
            campione.Metti(riposo, 0f);
            // Lo scheletro dell'avatar comincia dal padre di "Armature": con un'altra radice la posa letta è sempre quella neutra.
            lettore = new HumanPoseHandler(campione.Animatore.avatar, campione.Osso("Armature").parent);
            // Le clavicole restano come a riposo rispetto al petto.
            var petto = campione.Osso("spine_03").rotation;
            clavicole[0] = Quaternion.Inverse(petto) * campione.Osso("clavicle_l").rotation;
            clavicole[1] = Quaternion.Inverse(petto) * campione.Osso("clavicle_r").rotation;
        }

        static int[] IndiciDita(string lato)
        {
            var indici = new List<int>();
            for (var i = 0; i < HumanTrait.MuscleCount; i++)
            {
                var nome = HumanTrait.MuscleName[i];
                if (nome.StartsWith(lato + " ", System.StringComparison.Ordinal) && nome.EndsWith("Stretched", System.StringComparison.Ordinal)
                    && !nome.Contains("Thumb")) indici.Add(i);
            }
            return indici.ToArray();
        }

        /// <summary>Il nome della curva di un muscolo: le dita nelle clip si chiamano "LeftHand.Index.1 Stretched".</summary>
        public static string NomeCurva(int muscolo)
        {
            var nome = HumanTrait.MuscleName[muscolo];
            foreach (var dito in new[] { "Thumb", "Index", "Middle", "Ring", "Little" })
            foreach (var lato in new[] { "Left", "Right" })
                if (nome.StartsWith($"{lato} {dito} ", System.StringComparison.Ordinal))
                    return $"{lato}Hand.{dito}.{nome.Substring(lato.Length + dito.Length + 2)}";
            return nome;
        }

        public AnimationClip Crea(ClipPose definizione)
        {
            var tempi = CurveAnimazione.Tempi(definizione.Durata, Fps);
            var muscoli = new float[HumanTrait.MuscleCount][];
            for (var m = 0; m < muscoli.Length; m++) muscoli[m] = new float[tempi.Length];
            var radice = new float[7][];
            for (var c = 0; c < radice.Length; c++) radice[c] = new float[tempi.Length];
            var posa = new HumanPose();
            var prima = Quaternion.identity;
            for (var i = 0; i < tempi.Length; i++)
            {
                var corpo = definizione.Al(tempi[i]);
                Metti(corpo);
                lettore.GetHumanPose(ref posa);
                ChiudiPugni(ref posa, corpo[Dato.Pugni]);
                for (var m = 0; m < muscoli.Length; m++) muscoli[m][i] = posa.muscles[m];
                var giro = posa.bodyRotation;
                if (i > 0 && Quaternion.Dot(prima, giro) < 0f) giro = new Quaternion(-giro.x, -giro.y, -giro.z, -giro.w);
                prima = giro;
                for (var asse = 0; asse < 3; asse++) radice[asse][i] = posa.bodyPosition[asse];
                for (var asse = 0; asse < 4; asse++) radice[3 + asse][i] = giro[asse];
            }
            var clip = new AnimationClip { name = definizione.Nome, frameRate = Fps };
            for (var m = 0; m < muscoli.Length; m++) Scrivi(clip, NomeCurva(m), tempi, muscoli[m]);
            var nomi = new[] { "RootT.x", "RootT.y", "RootT.z", "RootQ.x", "RootQ.y", "RootQ.z", "RootQ.w" };
            for (var c = 0; c < nomi.Length; c++) Scrivi(clip, nomi[c], tempi, radice[c]);
            CurveAnimazione.RadiceNellaPosa(clip, definizione.Ciclo, true);
            return clip;
        }

        static void Scrivi(AnimationClip clip, string proprieta, float[] tempi, float[] valori) =>
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("", typeof(Animator), proprieta),
                CurveAnimazione.Riduci(tempi, valori, CurveAnimazione.Tolleranza(proprieta)));

        void ChiudiPugni(ref HumanPose posa, Vector3 pugni)
        {
            for (var lato = 0; lato < 2; lato++)
                foreach (var m in dita[lato]) posa.muscles[m] = Mathf.Lerp(0.5f, PugnoChiuso, pugni[lato]);
        }

        /// <summary>Mette le ossa della figura nella posa data.</summary>
        public void Metti(PosaCorpo posa)
        {
            var bacino = Quaternion.Euler(posa[Dato.BacinoGiro]);
            foreach (var (nome, beccheggio, schiena, testa) in Tronco)
            {
                var osso = campione.Osso(nome);
                if (nome == "pelvis") osso.position = posa[Dato.Bacino];
                osso.rotation = bacino * Quaternion.Euler(posa[Dato.Schiena] * schiena) * Quaternion.Euler(posa[Dato.Testa] * testa)
                    * Quaternion.Euler(beccheggio, 0f, 0f);
            }
            Braccio("l", 0, posa[Dato.ManoS], posa[Dato.GomitoS], posa[Dato.DitaS], -posa[Dato.PalmoS]);
            Braccio("r", 1, posa[Dato.ManoD], posa[Dato.GomitoD], posa[Dato.DitaD], posa[Dato.PalmoD]);
            Gamba("l", posa[Dato.PiedeS], posa[Dato.GinocchioS], posa[Dato.PiedeGiroS]);
            Gamba("r", posa[Dato.PiedeD], posa[Dato.GinocchioD], posa[Dato.PiedeGiroD]);
        }

        /// <param name="laterale">L'asse X dell'osso della mano: il palmo a destra, il dorso a sinistra.</param>
        void Braccio(string lato, int indice, Vector3 polso, Vector3 gomito, Vector3 dita, Vector3 laterale)
        {
            var petto = campione.Osso("spine_03").rotation;
            var clavicola = campione.Osso("clavicle_" + lato);
            clavicola.rotation = petto * clavicole[indice];
            var alto = petto * Vector3.up;
            var verso = (polso - campione.Osso("upperarm_" + lato).position).normalized;
            var alzata = Mathf.Clamp01(Vector3.Dot(verso, alto)) * AlzataSpalla * (indice == 0 ? -1f : 1f);
            clavicola.rotation = Quaternion.AngleAxis(alzata, petto * Vector3.forward) * clavicola.rotation;
            Arto("upperarm_" + lato, "lowerarm_" + lato, "hand_" + lato, polso, gomito);
            var asse = dita.normalized;
            var fianco = IkDueOssa.Perpendicolare(laterale, asse);
            campione.Osso("hand_" + lato).rotation = Quaternion.LookRotation(Vector3.Cross(fianco, asse), asse);
        }

        void Gamba(string lato, Vector3 caviglia, Vector3 ginocchio, Vector3 giro)
        {
            Arto("thigh_" + lato, "calf_" + lato, "foot_" + lato, caviglia, ginocchio);
            campione.Osso("foot_" + lato).rotation = Quaternion.Euler(giro) * PiedePiatto;
        }

        /// <summary>Le ossa vanno lungo il loro asse Y e si piegano attorno all'asse X, verso l'asse Z.</summary>
        void Arto(string nomePrimo, string nomeSecondo, string nomePunta, Vector3 bersaglio, Vector3 verso)
        {
            var primo = campione.Osso(nomePrimo);
            var secondo = campione.Osso(nomeSecondo);
            var punta = campione.Osso(nomePunta);
            var arto = IkDueOssa.Risolvi(primo.position, bersaglio, verso,
                Vector3.Distance(primo.position, secondo.position), Vector3.Distance(secondo.position, punta.position));
            var sporgenza = IkDueOssa.Perpendicolare(verso, (arto.Punta - primo.position).normalized);
            primo.rotation = Lungo(arto.Snodo - primo.position, -sporgenza);
            secondo.rotation = Lungo(arto.Punta - arto.Snodo, -sporgenza);
        }

        static Quaternion Lungo(Vector3 asse, Vector3 piega)
        {
            asse.Normalize();
            return Quaternion.LookRotation(IkDueOssa.Perpendicolare(piega, asse), asse);
        }

        public void Dispose()
        {
            lettore.Dispose();
            campione.Dispose();
        }
    }
}
