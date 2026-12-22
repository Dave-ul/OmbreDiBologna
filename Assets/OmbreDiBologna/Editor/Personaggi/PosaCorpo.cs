using System;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>Le grandezze di una posa: posizioni in metri nello spazio della figura (piedi a zero, +Z davanti, +X destra), giri in gradi.</summary>
    public enum Dato
    {
        Bacino, BacinoGiro, Schiena, Testa,
        ManoS, ManoD, GomitoS, GomitoD, DitaS, DitaD, PalmoS, PalmoD,
        PiedeS, PiedeD, PiedeGiroS, PiedeGiroD, GinocchioS, GinocchioD,
        /// <summary>x = pugno sinistro, y = pugno destro, da 0 (aperto) a 1 (chiuso).</summary>
        Pugni,
    }

    /// <summary>Una posa chiave. Mani e piedi sono i polsi e le caviglie; gomiti e ginocchia dicono da che parte sporgono.</summary>
    public sealed class PosaCorpo
    {
        public static readonly int Dati = Enum.GetValues(typeof(Dato)).Length;
        /// <summary>Il bacino della figura in piedi, attorno a cui girano le pose legate al bacino.</summary>
        public static readonly Vector3 BacinoInPiedi = new Vector3(0f, 0.88f, 0f);
        /// <summary>Altezza della caviglia col piede piatto a terra.</summary>
        public const float Caviglia = 0.075f;

        public readonly float Tempo;
        readonly Vector3[] valori;

        PosaCorpo(float tempo, Vector3[] valori)
        {
            Tempo = tempo;
            this.valori = valori;
        }

        public Vector3 this[Dato dato] => valori[(int)dato];

        public static PosaCorpo Da(float tempo, Vector3[] valori) => new PosaCorpo(tempo, valori);

        /// <summary>In piedi, braccia lungo i fianchi.</summary>
        public static PosaCorpo InPiedi()
        {
            var p = new PosaCorpo(0f, new Vector3[Dati]);
            return p.Con(Dato.Bacino, 0f, BacinoInPiedi.y, 0f)
                .Mani(0.29f, 0.92f, 0f).Gomiti(0.4f, 0f, -1f).Dita(0f, -1f, 0.25f).Palmi(-1f, 0f, 0f)
                .Piedi(0.11f, Caviglia, 0f).GiroPiedi(0f, 12f, 0f).Ginocchia(0.15f, 0f, 1f).Pugno(0.3f, 0.3f);
        }

        public PosaCorpo A(float tempo) => new PosaCorpo(tempo, valori);

        public PosaCorpo Con(Dato dato, float x, float y, float z)
        {
            var copia = (Vector3[])valori.Clone();
            copia[(int)dato] = new Vector3(x, y, z);
            return new PosaCorpo(Tempo, copia);
        }

        // Le coppie simmetriche: si dà il lato destro, il sinistro è lo specchio.
        public PosaCorpo Mani(float x, float y, float z) => Con(Dato.ManoD, x, y, z).Con(Dato.ManoS, -x, y, z);
        public PosaCorpo Gomiti(float x, float y, float z) => Con(Dato.GomitoD, x, y, z).Con(Dato.GomitoS, -x, y, z);
        public PosaCorpo Dita(float x, float y, float z) => Con(Dato.DitaD, x, y, z).Con(Dato.DitaS, -x, y, z);
        public PosaCorpo Palmi(float x, float y, float z) => Con(Dato.PalmoD, x, y, z).Con(Dato.PalmoS, -x, y, z);
        public PosaCorpo Piedi(float x, float y, float z) => Con(Dato.PiedeD, x, y, z).Con(Dato.PiedeS, -x, y, z);
        public PosaCorpo GiroPiedi(float x, float y, float z) => Con(Dato.PiedeGiroD, x, y, z).Con(Dato.PiedeGiroS, x, -y, -z);
        public PosaCorpo Ginocchia(float x, float y, float z) => Con(Dato.GinocchioD, x, y, z).Con(Dato.GinocchioS, -x, y, z);
        public PosaCorpo Pugno(float sinistro, float destro) => Con(Dato.Pugni, sinistro, destro, 0f);

        /// <summary>Tutta la mano destra insieme: polso, verso delle dita e del palmo.</summary>
        public PosaCorpo Destra(Vector3 polso, Vector3 dita, Vector3 palmo) =>
            Con(Dato.ManoD, polso.x, polso.y, polso.z).Con(Dato.DitaD, dita.x, dita.y, dita.z).Con(Dato.PalmoD, palmo.x, palmo.y, palmo.z);

        public PosaCorpo Sinistra(Vector3 polso, Vector3 dita, Vector3 palmo) =>
            Con(Dato.ManoS, polso.x, polso.y, polso.z).Con(Dato.DitaS, dita.x, dita.y, dita.z).Con(Dato.PalmoS, palmo.x, palmo.y, palmo.z);

        /// <summary>
        /// La posa al tempo dato, con curve morbide che non superano mai le pose chiave: dove una grandezza inverte il verso
        /// si ferma, altrove passa con la pendenza media. In ciclo l'ultima posa si raccorda con la prima.
        /// </summary>
        public static PosaCorpo Interpola(PosaCorpo[] pose, float tempo, bool ciclo)
        {
            var i = 0;
            while (i < pose.Length - 2 && tempo >= pose[i + 1].Tempo) i++;
            var da = pose[i];
            var a = pose[i + 1];
            var durata = Mathf.Max(1e-4f, a.Tempo - da.Tempo);
            var t = Mathf.Clamp01((tempo - da.Tempo) / durata);
            var valori = new Vector3[Dati];
            for (var d = 0; d < Dati; d++)
                for (var asse = 0; asse < 3; asse++)
                    valori[d][asse] = Hermite(da.valori[d][asse], a.valori[d][asse],
                        Pendenza(pose, i, d, asse, ciclo) * durata, Pendenza(pose, i + 1, d, asse, ciclo) * durata, t);
            return new PosaCorpo(tempo, valori);
        }

        static float Pendenza(PosaCorpo[] pose, int i, int d, int asse, bool ciclo)
        {
            var ultima = pose.Length - 1;
            if ((i == 0 || i == ultima) && !ciclo) return 0f;
            var prima = i == 0 ? ultima - 1 : i - 1;
            var dopo = i == ultima ? 1 : i + 1;
            var tempoPrima = i == 0 ? pose[ultima].Tempo - pose[prima].Tempo : pose[i].Tempo - pose[prima].Tempo;
            var tempoDopo = i == ultima ? pose[1].Tempo : pose[dopo].Tempo - pose[i].Tempo;
            var su = pose[i].valori[d][asse] - pose[prima].valori[d][asse];
            var giu = pose[dopo].valori[d][asse] - pose[i].valori[d][asse];
            return su * giu <= 0f ? 0f : (su + giu) / Mathf.Max(1e-4f, tempoPrima + tempoDopo);
        }

        static float Hermite(float a, float b, float ta, float tb, float t)
        {
            var t2 = t * t;
            var t3 = t2 * t;
            return (2f * t3 - 3f * t2 + 1f) * a + (t3 - 2f * t2 + t) * ta + (3f * t2 - 2f * t3) * b + (t3 - t2) * tb;
        }

        /// <summary>Mani, piedi e i loro versi scritti come se il bacino fosse dritto, portati dove il bacino è davvero.</summary>
        public PosaCorpo LegataAlBacino()
        {
            var giro = Quaternion.Euler(this[Dato.BacinoGiro]);
            var copia = (Vector3[])valori.Clone();
            foreach (var d in new[] { Dato.ManoS, Dato.ManoD, Dato.PiedeS, Dato.PiedeD })
                copia[(int)d] = this[Dato.Bacino] + giro * (this[d] - BacinoInPiedi);
            foreach (var d in new[] { Dato.GomitoS, Dato.GomitoD, Dato.DitaS, Dato.DitaD, Dato.PalmoS, Dato.PalmoD, Dato.GinocchioS, Dato.GinocchioD })
                copia[(int)d] = giro * this[d];
            foreach (var d in new[] { Dato.PiedeGiroS, Dato.PiedeGiroD })
                copia[(int)d] = (giro * Quaternion.Euler(this[d])).eulerAngles;
            return new PosaCorpo(Tempo, copia);
        }

        /// <summary>La stessa posa vista da una figura che intanto si è spostata (le mani restano sul bordo del muro).</summary>
        public PosaCorpo Spostata(Vector3 strada)
        {
            var copia = (Vector3[])valori.Clone();
            foreach (var d in new[] { Dato.Bacino, Dato.ManoS, Dato.ManoD, Dato.PiedeS, Dato.PiedeD }) copia[(int)d] -= strada;
            return new PosaCorpo(Tempo, copia);
        }
    }
}
