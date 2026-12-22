using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OmbreDiBologna.Editor
{
    /// <summary>Una clip scritta da codice: pose chiave, se gira in ciclo e quando cade il colpo (0-1).</summary>
    public sealed class ClipPose
    {
        public string Nome;
        public bool Ciclo;
        public PosaCorpo[] Pose;
        /// <summary>Punto della clip (0-1) in cui la lama arriva; zero se non colpisce.</summary>
        public float Colpo;
        /// <summary>Strada che la figura fa nel gioco mentre la clip va da 0 a 1: le pose sono scritte da fermi, nel mondo.</summary>
        public Func<float, Vector3> Strada;
        /// <summary>Mani e piedi seguono il giro del bacino (il corpo che ruota nel tuffo).</summary>
        public bool LegataAlBacino;

        public float Durata => Pose[^1].Tempo;

        public PosaCorpo Al(float tempo)
        {
            var posa = PosaCorpo.Interpola(Pose, tempo, Ciclo);
            if (LegataAlBacino) posa = posa.LegataAlBacino();
            return Strada != null ? posa.Spostata(Strada(tempo / Durata)) : posa;
        }
    }

    /// <summary>
    /// Le animazioni che Quaternius non ha, scritte come pose in metri e gradi: arrampicata, scavalco, tuffo, corda, parata,
    /// colpi col pugnale, gesti, tosse, barcollo. Le misure di mani e muro sono quelle di <see cref="ConfigArrampicata"/>.
    /// </summary>
    public static class PoseFigura
    {
        /// <summary>I polsi stanno poco sotto e poco prima del bordo: sul bordo ci sono le dita.</summary>
        const float PolsoSottoBordo = 0.05f;
        const float PolsoPrimaDelMuro = 0.08f;
        const float LarghezzaPresa = 0.22f;

        static readonly Vector3 Sinistra = Vector3.left;
        static readonly Vector3 Avanti = Vector3.forward;
        static readonly Vector3 Alto = Vector3.up;

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static PosaCorpo InPiedi => PosaCorpo.InPiedi();

        public static List<ClipPose> Tutte(ConfigArrampicata arrampicata) => new List<ClipPose>
        {
            Appeso(arrampicata), SpostamentoAppeso(arrampicata), SalitaBordo(arrampicata), Pioli(arrampicata),
            Scavalco(), Tuffo(), Corda(), Parata(), AttaccoPugnale(), FurtivoColpo(), Sbilanciata(), Tosse(), Parla(), Racconta(), Chinarsi(),
        };

        static ClipPose Clip(AnimazioneFigura quale, bool ciclo, params PosaCorpo[] pose)
        {
            if (ciclo) pose = pose.Take(pose.Length - 1).Append(pose[0].A(pose[^1].Tempo)).ToArray();
            return new ClipPose { Nome = quale.ToString(), Ciclo = ciclo, Pose = pose };
        }

        /// <summary>La mano destra che impugna: la lama esce dal lato del pollice.</summary>
        static PosaCorpo Impugna(this PosaCorpo posa, Vector3 polso, Vector3 lama, Vector3 palmo)
        {
            lama.Normalize();
            palmo = Vector3.ProjectOnPlane(palmo, lama).normalized;
            return posa.Destra(polso, Vector3.Cross(lama, palmo), palmo);
        }

        // ---- Arrampicata -------------------------------------------------------------------------------------------

        static PosaCorpo SulBordo(ConfigArrampicata a) => InPiedi
            .Con(Dato.Bacino, 0f, 0.77f, a.DistanzaDalMuro - 0.38f).Con(Dato.BacinoGiro, -8f, 0f, 0f)
            .Con(Dato.Schiena, 4f, 0f, 0f).Con(Dato.Testa, -22f, 0f, 0f)
            .Mani(LarghezzaPresa, a.AltezzaMani - PolsoSottoBordo, a.DistanzaDalMuro - PolsoPrimaDelMuro)
            .Dita(0f, 0.75f, 0.65f).Palmi(0f, -0.65f, 0.75f).Gomiti(0.6f, -1f, -0.3f).Pugno(0.55f, 0.55f)
            .Piedi(0.12f, 0.02f, a.DistanzaDalMuro - 0.20f).GiroPiedi(-25f, 8f, 0f).Ginocchia(0.35f, 0.2f, 1f);

        static ClipPose Appeso(ConfigArrampicata a)
        {
            var fermo = SulBordo(a);
            var respiro = fermo.Con(Dato.Bacino, 0f, 0.758f, a.DistanzaDalMuro - 0.39f).Con(Dato.Schiena, 2f, 0f, 0f).Con(Dato.Testa, -19f, 5f, 0f);
            return Clip(AnimazioneFigura.Appeso, true, fermo, respiro.A(1.3f), fermo.A(2.6f));
        }

        static ClipPose SpostamentoAppeso(ConfigArrampicata a)
        {
            var f = SulBordo(a);
            var y = a.AltezzaMani - PolsoSottoBordo;
            var z = a.DistanzaDalMuro - PolsoPrimaDelMuro;
            var zp = a.DistanzaDalMuro - 0.20f;
            // Una mano e il piede opposto si staccano, il peso va dall'altra parte; poi il contrario.
            var destra = f.Con(Dato.ManoD, 0.27f, y + 0.05f, z - 0.05f).Con(Dato.PiedeS, -0.15f, 0.10f, zp - 0.05f)
                .Con(Dato.Bacino, -0.04f, 0.77f, a.DistanzaDalMuro - 0.38f).Con(Dato.Schiena, 4f, 0f, 5f).Pugno(0.55f, 0.1f);
            var larga = f.Con(Dato.ManoD, 0.27f, y, z).Con(Dato.ManoS, -0.17f, y, z).Con(Dato.PiedeD, 0.17f, 0.02f, zp);
            var sinistra = f.Con(Dato.ManoS, -0.27f, y + 0.05f, z - 0.05f).Con(Dato.PiedeD, 0.15f, 0.10f, zp - 0.05f)
                .Con(Dato.Bacino, 0.04f, 0.77f, a.DistanzaDalMuro - 0.38f).Con(Dato.Schiena, 4f, 0f, -5f).Pugno(0.1f, 0.55f);
            return Clip(AnimazioneFigura.SpostamentoAppeso, true, f, destra.A(0.18f), larga.A(0.36f), sinistra.A(0.54f), f.A(0.72f));
        }

        static ClipPose Pioli(ConfigArrampicata a)
        {
            var f = SulBordo(a);
            var z = a.DistanzaDalMuro - PolsoPrimaDelMuro;
            var zp = a.DistanzaDalMuro - 0.20f;
            var bacino = a.DistanzaDalMuro - 0.38f;
            PosaCorpo Presa(float destra, float sinistra, float piedeD, float piedeS, float lato) => f
                .Con(Dato.ManoD, 0.16f, destra, z).Con(Dato.ManoS, -0.16f, sinistra, z)
                .Con(Dato.PiedeD, 0.12f, piedeD, zp).Con(Dato.PiedeS, -0.12f, piedeS, zp)
                .Con(Dato.Bacino, lato, 0.80f, bacino).Con(Dato.Schiena, 4f, lato * 120f, lato * -80f).Con(Dato.Testa, -28f, 0f, 0f);
            var destraAlta = Presa(1.54f, 1.20f, -0.02f, 0.30f, 0.03f);
            var sinistraAlta = Presa(1.20f, 1.54f, 0.30f, -0.02f, -0.03f);
            // A mezzo passo la mano che sale si stacca dal piolo.
            var versoSinistra = Presa(1.42f, 1.46f, 0.16f, 0.14f, 0f).Con(Dato.ManoS, -0.18f, 1.46f, z - 0.10f).Con(Dato.PiedeD, 0.14f, 0.18f, zp - 0.09f).Pugno(0.1f, 0.6f);
            var versoDestra = Presa(1.46f, 1.42f, 0.14f, 0.16f, 0f).Con(Dato.ManoD, 0.18f, 1.46f, z - 0.10f).Con(Dato.PiedeS, -0.14f, 0.18f, zp - 0.09f).Pugno(0.6f, 0.1f);
            return Clip(AnimazioneFigura.Pioli, true,
                destraAlta, versoSinistra.A(0.2f), sinistraAlta.A(0.4f), versoDestra.A(0.6f), destraAlta.A(0.8f));
        }

        static ClipPose SalitaBordo(ConfigArrampicata a)
        {
            var bordo = a.AltezzaMani;
            var muro = a.DistanzaDalMuro;
            var arrivo = V(0f, bordo, muro + a.ProfonditaScavalco);
            var tragitto = Tragitto.Scavalco(Vector3.zero, arrivo, a.SollevamentoScavalco, 1f);
            var appeso = SulBordo(a);
            var tirata = appeso.Con(Dato.Bacino, 0f, 1.14f, muro - 0.40f).Con(Dato.BacinoGiro, 5f, 0f, 0f).Con(Dato.Schiena, 14f, 0f, 0f)
                .Gomiti(0.7f, -0.4f, -1f).Con(Dato.PiedeD, 0.12f, 0.62f, muro - 0.20f).Con(Dato.PiedeS, -0.12f, 0.36f, muro - 0.20f);
            var appoggio = appeso.Con(Dato.Bacino, 0f, bordo + 0.10f, muro - 0.18f).Con(Dato.BacinoGiro, 30f, 0f, 0f).Con(Dato.Schiena, 25f, 0f, 0f)
                .Con(Dato.Testa, -30f, 0f, 0f).Mani(0.26f, bordo + 0.05f, muro + 0.05f).Dita(-0.2f, -0.1f, 1f).Palmi(0f, -1f, 0f)
                .Gomiti(0.8f, 0.2f, -1f).Pugno(0f, 0f)
                .Con(Dato.PiedeD, 0.16f, bordo - 0.25f, muro - 0.14f).Con(Dato.PiedeS, -0.12f, bordo - 0.62f, muro - 0.18f).GiroPiedi(10f, 10f, 0f);
            var ginocchio = appoggio.Con(Dato.Bacino, 0.02f, bordo + 0.48f, muro + 0.14f).Con(Dato.BacinoGiro, 32f, 0f, 0f).Con(Dato.Schiena, 28f, 0f, 0f)
                .Mani(0.30f, bordo + 0.42f, muro + 0.48f)
                .Con(Dato.PiedeD, 0.14f, bordo + PosaCorpo.Caviglia, muro + 0.24f).Con(Dato.PiedeS, -0.12f, bordo - 0.18f, muro - 0.10f)
                .Con(Dato.PiedeGiroD, 0f, 10f, 0f).Con(Dato.PiedeGiroS, 35f, -8f, 0f);
            var suGamba = InPiedi.Con(Dato.Bacino, 0.02f, bordo + 0.74f, muro + 0.34f).Con(Dato.BacinoGiro, 14f, 0f, 0f).Con(Dato.Schiena, 16f, 0f, 0f)
                .Mani(0.32f, bordo + 0.84f, muro + 0.40f).Con(Dato.PiedeD, 0.12f, bordo + PosaCorpo.Caviglia, muro + 0.34f)
                .Con(Dato.PiedeS, -0.11f, bordo + 0.18f, muro + 0.16f).Con(Dato.PiedeGiroS, 25f, -8f, 0f);
            var inPiedi = InPiedi.Con(Dato.Bacino, 0f, arrivo.y + PosaCorpo.BacinoInPiedi.y, arrivo.z)
                .Mani(0.29f, arrivo.y + 0.92f, arrivo.z).Piedi(0.11f, arrivo.y + PosaCorpo.Caviglia, arrivo.z);
            var clip = Clip(AnimazioneFigura.SalitaBordo, false,
                appeso, tirata.A(0.25f), appoggio.A(0.45f), ginocchio.A(0.66f), suGamba.A(0.84f), inPiedi.A(1f));
            clip.Strada = tragitto.Punto;
            return clip;
        }

        static ClipPose Scavalco()
        {
            var corsa = InPiedi.Con(Dato.Bacino, 0f, 0.84f, 0f).Con(Dato.BacinoGiro, 10f, 0f, 0f).Con(Dato.Schiena, 8f, 0f, 0f)
                .Con(Dato.ManoS, -0.24f, 1.05f, 0.30f).Con(Dato.DitaS, 0f, 0.2f, 1f).Con(Dato.ManoD, 0.30f, 0.98f, -0.22f)
                .Con(Dato.PiedeD, 0.10f, 0.12f, 0.34f).Con(Dato.PiedeS, -0.10f, 0.20f, -0.42f).Con(Dato.PiedeGiroS, 45f, -5f, 0f);
            var appoggio = corsa.Con(Dato.Bacino, 0.08f, 0.82f, 0f).Con(Dato.BacinoGiro, 26f, 0f, 14f).Con(Dato.Schiena, 14f, -10f, 10f)
                .Con(Dato.ManoS, -0.34f, 0.74f, 0.32f).Con(Dato.DitaS, 0.2f, -0.3f, 1f).Con(Dato.PalmoS, 0f, -1f, -0.3f).Pugno(0f, 0.3f)
                .Con(Dato.ManoD, 0.34f, 1.32f, 0.20f).Con(Dato.PiedeD, 0.24f, 0.46f, 0.22f).Con(Dato.PiedeS, 0.04f, 0.34f, -0.36f);
            var sopra = appoggio.Con(Dato.Bacino, 0.14f, 0.80f, 0.02f).Con(Dato.BacinoGiro, 18f, 0f, 26f).Con(Dato.Schiena, 12f, -6f, 12f)
                .Con(Dato.ManoS, -0.38f, 0.66f, 0.10f).Con(Dato.ManoD, 0.30f, 1.42f, 0.16f)
                .Con(Dato.PiedeD, 0.36f, 0.56f, 0.34f).Con(Dato.PiedeS, 0.24f, 0.50f, 0.10f).Con(Dato.PiedeGiroS, 20f, 0f, 0f);
            var discesa = corsa.Con(Dato.Bacino, 0.03f, 0.86f, 0f).Con(Dato.BacinoGiro, 4f, 0f, 5f)
                .Con(Dato.ManoS, -0.36f, 0.95f, -0.12f).Con(Dato.DitaS, 0f, -0.6f, 0.4f).Con(Dato.ManoD, 0.32f, 1.05f, 0.24f)
                .Con(Dato.PiedeD, 0.12f, 0.14f, 0.32f).Con(Dato.PiedeS, -0.08f, 0.40f, -0.12f);
            var arrivo = corsa.Con(Dato.Bacino, 0f, 0.80f, 0f).Con(Dato.ManoS, -0.30f, 0.98f, -0.20f).Con(Dato.DitaS, 0f, -1f, 0.2f)
                .Con(Dato.ManoD, 0.24f, 1.05f, 0.28f).Con(Dato.DitaD, 0f, 0.2f, 1f)
                .Con(Dato.PiedeD, 0.10f, PosaCorpo.Caviglia, 0.10f).Con(Dato.PiedeS, -0.10f, 0.28f, -0.34f);
            return Clip(AnimazioneFigura.Scavalco, false, corsa, appoggio.A(0.18f), sopra.A(0.34f), discesa.A(0.5f), arrivo.A(0.6f));
        }

        static ClipPose Tuffo()
        {
            var tese = InPiedi.Piedi(0.05f, 0.05f, 0f).GiroPiedi(50f, 3f, 0f).Ginocchia(0f, 0f, 1f).Pugno(0f, 0f)
                .Mani(0.05f, 1.76f, 0.06f).Dita(-0.15f, 1f, 0f).Palmi(-0.3f, 0f, 1f).Gomiti(1f, 0f, 0f).Con(Dato.Testa, 8f, 0f, 0f);
            var caricato = InPiedi.Con(Dato.Bacino, 0f, 0.68f, -0.06f).Con(Dato.BacinoGiro, 22f, 0f, 0f).Con(Dato.Schiena, 18f, 0f, 0f)
                .Mani(0.33f, 1.07f, -0.20f).Dita(0f, -0.5f, -1f).Piedi(0.10f, 0.24f, 0.10f);
            PosaCorpo Giro(float gradi, float tempo) => tese.Con(Dato.BacinoGiro, gradi, 0f, 0f).A(tempo);
            var clip = Clip(AnimazioneFigura.Tuffo, false,
                InPiedi, caricato.A(0.12f), Giro(15f, 0.3f), Giro(80f, 0.6f).Con(Dato.Schiena, 14f, 0f, 0f), Giro(150f, 0.85f), Giro(168f, 1f));
            clip.LegataAlBacino = true;
            return clip;
        }

        static ClipPose Corda()
        {
            PosaCorpo Presa(float destra, float sinistra, float ginocchia) => InPiedi
                .Con(Dato.Bacino, 0f, 0.86f, -0.06f).Con(Dato.BacinoGiro, 4f, 0f, 0f).Con(Dato.Testa, -30f, 0f, 0f)
                .Con(Dato.ManoD, 0.05f, destra, 0.16f).Con(Dato.ManoS, -0.05f, sinistra, 0.16f)
                .Dita(-0.8f, 0.2f, 0.5f).Palmi(-0.5f, 0f, -1f).Gomiti(1f, -0.8f, -0.2f).Pugno(1f, 1f)
                .Con(Dato.PiedeD, 0.05f, 0.10f + ginocchia, 0.10f).Con(Dato.PiedeS, -0.04f, 0.08f + ginocchia, 0.17f)
                .GiroPiedi(30f, -10f, 0f).Ginocchia(0.5f, 0f, 1f);
            return Clip(AnimazioneFigura.Corda, true,
                Presa(1.72f, 1.36f, 0.10f), Presa(1.54f, 1.54f, 0.22f).Con(Dato.ManoS, -0.12f, 1.54f, 0.08f).A(0.25f),
                Presa(1.36f, 1.72f, 0.10f).A(0.5f), Presa(1.54f, 1.54f, 0.22f).Con(Dato.ManoD, 0.12f, 1.54f, 0.08f).A(0.75f),
                Presa(1.72f, 1.36f, 0.10f).A(1f));
        }

        // ---- Combattimento -----------------------------------------------------------------------------------------

        /// <summary>In guardia col pugnale: piede sinistro avanti, lama davanti al fianco destro, sinistra a protezione.</summary>
        static PosaCorpo Guardia => InPiedi
            .Con(Dato.Bacino, 0f, 0.80f, 0f).Con(Dato.BacinoGiro, 6f, 18f, 0f).Con(Dato.Schiena, 8f, 6f, 0f).Con(Dato.Testa, -8f, -22f, 0f)
            .Con(Dato.PiedeS, -0.13f, PosaCorpo.Caviglia, 0.24f).Con(Dato.PiedeD, 0.15f, PosaCorpo.Caviglia, -0.20f)
            .Con(Dato.PiedeGiroS, 0f, -5f, 0f).Con(Dato.PiedeGiroD, 0f, 48f, 0f).Con(Dato.GinocchioD, 0.7f, 0f, 1f)
            .Impugna(V(0.27f, 0.98f, 0.22f), V(-0.15f, 0.55f, 0.85f), Sinistra)
            .Sinistra(V(-0.20f, 1.12f, 0.30f), V(0.2f, 0.9f, 0.4f), V(0.6f, 0f, 0.8f)).Pugno(0.35f, 1f)
            .Con(Dato.GomitoD, 0.6f, -0.6f, -1f).Con(Dato.GomitoS, -0.7f, -1f, -0.2f);

        static ClipPose Parata()
        {
            var su = Guardia.Con(Dato.Bacino, 0f, 0.76f, -0.05f).Con(Dato.Schiena, 2f, -4f, 0f).Con(Dato.Testa, 4f, -14f, 0f)
                .Impugna(V(0.21f, 1.36f, 0.32f), V(-1f, 0.18f, 0.1f), Avanti)
                .Sinistra(V(-0.20f, 1.28f, 0.27f), V(0.35f, 1f, 0.1f), Avanti).Gomiti(0.8f, -1f, 0f);
            var urto = su.Con(Dato.Bacino, 0f, 0.74f, -0.09f).Impugna(V(0.20f, 1.33f, 0.26f), V(-1f, 0.12f, 0.05f), Avanti)
                .Con(Dato.ManoS, -0.20f, 1.26f, 0.22f);
            var clip = Clip(AnimazioneFigura.Parata, false, Guardia, su.A(0.16f), urto.A(0.4f), su.A(0.55f), Guardia.A(0.8f));
            clip.Colpo = 0.5f;
            return clip;
        }

        static ClipPose AttaccoPugnale()
        {
            var carica = Guardia.Con(Dato.Bacino, 0f, 0.78f, -0.08f).Con(Dato.BacinoGiro, 4f, 28f, 0f).Con(Dato.Schiena, 4f, 22f, 0f).Con(Dato.Testa, -4f, -45f, 0f)
                .Impugna(V(0.36f, 1.12f, -0.10f), V(-0.1f, 0.25f, 1f), Sinistra);
            var affondo = Guardia.Con(Dato.Bacino, 0f, 0.74f, 0.16f).Con(Dato.BacinoGiro, 12f, -14f, 0f).Con(Dato.Schiena, 12f, -30f, 0f).Con(Dato.Testa, -20f, 38f, 0f)
                .Con(Dato.PiedeS, -0.13f, PosaCorpo.Caviglia, 0.42f).Con(Dato.PiedeD, 0.15f, 0.11f, -0.22f).Con(Dato.PiedeGiroD, 25f, 30f, 0f)
                .Impugna(V(0.06f, 1.18f, 0.74f), V(-0.05f, 0.35f, 1f), V(-1f, 0.4f, 0f))
                .Sinistra(V(-0.30f, 1.02f, 0.05f), V(0.2f, 0.3f, 1f), V(1f, 0f, 0f));
            var clip = Clip(AnimazioneFigura.AttaccoPugnale, false, Guardia, carica.A(0.22f), affondo.A(0.4f), affondo.A(0.48f), Guardia.A(0.8f));
            clip.Colpo = 0.5f;
            return clip;
        }

        /// <summary>Da dietro: la sinistra tiene la vittima alla spalla, la destra affonda, poi si accompagna il corpo a terra.</summary>
        static ClipPose FurtivoColpo()
        {
            var afferra = Guardia.Con(Dato.Bacino, 0f, 0.82f, 0.05f).Con(Dato.BacinoGiro, 8f, 14f, 0f)
                .Sinistra(V(-0.08f, 1.30f, 0.42f), V(0.7f, 0.4f, 0.6f), V(0.5f, 0f, -0.8f))
                .Impugna(V(0.36f, 1.02f, -0.06f), V(-0.1f, 0.2f, 1f), Sinistra);
            var affonda = afferra.Con(Dato.Bacino, 0f, 0.80f, 0.14f).Con(Dato.BacinoGiro, 10f, -6f, 0f).Con(Dato.Schiena, 8f, -16f, 0f).Con(Dato.Testa, -6f, 16f, 0f)
                .Impugna(V(0.14f, 1.08f, 0.52f), V(-0.1f, 0.3f, 1f), V(-1f, 0.2f, 0f));
            var accompagna = affonda.Con(Dato.Bacino, 0f, 0.56f, 0.10f).Con(Dato.BacinoGiro, 30f, 0f, 0f).Con(Dato.Schiena, 26f, -6f, 0f).Con(Dato.Testa, -14f, 0f, 0f)
                .Sinistra(V(-0.12f, 0.62f, 0.62f), V(0.4f, -0.6f, 0.8f), V(0.4f, -0.8f, -0.3f))
                .Impugna(V(0.24f, 0.60f, 0.48f), V(-0.1f, -0.2f, 1f), Sinistra).Con(Dato.PiedeGiroD, 35f, 30f, 0f).Con(Dato.PiedeD, 0.15f, 0.14f, -0.20f);
            var clip = Clip(AnimazioneFigura.FurtivoColpo, false,
                Guardia, afferra.A(0.22f), affonda.A(0.44f), affonda.A(0.56f), accompagna.A(0.88f), Guardia.A(1.1f));
            clip.Colpo = 0.4f;
            return clip;
        }

        static ClipPose Sbilanciata()
        {
            var aperta = InPiedi.Con(Dato.Bacino, 0.05f, 0.80f, -0.16f).Con(Dato.BacinoGiro, -14f, 24f, 6f).Con(Dato.Schiena, -16f, 16f, 6f).Con(Dato.Testa, 10f, -22f, 0f)
                .Impugna(V(0.38f, 1.14f, -0.22f), V(0.5f, 0.8f, -0.2f), V(0f, 0.2f, 1f)).Con(Dato.ManoS, -0.42f, 1.18f, 0.20f).Con(Dato.DitaS, -0.5f, 0.4f, 0.8f)
                .Con(Dato.PiedeS, -0.14f, 0.13f, 0.20f).Con(Dato.PiedeGiroS, -15f, -5f, 0f).Con(Dato.PiedeD, 0.16f, PosaCorpo.Caviglia, -0.36f).Con(Dato.PiedeGiroD, 0f, 40f, 0f).Pugno(0f, 1f);
            var china = InPiedi.Con(Dato.Bacino, 0.02f, 0.76f, -0.14f).Con(Dato.BacinoGiro, 18f, 8f, 0f).Con(Dato.Schiena, 22f, 6f, -4f).Con(Dato.Testa, 6f, 0f, 0f)
                .Impugna(V(0.38f, 0.90f, 0.12f), V(0.1f, -0.5f, 1f), Sinistra).Con(Dato.ManoS, -0.34f, 0.92f, 0.22f)
                .Con(Dato.PiedeS, -0.15f, PosaCorpo.Caviglia, 0.10f).Con(Dato.PiedeD, 0.16f, PosaCorpo.Caviglia, -0.32f).Con(Dato.PiedeGiroD, 0f, 35f, 0f).Pugno(0.2f, 1f);
            var oscilla = china.Con(Dato.Bacino, -0.04f, 0.79f, -0.10f).Con(Dato.BacinoGiro, 10f, 4f, 4f).Con(Dato.Schiena, 14f, 2f, 5f)
                .Impugna(V(0.34f, 0.92f, 0.12f), V(0.1f, -0.3f, 1f), Sinistra);
            return Clip(AnimazioneFigura.Sbilanciata, false, Guardia, aperta.A(0.2f), china.A(0.55f), oscilla.A(0.85f), Guardia.A(1.2f));
        }

        // ---- Gesti -------------------------------------------------------------------------------------------------

        static ClipPose Tosse()
        {
            PosaCorpo China(float busto, float testa) => InPiedi
                .Con(Dato.Bacino, 0f, 0.82f, -0.08f).Con(Dato.BacinoGiro, 10f, 0f, 0f).Con(Dato.Schiena, busto, 0f, 0f).Con(Dato.Testa, testa, 0f, 0f)
                .Piedi(0.16f, PosaCorpo.Caviglia, 0f)
                // Avambraccio sinistro di traverso sugli occhi, pugno destro alla bocca.
                .Sinistra(V(0.10f, 1.40f - busto * 0.004f, 0.32f + busto * 0.004f), V(1f, 0.15f, 0f), V(0f, 0.2f, -1f)).Con(Dato.GomitoS, -1f, 0.1f, 0.5f)
                .Destra(V(0.12f, 1.20f - busto * 0.004f, 0.30f + busto * 0.004f), V(-0.8f, 0.6f, -0.1f), V(-0.3f, 0f, -1f)).Con(Dato.GomitoD, 0.6f, -1f, 0f).Pugno(0.3f, 1f);
            return Clip(AnimazioneFigura.Tosse, true, China(14f, 10f), China(26f, 18f).A(0.14f), China(17f, 11f).A(0.34f),
                China(27f, 18f).A(0.48f), China(19f, 12f).A(0.7f), China(12f, 6f).A(1.2f), China(14f, 10f).A(1.6f));
        }

        /// <summary>Un ginocchio giù, la destra raccoglie due volte da terra, poi ci si rialza.</summary>
        static ClipPose Chinarsi()
        {
            var giu = InPiedi.Con(Dato.Bacino, 0f, 0.38f, -0.02f).Con(Dato.BacinoGiro, 34f, 0f, 0f).Con(Dato.Schiena, 42f, -8f, 0f).Con(Dato.Testa, 12f, 0f, 0f)
                .Con(Dato.PiedeS, -0.13f, PosaCorpo.Caviglia, 0.20f).Con(Dato.PiedeD, 0.12f, 0.14f, -0.26f).Con(Dato.PiedeGiroD, 45f, 8f, 0f)
                .Destra(V(0.22f, 0.22f, 0.40f), V(0f, -0.8f, 0.6f), V(-0.4f, -0.4f, -0.8f)).Con(Dato.GomitoD, 1f, 0.2f, -0.6f)
                .Sinistra(V(-0.17f, 0.50f, 0.20f), V(0.3f, -0.4f, 0.8f), V(0f, -1f, 0f)).Pugno(0.2f, 0f);
            var alza = giu.Destra(V(0.20f, 0.28f, 0.36f), V(-0.4f, -0.2f, 0.9f), V(-0.3f, 0.9f, 0f)).Con(Dato.Schiena, 38f, -4f, 0f).Pugno(0.2f, 0.9f);
            var altra = giu.Destra(V(0.12f, 0.22f, 0.41f), V(0f, -0.8f, 0.6f), V(-0.4f, -0.4f, -0.8f));
            return Clip(AnimazioneFigura.Chinarsi, false, InPiedi, giu.A(0.45f), alza.A(0.7f), altra.A(0.95f), alza.A(1.15f), InPiedi.A(1.6f));
        }

        static ClipPose Parla()
        {
            var fermo = InPiedi.Con(Dato.Bacino, 0.04f, 0.87f, 0f).Con(Dato.BacinoGiro, 0f, 4f, 2f).Con(Dato.PiedeS, -0.14f, PosaCorpo.Caviglia, 0.08f)
                .Destra(V(0.24f, 1.02f, 0.24f), V(-0.2f, 0.2f, 1f), V(-0.7f, 0.6f, 0f)).Con(Dato.GomitoD, 0.5f, -0.6f, -1f).Pugno(0.3f, 0.2f);
            var apre = fermo.Con(Dato.Schiena, 2f, 3f, 0f).Con(Dato.Testa, 3f, 2f, 0f).Destra(V(0.32f, 1.05f, 0.25f), V(0.3f, 0.2f, 1f), V(-0.3f, 1f, 0f));
            var insiste = fermo.Con(Dato.Schiena, 4f, -2f, 0f).Con(Dato.Testa, -4f, -3f, 0f).Destra(V(0.18f, 1.14f, 0.30f), V(-0.4f, 0.5f, 1f), V(-0.9f, 0f, -0.3f));
            var scende = fermo.Con(Dato.Testa, 2f, 4f, 0f).Destra(V(0.26f, 1.00f, 0.20f), V(0f, 0f, 1f), V(-0.8f, 0.5f, 0f));
            return Clip(AnimazioneFigura.Parla, true, fermo, apre.A(0.6f), insiste.A(1.2f), apre.A(1.7f), scende.A(2.4f), fermo.A(3.2f));
        }

        static ClipPose Racconta()
        {
            var fermo = InPiedi.Con(Dato.PiedeS, -0.15f, PosaCorpo.Caviglia, 0.06f).Con(Dato.PiedeD, 0.15f, PosaCorpo.Caviglia, 0f)
                .Sinistra(V(-0.24f, 0.96f, 0.02f), V(0.8f, -0.4f, 0.3f), V(0.9f, 0f, -0.3f)).Con(Dato.GomitoS, -1f, 0f, -0.3f).Pugno(0.4f, 0.1f);
            var indica = fermo.Con(Dato.BacinoGiro, 0f, 12f, 0f).Con(Dato.Schiena, -3f, 16f, -4f).Con(Dato.Testa, -8f, 14f, 0f)
                .Destra(V(0.46f, 1.54f, 0.13f), V(0.6f, 0.8f, 0.1f), V(-0.3f, 0.1f, 1f)).Con(Dato.GomitoD, 0.3f, -1f, -0.3f);
            var insiste = indica.Destra(V(0.44f, 1.46f, 0.20f), V(0.6f, 0.7f, 0.3f), V(-0.3f, 0f, 1f));
            var pubblico = fermo.Con(Dato.Schiena, 5f, -6f, 0f).Con(Dato.Testa, 4f, -8f, 0f)
                .Destra(V(0.38f, 1.12f, 0.33f), V(0.4f, 0.1f, 1f), V(-0.1f, 1f, 0f)).Con(Dato.GomitoD, 0.5f, -1f, -0.4f);
            var altroLato = pubblico.Con(Dato.Schiena, 5f, 10f, 0f).Con(Dato.Testa, 2f, 14f, 0f).Destra(V(0.46f, 1.16f, 0.18f), V(0.8f, 0.2f, 0.6f), V(0f, 1f, 0f));
            return Clip(AnimazioneFigura.Racconta, true,
                indica, insiste.A(0.4f), indica.A(0.8f), pubblico.A(1.7f), altroLato.A(2.6f), pubblico.A(3.3f), indica.A(4.2f));
        }
    }
}
