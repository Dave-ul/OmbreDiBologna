using System;
using System.Collections.Generic;
using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static OmbreDiBologna.Editor.BlocchiPalestra;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Mette in scena il Guasto attorno al palazzo Bentivoglio della missione 2: la folla e Ercole Marescotti in Strada
    /// San Donato, il cortile con la cappella e lo studio, i demolitori, la serva da liberare, i crolli a tempo, la salita
    /// sui pioli e la fuga sui tetti fino a Nerina. Le guardie di Ferracane inseguono durante il Fuggi.
    /// </summary>
    public static partial class MissioneGuasto
    {
        const string CartellaNavMesh = AssetGenerati.Radice + "/NavMesh";
        const string PercorsoNavMesh = CartellaNavMesh + "/Bologna1506_Guasto.asset";
        const string CartellaDialoghi = "Assets/OmbreDiBologna/Dati/Dialoghi";
        const string NomeRadice = "Missione: Il Guasto";
        const int SemeFolla = 5507;
        const int IndiceSalva = 3;
        const int IndiceFuggi = 4;
        const float SpessoreAreaNavMesh = 1f;
        const float DistanzaRicercaNavMesh = 5f;
        const float LarghezzaCammino = PianoMissioneGuasto.LarghezzaCammino;
        const float RaggioAgente = 0.3f;
        const float AltezzaAgente = 1.7f;
        const float RaggioParlaNerina = 3f;
        const float SpessoreMuro = 0.6f;
        const float AltezzaMuroCortile = 3f;
        const float AltezzaStudio = 3.5f;
        const float AltezzaCappella = 5f;
        const float LatoCappella = 6f;
        const float ProfonditaCappella = 5f;
        const float LarghezzaPorta = 2f;
        const float AltezzaAltare = 1f;
        const float AltezzaReliquiario = 0.35f;
        const float LarghezzaForziere = 1.2f;
        const float AltezzaForziere = 0.8f;
        const float ProfonditaForziere = 0.7f;
        const float RaggioViaServa = 1f;
        const float SpessoreMuroAlto = 1.6f;
        const float LarghezzaMuroAlto = 9f;
        const float SpessoreCammino = 0.3f;
        const float LatoTettoNerina = 12f;
        const float AltezzaRialzoMarescotti = 0.7f;
        const float LarghezzaRialzo = 3f;
        const float ProfonditaRialzo = 2f;
        const float AltezzaVascaFuoco = 0.6f;
        const int NumeroFolla = 224;
        const int NumeroDemolitori = 4;
        const int NumeroUominiFerracane = 3;

        public static string Costruisci(Transform radice, PostiMissioneGuasto posti, ImprontaLuogo palazzo, float altezzaPalazzo,
            Missione missione, ControlloreLucio lucio, HudLucio hud, NotorietaLucio notorieta, ConfigMissioni config,
            ConfigNotorieta configNotorieta, ConfigAttrezzi attrezzi, ConfigGuardie guardie, ConfigCombattimento combattimento,
            ConfigAtmosfera atmosfera, ConfigFolla folla, ConfigGuasto guasto, MaterialiCitta materiali, int livelloGuardie,
            int livelloFolla, LayerMask ostacoli, ArchivioMeshUnite archivio, out Transform radiceMissione)
        {
            if (posti == null) throw new ArgumentNullException(nameof(posti));
            if (missione == null) throw new ArgumentNullException(nameof(missione));
            if (guasto == null) throw new ArgumentNullException(nameof(guasto));
            if (atmosfera == null) throw new ArgumentNullException(nameof(atmosfera));
            var errori = missione.Valida();
            if (errori.Count > 0) throw new InvalidOperationException("Missione 5: " + string.Join(" ", errori));

            var materialiFigure = new FigureMissione.Materiali();
            var materialiPopolani = new CostruttorePopolano.Materiali();
            radiceMissione = Gruppo(NomeRadice, radice);

            var caccia = new GameObject("Caccia comune");
            caccia.transform.SetParent(radiceMissione, false);
            caccia.AddComponent<GestoreCaccia>().Imposta(configNotorieta, notorieta);
            // In Bologna le guardie combattono davvero: senza i turni restano a DistanzaAttesa e non attaccano mai.
            Gruppo("Combattimento", radiceMissione).gameObject.AddComponent<GestoreCombattimento>()
                .Imposta(combattimento);
            var gestore = radiceMissione.gameObject.AddComponent<GestoreMissione>();
            gestore.Imposta(missione, config, lucio, notorieta, caccia.GetComponent<GestoreCaccia>(), hud);
            gestore.UsaConfigAttrezzi(attrezzi);
            CostruttoreMissioni.PreparaConto(gestore);
            if (lucio != null && !lucio.TryGetComponent<InterazioniLucio>(out var interazioni))
            {
                interazioni = lucio.gameObject.AddComponent<InterazioniLucio>();
                interazioni.Imposta(lucio.GetComponent<ComandiGiocatore>());
            }
            var regista = CreaRegista(radiceMissione, lucio, hud);
            gestore.ImpostaRegista(regista);

            var avanti = Verso(palazzo.Avanti);
            var destra = Verso(palazzo.Destra);
            CreaCortile(radiceMissione, posti, palazzo, materiali, destra, avanti);
            var cappella = CreaCappella(radiceMissione, posti, materiali, destra, avanti);
            var studio = CreaStudio(radiceMissione, posti, materiali, destra, avanti);
            CreaTovaglia(cappella, posti, materiali, destra, avanti);
            CreaReliquiario(cappella, posti, gestore, missione, materiali);
            CreaForziere(studio, posti, gestore, missione, materiali);
            CreaServa(radiceMissione, posti, missione, gestore, materialiFigure, livelloFolla, materiali, destra, avanti);
            CreaFolla(radiceMissione, posti, folla, materialiPopolani, livelloFolla, archivio, destra, avanti);
            CreaMarescotti(radiceMissione, posti, missione, materialiFigure, livelloFolla, materiali, destra, avanti);
            CreaDemolitori(radiceMissione, posti, materialiPopolani, livelloFolla, destra, avanti);
            var ferracane = CreaFerracane(radiceMissione, posti, config, materialiFigure, livelloFolla, ostacoli, gestore);
            var cammino = CreaCammino(radiceMissione, posti, materiali, destra, avanti);
            CreaNerina(radiceMissione, posti, missione, materialiFigure, livelloFolla, gestore, regista);
            var salita = CreaSalita(radiceMissione, posti, palazzo, altezzaPalazzo, materiali, avanti, destra);
            CreaTettoNerina(radiceMissione, posti, materiali);
            CreaCrolli(radiceMissione, posti, altezzaPalazzo, guasto, materiali, atmosfera, avanti, destra, cappella, salita);
            CreaFuocoELanterne(radiceMissione, posti, palazzo, altezzaPalazzo, atmosfera, materiali, destra, avanti);
            CreaLuoghi(radiceMissione, posti, missione);
            var ordine = CreaUominiDiFerracane(radiceMissione, posti, guardie, combattimento, attrezzi, lucio, ostacoli,
                livelloGuardie, materiali, destra, avanti, altezzaPalazzo);
            var (vertici, agenti) = CreaNavMesh(radiceMissione, posti, altezzaPalazzo);

            return $"missione 5: folla ({posti.Folla.x:0.#}, {posti.Folla.z:0.#}), cortile ({posti.Cortile.x:0.#}, " +
                   $"{posti.Cortile.z:0.#}), cappella ({posti.Cappella.x:0.#}, {posti.Cappella.z:0.#}), uscita tetti " +
                   $"({posti.UscitaTetti.x:0.#}, {posti.UscitaTetti.y:0.#}, {posti.UscitaTetti.z:0.#}), Nerina " +
                   $"({posti.Nerina.x:0.#}, {posti.Nerina.y:0.#}, {posti.Nerina.z:0.#}), {NumeroFolla} figure di folla, " +
                   $"{NumeroDemolitori} demolitori, {ordine} uomini di Ferracane, cammino di Ferracane {cammino} tappe, " +
                   $"NavMesh {vertici} vertici, {agenti} agenti dentro il reticolo";
        }

        static void CreaCortile(Transform genitore, PostiMissioneGuasto posti, ImprontaLuogo palazzo, MaterialiCitta materiali,
            Vector3 destra, Vector3 avanti)
        {
            var gruppo = Gruppo("Cortile in rovina", genitore);
            var centro = posti.Cortile;
            var mezzo = PianoMissioneFuga.LatoCortile * 0.5f;
            Muro(gruppo, "Muro nord", centro - avanti * mezzo, destra, PianoMissioneFuga.LatoCortile, SpessoreMuro,
                AltezzaMuroCortile, materiali.Pietra);
            foreach (var lato in new[] { -1f, 1f })
                Muro(gruppo, "Muro laterale", centro + destra * (lato * mezzo), avanti,
                    PianoMissioneFuga.LatoCortile, SpessoreMuro, AltezzaMuroCortile, materiali.Pietra);
            var tratto = (PianoMissioneFuga.LatoCortile - LarghezzaPorta * 2f) * 0.5f;
            foreach (var lato in new[] { -1f, 1f })
                Muro(gruppo, "Muro verso la strada",
                    centro + avanti * mezzo + destra * (lato * (tratto * 0.5f + LarghezzaPorta * 0.5f)),
                    destra, tratto, SpessoreMuro, AltezzaMuroCortile, materiali.Pietra);
            Pavimento(gruppo, "Lastrico del cortile", centro, destra, avanti, PianoMissioneFuga.LatoCortile,
                PianoMissioneFuga.LatoCortile, 0.02f, materiali.Lastricato);
        }

        /// <summary>La cappella a sinistra del cortile, aperta verso il centro: altare e reliquiario sul fondo.</summary>
        static Transform CreaCappella(Transform genitore, PostiMissioneGuasto posti, MaterialiCitta materiali, Vector3 destra,
            Vector3 avanti)
        {
            var cappella = Gruppo("Cappella", genitore);
            var c = posti.Cappella;
            var semilargo = LatoCappella * 0.5f;
            var semiprofondo = ProfonditaCappella * 0.5f;
            Muro(cappella, "Fondo", c - destra * semilargo, avanti, ProfonditaCappella, SpessoreMuro, AltezzaCappella,
                materiali.Pietra);
            foreach (var lato in new[] { -1f, 1f })
                Muro(cappella, "Fianco", c + avanti * (lato * semiprofondo), destra, LatoCappella, SpessoreMuro,
                    AltezzaCappella, materiali.Pietra);
            foreach (var lato in new[] { -1f, 1f })
            {
                var spalla = (ProfonditaCappella - LarghezzaPorta) * 0.5f;
                Muro(cappella, "Facciata con la porta",
                    c + destra * semilargo + avanti * (lato * (spalla * 0.5f + LarghezzaPorta * 0.5f)), avanti, spalla,
                    SpessoreMuro, AltezzaCappella, materiali.Pietra);
            }
            Pavimento(cappella, "Pavimento della cappella", c, destra, avanti, LatoCappella, ProfonditaCappella, 0.03f,
                materiali.Lastricato);
            Scatola(cappella, "Tetto della cappella", c + Vector3.up * AltezzaCappella,
                new Vector3(LatoCappella, 0.3f, ProfonditaCappella), materiali.Coppi, destra, avanti);
            Scatola(cappella, "Altare", c + Vector3.up * (AltezzaAltare * 0.5f),
                new Vector3(2.2f, AltezzaAltare, 0.8f), materiali.Pietra, destra, avanti);
            CreaCandela(cappella, c + Vector3.up * (AltezzaAltare + 0.25f) + destra * 0.7f, materiali);
            CreaCandela(cappella, c + Vector3.up * (AltezzaAltare + 0.25f) - destra * 0.7f, materiali);
            return cappella;
        }

        /// <summary>Lo studio della missione 2, con il forziere delle carte.</summary>
        static Transform CreaStudio(Transform genitore, PostiMissioneGuasto posti, MaterialiCitta materiali, Vector3 destra,
            Vector3 avanti)
        {
            var studio = Gruppo("Studiolo delle carte", genitore);
            var s = posti.Studio;
            var semilargo = PianoMissioneFuga.LarghezzaStudio * 0.5f;
            var semiprofondo = PianoMissioneFuga.ProfonditaStudio * 0.5f;
            Muro(studio, "Muro di fondo", s - avanti * semiprofondo, destra, PianoMissioneFuga.LarghezzaStudio,
                SpessoreMuro, AltezzaStudio, materiali.Pietra);
            foreach (var lato in new[] { -1f, 1f })
                Muro(studio, "Fianco", s + destra * (lato * semilargo), avanti, PianoMissioneFuga.ProfonditaStudio,
                    SpessoreMuro, AltezzaStudio, materiali.Pietra);
            var spalla = (PianoMissioneFuga.LarghezzaStudio - LarghezzaPorta) * 0.5f;
            foreach (var lato in new[] { -1f, 1f })
                Muro(studio, "Facciata con la porta",
                    s + avanti * semiprofondo + destra * (lato * (spalla * 0.5f + LarghezzaPorta * 0.5f)), destra, spalla,
                    SpessoreMuro, AltezzaStudio, materiali.Pietra);
            Pavimento(studio, "Pavimento dello studio", s, destra, avanti, PianoMissioneFuga.LarghezzaStudio,
                PianoMissioneFuga.ProfonditaStudio, 0.03f, materiali.Legno);
            Scatola(studio, "Tetto dello studio", s + Vector3.up * AltezzaStudio,
                new Vector3(PianoMissioneFuga.LarghezzaStudio, 0.3f, PianoMissioneFuga.ProfonditaStudio), materiali.Coppi,
                destra, avanti);
            return studio;
        }

        static void CreaForziere(Transform studio, PostiMissioneGuasto posti, GestoreMissione gestore, Missione missione,
            MaterialiCitta materiali)
        {
            var facoltativo = Facoltativo(missione, "carte");
            if (facoltativo == null) return;
            var forziere = Scatola(studio, "Forziere delle carte",
                posti.Studio + Vector3.up * (AltezzaForziere * 0.5f) - Vector3.forward * 1.6f,
                new Vector3(LarghezzaForziere, AltezzaForziere, ProfonditaForziere), materiali.Legno);
            var interazione = forziere.gameObject.AddComponent<InterazioneFacoltativo>();
            interazione.Imposta(facoltativo, gestore, forziere.gameObject);
        }

        /// <summary>La serva in mezzo al cortile: liberata con E, corre al varco sulla strada e sparisce.</summary>
        static void CreaServa(Transform genitore, PostiMissioneGuasto posti, Missione missione, GestoreMissione gestore,
            FigureMissione.Materiali materialiFigure, int livello, MaterialiCitta materiali, Vector3 destra, Vector3 avanti)
        {
            var facoltativo = Facoltativo(missione, "serva");
            if (facoltativo == null) return;
            var go = new GameObject("Serva del palazzo");
            go.transform.SetParent(genitore, false);
            go.transform.position = posti.Serva;
            go.transform.rotation = Quaternion.Euler(0f, Imbardata(posti.Serva, posti.Cortile), 0f);
            FigureMissione.Nerina(go.transform, materialiFigure);
            var agente = go.AddComponent<NavMeshAgent>();
            agente.radius = RaggioAgente;
            agente.height = AltezzaAgente;
            agente.speed = 3.4f;
            agente.updateRotation = false;
            agente.autoBraking = true;
            agente.enabled = false;
            var uscita = new GameObject("Uscita della serva");
            uscita.transform.SetParent(genitore, false);
            uscita.transform.position = posti.Cortile + avanti * (PianoMissioneFuga.LatoCortile * 0.5f + 5f) +
                                        destra * RaggioViaServa;
            var interazione = go.AddComponent<InterazioneFacoltativo>();
            interazione.Imposta(facoltativo, gestore, null, uscita.transform);
            LivelliFisici.ImpostaRicorsivo(go, livello);
        }

        /// <summary>Ercole Marescotti sul rialzo, davanti alla folla: il luogo dell'Ascolta.</summary>
        static void CreaMarescotti(Transform genitore, PostiMissioneGuasto posti, Missione missione,
            FigureMissione.Materiali materiali, int livello, MaterialiCitta materialiCitta, Vector3 destra, Vector3 avanti)
        {
            var gruppo = Gruppo("Ercole Marescotti", genitore);
            var rialzo = Scatola(gruppo, "Rialzo", posti.Marescotti + Vector3.up * (AltezzaRialzoMarescotti * 0.5f),
                new Vector3(LarghezzaRialzo, AltezzaRialzoMarescotti, ProfonditaRialzo), materialiCitta.Legno, destra, avanti);
            var figura = new GameObject("Figura");
            figura.transform.SetParent(gruppo, false);
            figura.transform.position = rialzo.position + Vector3.up * (AltezzaRialzoMarescotti * 0.5f);
            figura.transform.rotation = Quaternion.Euler(0f, Imbardata(posti.Marescotti, posti.Folla), 0f);
            FigureMissione.Gentiluomo(figura.transform, materiali);
            var luogo = new GameObject("Luogo di Marescotti");
            luogo.transform.SetParent(gruppo, false);
            luogo.transform.position = rialzo.position + Vector3.up * AltezzaRialzoMarescotti;
            luogo.AddComponent<LuogoMissione>().Imposta(MissioniDelGioco.Marescotti,
                Raggio(missione, MissioniDelGioco.Marescotti));
            LivelliFisici.ImpostaRicorsivo(gruppo.gameObject, livello);
        }

        /// <summary>I demolitori con i picconi sulle macerie del cortile: figure ferme, senza agente.</summary>
        static void CreaDemolitori(Transform genitore, PostiMissioneGuasto posti, CostruttorePopolano.Materiali materiali,
            int livello, Vector3 destra, Vector3 avanti)
        {
            var gruppo = Gruppo("Demolitori", genitore);
            var caso = new System.Random(SemeFolla + 1);
            for (var i = 0; i < NumeroDemolitori; i++)
            {
                var lato = i % 2 == 0 ? -1f : 1f;
                var piedi = posti.Cortile - avanti * 8f + destra * (lato * 6f) + avanti * (i / 2 * 2f);
                var go = new GameObject($"Demolitore {i}");
                go.transform.SetParent(gruppo, false);
                go.transform.SetPositionAndRotation(piedi, Quaternion.Euler(0f, Imbardata(piedi, posti.Cortile), 0f));
                CostruttorePopolano.CreaFigura(go.transform, Aspetto(caso), materiali);
                Piccone(go.transform, lato);
                LivelliFisici.ImpostaRicorsivo(go, livello);
            }
        }

        static void Piccone(Transform figura, float lato)
        {
            var manico = Scatola(figura, "Manico del piccone", Vector3.up * 1.1f + Vector3.right * (lato * 0.35f),
                new Vector3(0.06f, 0.9f, 0.06f), MaterialiPalestra.TintaUnita("Missione_Legno", MaterialiPalestra.Legno));
            manico.localRotation = Quaternion.Euler(0f, 0f, lato * 35f);
            var testa = Scatola(figura, "Testa del piccone", Vector3.up * 1.45f + Vector3.right * (lato * 0.55f),
                new Vector3(0.5f, 0.12f, 0.12f), MaterialiPalestra.TintaUnita("Arma_Ferro", MaterialiPalestra.Ferro));
            testa.localRotation = Quaternion.Euler(0f, 0f, lato * 35f);
        }

        /// <summary>Ferracane se ne va col carro quando comincia il Fuggi; prima aspetta in cortile.</summary>
        static PersonaggioMissione CreaFerracane(Transform genitore, PostiMissioneGuasto posti, ConfigMissioni config,
            FigureMissione.Materiali materiali, int livello, LayerMask ostacoli, GestoreMissione gestore)
        {
            var go = new GameObject("Giovanni Ferracane");
            go.transform.SetParent(genitore, false);
            var prima = posti.CamminoFerracane.Length > 0 ? posti.CamminoFerracane[0].Posizione : posti.Ferracane;
            go.transform.position = prima;
            FigureMissione.Gentiluomo(go.transform, materiali);
            Carro(go.transform);
            var tappe = posti.CamminoFerracane.Select(t =>
            {
                var tappa = new GameObject("Tappa di Ferracane");
                tappa.transform.SetParent(genitore, false);
                tappa.transform.position = t.Posizione;
                return tappa.transform;
            }).ToArray();
            var agente = go.AddComponent<NavMeshAgent>();
            agente.radius = RaggioAgente;
            agente.height = AltezzaAgente;
            agente.speed = 3.2f;
            agente.updateRotation = false;
            agente.autoBraking = true;
            agente.enabled = false;
            var personaggio = go.AddComponent<PersonaggioMissione>();
            personaggio.Imposta("giovanni-ferracane", config, tappe);
            personaggio.ImpostaOstacoli(ostacoli);
            personaggio.AspettaIlSegui(gestore, IndiceFuggi);
            LivelliFisici.ImpostaRicorsivo(go, livello);
            return personaggio;
        }

        /// <summary>Il carro dietro Ferracane: due ruote e il pianale, senza collider.</summary>
        static void Carro(Transform figura)
        {
            var legno = MaterialiPalestra.TintaUnita("Missione_Legno", MaterialiPalestra.Legno);
            var carro = Gruppo("Carro", figura);
            carro.localPosition = new Vector3(0f, 0f, -1.4f);
            Decoro("Pianale", carro, Vector3.up * 0.65f, new Vector3(1.4f, 0.15f, 2.2f), legno);
            foreach (var lato in new[] { -1f, 1f })
            {
                var ruota = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ruota.name = "Ruota del carro";
                UnityEngine.Object.DestroyImmediate(ruota.GetComponent<Collider>());
                ruota.GetComponent<MeshRenderer>().sharedMaterial = legno;
                ruota.transform.SetParent(carro, false);
                ruota.transform.localPosition = new Vector3(lato * 0.75f, 0.45f, 0f);
                ruota.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                ruota.transform.localScale = new Vector3(0.9f, 0.08f, 0.9f);
            }
        }

        static int CreaCammino(Transform genitore, PostiMissioneGuasto posti, MaterialiCitta materiali, Vector3 destra,
            Vector3 avanti)
        {
            var gruppo = Gruppo("Cammino di Ferracane", genitore);
            for (var i = 0; i < posti.CamminoFerracane.Length - 1; i++)
            {
                var a = posti.CamminoFerracane[i].Posizione;
                var b = posti.CamminoFerracane[i + 1].Posizione;
                var centro = (a + b) * 0.5f;
                var lungo = b - a;
                lungo.y = 0f;
                var lunghezza = lungo.magnitude;
                if (lunghezza < 0.1f) continue;
                Pavimento(gruppo, $"Passaggio {i}", centro, lungo.normalized,
                    Vector3.Cross(Vector3.up, lungo.normalized), 1.6f, lunghezza, 0.015f, materiali.Lastricato);
            }
            return posti.CamminoFerracane.Length;
        }

        static void CreaNerina(Transform genitore, PostiMissioneGuasto posti, Missione missione,
            FigureMissione.Materiali materiali, int livello, GestoreMissione gestore, RegistaDialoghi regista)
        {
            var go = new GameObject("Nerina sul tetto");
            go.transform.SetParent(genitore, false);
            go.transform.position = posti.Nerina;
            go.transform.rotation = Quaternion.Euler(0f, Imbardata(posti.Nerina, posti.PuntoFuga), 0f);
            FigureMissione.Nerina(go.transform, materiali);
            go.AddComponent<LuogoMissione>().Imposta(MissioniDelGioco.Nerina, RaggioParlaNerina);
            var parla = go.AddComponent<ParlaCon>();
            parla.Imposta(MissioniDelGioco.Nerina, MissioniDelGioco.DialogoNerinaGuasto, RaggioParlaNerina, gestore, regista);
            LivelliFisici.ImpostaRicorsivo(go, livello);
        }

        /// <summary>Il muro alto davanti al palazzo con i pioli e il cammino dei tetti fino all'uscita.</summary>
        static Transform CreaSalita(Transform genitore, PostiMissioneGuasto posti, ImprontaLuogo palazzo, float altezzaPalazzo,
            MaterialiCitta materiali, Vector3 avanti, Vector3 destra)
        {
            var gruppo = Gruppo("Salita sui tetti", genitore);
            var faccia = new Vector3(palazzo.Facciata.x, 0f, palazzo.Facciata.y) + avanti * 0.8f;
            var muro = Scatola(gruppo, "Ala in rovina", faccia + Vector3.up * (altezzaPalazzo * 0.5f),
                new Vector3(LarghezzaMuroAlto, altezzaPalazzo, SpessoreMuroAlto), materiali.Pietra, destra, avanti);
            var pioli = Gruppo("Pioli dell'ala", gruppo);
            Pioli(pioli, faccia + avanti * (SpessoreMuroAlto * 0.5f), avanti, altezzaPalazzo,
                MaterialiPalestra.TintaUnita("Missione_Legno", MaterialiPalestra.Legno));
            // Il cammino sui tetti va dall'ala fino all'uscita in fondo al palazzo.
            var uscita = posti.UscitaTetti;
            var centro = (faccia + uscita) * 0.5f;
            centro.y = altezzaPalazzo + 0.02f;
            var verso = uscita - faccia;
            verso.y = 0f;
            var lunghezza = Mathf.Max(verso.magnitude, LarghezzaCammino);
            Scatola(gruppo, "Cammino dei tetti", centro,
                new Vector3(LarghezzaCammino, SpessoreCammino, lunghezza), materiali.Coppi, destra, avanti);
            // Un parapetto basso sul lato della strada, per leggere il bordo.
            Scatola(gruppo, "Parapetto del cammino", centro - destra * (LarghezzaCammino * 0.5f) +
                    Vector3.up * 0.5f, new Vector3(0.3f, 0.8f, lunghezza), materiali.Pietra, destra, avanti);
            var basePioli = new GameObject("Base dei pioli");
            basePioli.transform.SetParent(gruppo, false);
            basePioli.transform.position = faccia + avanti * (SpessoreMuroAlto * 0.5f + 1f);
            return muro;
        }

        static void CreaTettoNerina(Transform genitore, PostiMissioneGuasto posti, MaterialiCitta materiali)
        {
            var gruppo = Gruppo("Tetto di Nerina", genitore);
            var centro = posti.Nerina - Vector3.up * (0.15f);
            Scatola(gruppo, "Lastrico del tetto", centro,
                new Vector3(LatoTettoNerina, 0.3f, LatoTettoNerina), materiali.Coppi);
        }

        /// <summary>I quattro tratti che crollano, ognuno col figlio "Intatto", il figlio "Macerie" e la sua polvere.</summary>
        static void CreaCrolli(Transform genitore, PostiMissioneGuasto posti, float altezzaPalazzo, ConfigGuasto guasto,
            MaterialiCitta materiali, ConfigAtmosfera atmosfera, Vector3 avanti, Vector3 destra, Transform cappella,
            Transform salita)
        {
            var gruppo = Gruppo("Crolli del palazzo", genitore);
            var tratti = new TrattoCrolloScena[4];
            var crolli = CrolliPalazzo.DelPalazzo(posti, altezzaPalazzo, guasto);
            for (var i = 0; i < crolli.Tratti.Count; i++)
            {
                var tratto = crolli.Tratti[i];
                var radice = Gruppo($"Tratto {tratto.Nome}", gruppo);
                var intatto = Gruppo("Intatto", radice);
                var macerie = Gruppo("Macerie", radice);
                PosaTratto(tratto, intatto, macerie, materiali, destra, avanti, cappella, salita);
                tratti[i] = new TrattoCrolloScena
                {
                    Nome = tratto.Nome, Istante = tratto.Istante, Preavviso = tratto.Preavviso,
                    Centro = tratto.Centro, MezzaEstensione = tratto.MezzaEstensione,
                    Intatto = intatto, Macerie = macerie,
                    Polvere = Polvere(radice, tratto.Centro, materiali, guasto),
                };
            }
            var componente = gruppo.gameObject.AddComponent<CrolliPalazzoScena>();
            componente.Imposta(guasto, CostruttoreAudio.Banca(), tratti);
        }

        static void PosaTratto(TrattoCrollo tratto, Transform intatto, Transform macerie, MaterialiCitta materiali,
            Vector3 destra, Vector3 avanti, Transform cappella, Transform salita)
        {
            var centro = tratto.Centro;
            switch (tratto.Nome)
            {
                case "facciata":
                    Scatola(intatto, "Muro di facciata", centro - destra * 9f + Vector3.up * 1.5f,
                        new Vector3(5f, 3f, 1f), materiali.Pietra, destra, avanti);
                    Scatola(macerie, "Macerie della facciata", centro + destra * 9f + Vector3.up * 0.8f,
                        new Vector3(5f, 1.6f, 4f), materiali.Pietra, destra, avanti);
                    break;
                case "cortile":
                    Scatola(intatto, "Portico del cortile", centro - destra * 8f + Vector3.up * 2f,
                        new Vector3(4f, 4f, 1f), materiali.Pietra, destra, avanti);
                    Scatola(macerie, "Macerie del cortile",
                        centro + avanti * (PianoMissioneFuga.LatoCortile * 0.5f - 1.5f) + Vector3.up * 0.8f,
                        new Vector3(5f, 1.6f, 3f), materiali.Pietra, destra, avanti);
                    break;
                case "cappella":
                    Scatola(intatto, "Volta della cappella", centro + Vector3.up * 4.2f,
                        new Vector3(LatoCappella, 0.8f, ProfonditaCappella), materiali.Pietra, destra, avanti);
                    // Un mucchio di blocchi caduti sul varco, non una cassa sola.
                    var mucchio = centro + destra * (LatoCappella * 0.5f - 0.6f) + Vector3.up * 0.8f;
                    for (var blocco = 0; blocco < 4; blocco++)
                    {
                        var pezzo = Scatola(macerie, $"Macerie della cappella {blocco}",
                            mucchio + destra * ((blocco - 1.5f) * 0.9f) + Vector3.up * (blocco % 2 * 0.5f) +
                            avanti * ((blocco % 2 == 0 ? 0.6f : -0.3f)),
                            new Vector3(1.5f, 1.3f, 1.7f), materiali.Pietra, destra, avanti);
                        pezzo.localRotation *= Quaternion.Euler(blocco * 4f, blocco * 9f, blocco * 3f - 4f);
                    }
                    break;
                default:
                    Scatola(intatto, "Merlo dell'uscita", centro + Vector3.up * 1.2f,
                        new Vector3(3f, 2.4f, 1f), materiali.Pietra, destra, avanti);
                    Scatola(macerie, "Macerie dell'uscita", centro + destra * 3f + Vector3.up * 0.7f,
                        new Vector3(4f, 1.4f, 4f), materiali.Pietra, destra, avanti);
                    break;
            }
        }

        static void CreaLuoghi(Transform genitore, PostiMissioneGuasto posti, Missione missione)
        {
            Luogo(genitore, "Folla di Strada San Donato", posti.Folla, MissioniDelGioco.FollaSanDonato,
                Raggio(missione, MissioniDelGioco.FollaSanDonato));
            Luogo(genitore, "Cortile del palazzo", posti.Cortile, MissioniDelGioco.CortileBentivoglio,
                Raggio(missione, MissioniDelGioco.CortileBentivoglio));
            Luogo(genitore, "Uscita sui tetti", posti.UscitaTetti, MissioniDelGioco.UscitaTetti,
                Raggio(missione, MissioniDelGioco.UscitaTetti));
            Luogo(genitore, "Punto di fuga", posti.PuntoFuga, MissioniDelGioco.PuntoFugaGuasto,
                Raggio(missione, MissioniDelGioco.PuntoFugaGuasto));
        }

        /// <summary>Gli uomini di Ferracane: guardie in ronda nel cortile, che si uniscono alla caccia al Fuggi.</summary>
        static int CreaUominiDiFerracane(Transform genitore, PostiMissioneGuasto posti, ConfigGuardie guardie,
            ConfigCombattimento combattimento, ConfigAttrezzi attrezzi, ControlloreLucio lucio, LayerMask ostacoli, int livello,
            MaterialiCitta materiali, Vector3 destra, Vector3 avanti, float altezzaPalazzo)
        {
            var materialiGuardia = new CostruttoreGuardia.Materiali(guardie);
            var gruppo = Gruppo("Uomini di Ferracane", genitore);
            for (var i = 0; i < NumeroUominiFerracane; i++)
            {
                TappaRonda[] tappe;
                if (i == 0)
                {
                    // Il primo uomo di Ferracane sta sul cammino dei tetti: così l'inseguimento si vede anche lassù.
                    var (a, b) = PianoMissioneGuasto.RondaSuiTetti(posti, altezzaPalazzo);
                    tappe = new[] { Tappa(a, Imbardata(a, b)), Tappa(b, Imbardata(b, a)) };
                }
                else
                {
                    var lato = i % 2 == 0 ? -1f : 1f;
                    var a = posti.Cortile + destra * (lato * 6f) - avanti * 5f;
                    var b = posti.Cortile + destra * (lato * 6f) + avanti * 5f;
                    tappe = new[] { Tappa(a, Imbardata(a, b)), Tappa(b, Imbardata(b, a)) };
                }
                CostruttoreGuardia.Crea($"Uomo di Ferracane {i}", gruppo, tappe, guardie, combattimento, materialiGuardia,
                    lucio, ostacoli, livello, SemeFolla + 20 + i, attrezzi);
            }
            return NumeroUominiFerracane;
        }

        static (int Vertici, int Agenti) CreaNavMesh(Transform genitore, PostiMissioneGuasto posti, float altezzaPalazzo)
        {
            var gruppo = Gruppo("NavMesh della missione", genitore);
            // Il piano a terra resta nella scena, a filo del selciato: è il suolo della fuga. Il cammino dei tetti invece
            // serve solo a cotare: senza, l'uomo di Ferracane che ronda lassù nasce 18 m sopra la NavMesh a terra, ma se
            // restasse in scena sarebbe un pavimento invisibile a 18 m, che blocca i salti e fa camminare Lucio nel vuoto.
            AreaInvisibile(gruppo, "Area", posti.CentroNavMesh, posti.DimensioneNavMesh, 0f);
            var tetti = PianoMissioneGuasto.CamminoDeiTetti(posti, altezzaPalazzo);
            var areaTetti = AreaInvisibile(gruppo, "Cottura dei tetti", tetti.Centro,
                new Vector2(tetti.Larghezza, tetti.Lunghezza), PianoMissioneGuasto.QuotaCamminoTetti(altezzaPalazzo));
            areaTetti.localRotation = Quaternion.Euler(0f, tetti.Rotazione, 0f);
            var superficie = gruppo.gameObject.AddComponent<NavMeshSurface>();
            superficie.collectObjects = CollectObjects.Children;
            superficie.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            superficie.layerMask = Physics.DefaultRaycastLayers;
            superficie.BuildNavMesh();
            var dati = superficie.navMeshData ?? throw new InvalidOperationException("NavMesh della missione 5 non costruita.");
            AssetGenerati.AssicuraCartella(CartellaNavMesh);
            AssetDatabase.DeleteAsset(PercorsoNavMesh);
            AssetDatabase.CreateAsset(dati, PercorsoNavMesh);
            superficie.navMeshData = dati;
            // La NavMesh dei tetti è già nell'asset: la scatola da cui è stata cotta non deve restare in scena.
            UnityEngine.Object.DestroyImmediate(areaTetti.gameObject);
            ControllaColliderInvisibili(gruppo);
            return (NavMesh.CalculateTriangulation().vertices.Length, ControllaAgenti(genitore));
        }

        /// <summary>Un piano invisibile da cui la NavMesh è cotta: centro in pianta, misura e quota del fondo.</summary>
        static Transform AreaInvisibile(Transform genitore, string nome, Vector3 centro, Vector2 dimensione, float fondo)
        {
            var area = Gruppo(nome, genitore);
            area.position = new Vector3(centro.x, fondo - SpessoreAreaNavMesh * 0.5f, centro.z);
            area.gameObject.AddComponent<BoxCollider>().size = new Vector3(dimensione.x, SpessoreAreaNavMesh, dimensione.y);
            return area;
        }

        /// <summary>
        /// Nessun agente della missione deve nascere lontano dal reticolo: nella build un agente fuori dà "Failed to create
        /// agent because it is not close enough to the NavMesh" e resta fermo. Si ferma la costruzione, come per le ronde
        /// troppo vicine della missione 1.
        /// </summary>
        static int ControllaAgenti(Transform genitore)
        {
            var agenti = genitore.GetComponentsInChildren<NavMeshAgent>(true)
                .Where(agente => agente != null)
                .Select(agente => new AgenteDaControllare(agente.name, agente.transform.position, agente.height))
                .ToArray();
            var fuori = ControlloNavMesh.FuoriNavMesh(agenti, DistanzaDallaNavMesh);
            if (fuori.Count > 0)
                throw new InvalidOperationException("Agenti della missione 5 fuori dalla NavMesh:\n" +
                                                    string.Join("\n", fuori));
            return agenti.Length;
        }

        /// <summary>
        /// Nessun collider invisibile in quota nel gruppo della NavMesh: il piano a terra sta a filo del selciato, e sopra
        /// un metro non deve restare niente senza renderer, se no è un pavimento che Lucio non vede ma tocca.
        /// </summary>
        static void ControllaColliderInvisibili(Transform gruppo)
        {
            var collider = gruppo.GetComponentsInChildren<Collider>(true)
                .Where(c => c != null && c.GetComponent<Renderer>() == null)
                .Select(c => new ColliderDaControllare(c.name, c.transform.position))
                .ToArray();
            var nascosti = ControlloNavMesh.ColliderInvisibili(collider);
            if (nascosti.Count > 0)
                throw new InvalidOperationException("Collider invisibili in quota nel gruppo della NavMesh:\n" +
                                                    string.Join("\n", nascosti));
        }

        /// <summary>Quanto dista il punto più vicino della NavMesh, o infinito se non ce n'è uno vicino.</summary>
        static float DistanzaDallaNavMesh(Vector3 punto) =>
            NavMesh.SamplePosition(punto, out var puntoVicino, DistanzaRicercaNavMesh, NavMesh.AllAreas)
                ? puntoVicino.distance
                : float.PositiveInfinity;

        static RegistaDialoghi CreaRegista(Transform genitore, ControlloreLucio lucio, HudLucio hud)
        {
            var go = Gruppo("Dialoghi", genitore);
            var regista = go.gameObject.AddComponent<RegistaDialoghi>();
            regista.Imposta(Dialoghi(), hud, lucio, lucio != null ? lucio.GetComponent<ComandiGiocatore>() : null);
            return regista;
        }

        static TextAsset[] Dialoghi() =>
            AssetDatabase.FindAssets("t:TextAsset", new[] { CartellaDialoghi })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(percorso => percorso.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                .OrderBy(percorso => percorso, StringComparer.Ordinal)
                .Select(AssetDatabase.LoadAssetAtPath<TextAsset>)
                .Where(dialogo => dialogo != null)
                .ToArray();

        static ObiettivoMissione Facoltativo(Missione missione, string id)
        {
            if (missione.Facoltativi == null) return null;
            foreach (var facoltativo in missione.Facoltativi)
                if (facoltativo != null && string.Equals(facoltativo.Id?.Trim(), id, StringComparison.Ordinal))
                    return facoltativo;
            return null;
        }

        static float Raggio(Missione missione, string id)
        {
            foreach (var obiettivo in missione.Obiettivi)
                if (obiettivo != null && obiettivo.IdBersaglio == id && obiettivo.UsaRaggio && obiettivo.Raggio > 0f)
                    return obiettivo.Raggio;
            return 3f;
        }

        static LuogoMissione Luogo(Transform genitore, string nome, Vector3 posizione, string id, float raggio)
        {
            var go = new GameObject(nome);
            go.transform.SetParent(genitore, false);
            go.transform.position = posizione;
            var luogo = go.AddComponent<LuogoMissione>();
            luogo.Imposta(id, raggio);
            return luogo;
        }

        static TappaRonda Tappa(Vector3 posizione, float imbardata) =>
            new() { Posizione = posizione, Sosta = 2f, Orienta = true, Imbardata = imbardata };

        static CostruttorePopolano.Aspetto Aspetto(System.Random caso) => new(
            1.6f + 0.1f * (float)(caso.NextDouble() * 2.0 - 1.0), caso.NextDouble() < 0.5,
            caso.Next(MaterialiPalestra.VestiPopolani.Length), caso.Next(MaterialiPalestra.BerrettePopolani.Length),
            (float)caso.NextDouble());

        static Vector3 Verso(Vector2 direzione) => new(direzione.x, 0f, direzione.y);

        static float Imbardata(Vector3 da, Vector3 a) => Mathf.Atan2(a.x - da.x, a.z - da.z) * Mathf.Rad2Deg;

        static void CreaCandela(Transform genitore, Vector3 posizione, MaterialiCitta materiali) =>
            Scatola(genitore, "Candela", posizione, new Vector3(0.06f, 0.3f, 0.06f), materiali.Pietra);

        static void Muro(Transform genitore, string nome, Vector3 centro, Vector3 lungo, float lunghezza, float spessore,
            float altezza, Material materiale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nome;
            go.GetComponent<MeshRenderer>().sharedMaterial = materiale;
            go.transform.SetParent(genitore, false);
            go.transform.position = centro + Vector3.up * (altezza * 0.5f);
            go.transform.rotation = Quaternion.LookRotation(Vector3.Cross(lungo, Vector3.up), Vector3.up);
            go.transform.localScale = new Vector3(lunghezza, altezza, spessore);
        }

        static void Pavimento(Transform genitore, string nome, Vector3 centro, Vector3 lungo, Vector3 avanti, float larghezza,
            float profondita, float quota, Material materiale) =>
            Scatola(genitore, nome, centro + Vector3.up * (quota * 0.5f), new Vector3(larghezza, quota, profondita),
                materiale, lungo, avanti);

        static Transform Scatola(Transform genitore, string nome, Vector3 centro, Vector3 dimensioni, Material materiale,
            Vector3? lungo = null, Vector3? avanti = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nome;
            go.GetComponent<MeshRenderer>().sharedMaterial = materiale;
            go.transform.SetParent(genitore, false);
            go.transform.position = centro;
            if (lungo.HasValue && avanti.HasValue)
                go.transform.rotation = Quaternion.LookRotation(avanti.Value, Vector3.up);
            go.transform.localScale = dimensioni;
            return go.transform;
        }
    }
}
