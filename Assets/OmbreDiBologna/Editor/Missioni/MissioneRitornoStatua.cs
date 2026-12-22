using System;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static OmbreDiBologna.Editor.BlocchiPalestra;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Mette in scena la parte B del ritorno: il 30 dicembre 1511 la piazza è piena, la statua di Giulio II viene tirata giù
    /// dalla facciata di San Petronio (il dialogo <c>caduta-statua</c> dà il via, l'impatto alza la polvere) e Lucio sale sui
    /// ponteggi fino a Torrani, che ha cambiato bandiera, poi fugge e parla con Nerina.
    /// </summary>
    public static class MissioneRitornoStatua
    {
        const string PercorsoNavMesh = MissioniRitorno.CartellaNavMesh + "/Bologna1506_RitornoStatua.asset";
        const string NomeRadice = "Missione: Il ritorno, la statua";
        const float RaggioParlaNerina = 3f;
        const float LatoAreaPonteggi = 10f;
        const float MargineNavMesh = 14f;

        public static string Costruisci(Transform radice, PostiMissioneStatua posti, ImprontaLuogo sanPetronio, Missione missione,
            ControlloreLucio lucio, HudLucio hud, NotorietaLucio notorieta, ConfigMissioni config, ConfigNotorieta configNotorieta,
            ConfigAttrezzi attrezzi, ConfigGuardie guardie, ConfigCombattimento combattimento, ConfigFolla folla,
            ConfigRitorno ritorno, ConfigLuoghi luoghi, MaterialiCitta materiali, int livelloGuardie, int livelloFolla,
            LayerMask ostacoli, out Transform radiceMissione)
        {
            if (posti == null) throw new ArgumentNullException(nameof(posti));
            if (missione == null) throw new ArgumentNullException(nameof(missione));
            if (ritorno == null) throw new ArgumentNullException(nameof(ritorno));
            if (luoghi == null) throw new ArgumentNullException(nameof(luoghi));
            var errori = missione.Valida();
            errori.AddRange(PianoMissioneRitorno.VerificaStatua(missione, posti));
            if (errori.Count > 0) throw new InvalidOperationException("Missione 7B: " + string.Join(" ", errori));

            var materialiFigure = new FigureMissione.Materiali();
            radiceMissione = Gruppo(NomeRadice, radice);

            var caccia = new GameObject("Caccia comune");
            caccia.transform.SetParent(radiceMissione, false);
            caccia.AddComponent<GestoreCaccia>().Imposta(configNotorieta, notorieta);
            var gestore = radiceMissione.gameObject.AddComponent<GestoreMissione>();
            gestore.Imposta(missione, config, lucio, notorieta, caccia.GetComponent<GestoreCaccia>(), hud);
            gestore.UsaConfigAttrezzi(attrezzi);
            CostruttoreMissioni.PreparaConto(gestore);
            if (lucio != null && !lucio.TryGetComponent<InterazioniLucio>(out var interazioni))
            {
                interazioni = lucio.gameObject.AddComponent<InterazioniLucio>();
                interazioni.Imposta(lucio.GetComponent<ComandiGiocatore>());
            }
            var regista = MissioniRitorno.Regista(radiceMissione, lucio, hud);
            gestore.ImpostaRegista(regista);
            Gruppo("Combattimento", radiceMissione).gameObject.AddComponent<GestoreCombattimento>()
                .Imposta(combattimento);

            var avanti = MissioniRitorno.Piatto(MissioniRitorno.Verso(sanPetronio.Avanti));
            var destra = MissioniRitorno.Piatto(MissioniRitorno.Verso(sanPetronio.Destra));
            var facciata = MissioniRitorno.Verso(sanPetronio.Facciata);
            var follaFerma = MissioniRitorno.FollaFerma(radiceMissione, "Piazza piena", posti.PiazzaPiena, avanti, destra,
                facciata, ritorno.FigurePiazza, ritorno, folla, livelloFolla, "RitornoStatuaFolla",
                posti.PuntoCadutaStatua, ritorno.RaggioLiberoStatua);
            var gruppi = MissioniRitorno.Gruppi(radiceMissione, "Gruppi in piazza", posti.PiazzaPiena, avanti, destra, ritorno,
                folla, livelloFolla, new System.Random(ritorno.SemeFolla + 2));

            var statua = CreaStatua(radiceMissione, posti, sanPetronio, facciata, avanti, luoghi, ritorno, materiali, regista);
            var cima = CreaPonteggi(radiceMissione, posti, facciata, avanti, destra, ritorno, materiali);
            var torrani = CreaTorrani(radiceMissione, posti, ritorno, guardie, combattimento, attrezzi, lucio, ostacoli,
                livelloGuardie, facciata, avanti);
            CreaGuardie(radiceMissione, facciata, avanti, destra, ritorno, guardie, combattimento, attrezzi, lucio, ostacoli,
                livelloGuardie);
            CreaLuoghi(radiceMissione, posti, missione);
            CreaNerina(radiceMissione, posti, missione, materialiFigure, livelloFolla, gestore, regista);
            var punti = new List<Vector3>
            {
                posti.PartenzaLucio, posti.PiazzaPiena, posti.PuntoCadutaStatua, facciata, cima, posti.PuntoDiFuga,
            };
            var vertici = CreaNavMesh(radiceMissione, punti, posti.CimaPonteggi, ritorno);

            return $"missione 7B: piazza ({posti.PiazzaPiena.x:0.#}, {posti.PiazzaPiena.z:0.#}) con {follaFerma.Figure} figure " +
                   $"ferme in {follaFerma.DrawCall} mesh e {gruppi} popolani mobili, statua a {statua.position.y:0.#} m, caduta a " +
                   $"({posti.PuntoCadutaStatua.x:0.#}, {posti.PuntoCadutaStatua.z:0.#}), cima dei ponteggi a {cima.y:0.#} m, " +
                   $"Torrani su {(torrani != null ? "in cima" : "assente")}, {ritorno.GuardieStatua} guardie, Nerina a " +
                   $"{posti.Nerina.y:0.#} m, NavMesh {vertici} vertici";
        }

        /// <summary>
        /// La statua del papa sulla facciata: seggio, corpo, testa e braccio benedicente in bronzo, su un perno alla base.
        /// <see cref="StatuaCheCade"/> la fa oscillare al dialogo e cadere all'impatto, con la polvere.
        /// </summary>
        static Transform CreaStatua(Transform genitore, PostiMissioneStatua posti, ImprontaLuogo sanPetronio, Vector3 facciata,
            Vector3 avanti, ConfigLuoghi luoghi, ConfigRitorno ritorno, MaterialiCitta materiali, RegistaDialoghi regista)
        {
            var gruppo = Gruppo("Statua di Giulio II", genitore);
            var base_ = facciata + avanti * ritorno.SporgenzaBaseStatua + Vector3.up * luoghi.QuotaStatua;
            gruppo.SetPositionAndRotation(base_, Quaternion.LookRotation(avanti, Vector3.up));
            var bronzo = MaterialiPalestra.TintaUnita("Missione_Bronzo", luoghi.Bronzo);
            var h = luoghi.AltezzaStatua;
            var pezzi = VolumeStatua.Pezzi(h);
            var nomi = new[] { "Seggio del papa", "Corpo del papa", "Testa del papa", "Braccio benedicente" };
            for (var i = 0; i < pezzi.Length; i++)
                Scatola(gruppo, nomi[i], pezzi[i].Centro, pezzi[i].Dimensioni, bronzo);
            Scatola(genitore, "Nicchia della statua", facciata + avanti * 0.05f + Vector3.up * (luoghi.QuotaStatua - h * 0.1f),
                new Vector3(h * 0.9f, h * 0.35f, 0.3f), materiali.Pietra).rotation = Quaternion.LookRotation(avanti, Vector3.up);

            var atterraggio = facciata + avanti * (ritorno.SporgenzaBaseStatua + luoghi.AltezzaStatua);
            var polvere = Polvere(genitore, atterraggio, ritorno);
            var statua = gruppo.gameObject.AddComponent<StatuaCheCade>();
            statua.Imposta(ritorno, regista, MissioniDelGioco.DialogoCadutaStatua, gruppo, luoghi.AltezzaStatua, atterraggio,
                polvere, CostruttoreAudio.Banca());
            return gruppo;
        }

        static ParticleSystem Polvere(Transform genitore, Vector3 centro, ConfigRitorno ritorno)
        {
            var materiale = CostruttoreEffetti.Prepara().Polvere;
            var go = new GameObject("Polvere della statua");
            go.transform.SetParent(genitore, false);
            go.transform.position = centro;
            var sistema = go.AddComponent<ParticleSystem>();
            var main = sistema.main;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = ritorno.DurataPolvereStatua;
            main.startSpeed = ritorno.VelocitaPolvereStatua;
            main.startSize = ritorno.DimensionePolvereStatua;
            main.startColor = Color.white;
            main.maxParticles = ritorno.ParticellePolvereStatua;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.4f;
            var emission = sistema.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            var shape = sistema.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = ritorno.RaggioPolvereStatua;
            var colore = sistema.colorOverLifetime;
            colore.enabled = true;
            var gradiente = new Gradient();
            gradiente.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0.45f, 0.6f), new GradientAlphaKey(0f, 1f) });
            colore.color = gradiente;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = materiale;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return sistema;
        }

        /// <summary>
        /// I ponteggi della facciata, dalle assi ai pianerottoli: posizioni e appigli vengono dalla logica pura
        /// <see cref="PonteggiSanPetronio"/>, con lo spazio dovuto tra un appiglio e l'altro e la sommità in cima.
        /// </summary>
        static Vector3 CreaPonteggi(Transform genitore, PostiMissioneStatua posti, Vector3 facciata, Vector3 avanti, Vector3 destra,
            ConfigRitorno ritorno, MaterialiCitta materiali)
        {
            var ponteggi = Gruppo("Ponteggi di San Petronio", genitore);
            var piani = PonteggiSanPetronio.Piani(facciata, avanti, posti.CimaPonteggi.y, ritorno);
            var legno = MaterialiPalestra.TintaUnita("Missione_Legno", MaterialiPalestra.Legno);
            var rotazione = Quaternion.LookRotation(avanti, Vector3.up);
            // Le assi sono due pezzi ai lati del varco davanti alla statua; i montanti stanno ai bordi del varco e agli
            // angoli. Le traverse le monta CreaAppigli insieme agli appigli, nello stesso punto dei Pezzi.
            foreach (var pezzo in PonteggiSanPetronio.Pezzi(facciata, avanti, piani, ritorno))
            {
                var centro = pezzo.CentroMondo(facciata, destra, avanti);
                if (pezzo.Tipo == TipoPezzoPonteggio.Asse)
                {
                    var asse = Blocco($"Asse a {pezzo.CentroLocale.y:0.#} m", ponteggi, centro, pezzo.Dimensioni, legno);
                    asse.rotation = rotazione;
                }
                else if (pezzo.Tipo == TipoPezzoPonteggio.Montante)
                {
                    Decoro("Palo dei ponteggi", ponteggi, centro, pezzo.Dimensioni, legno).rotation = rotazione;
                }
            }
            CreaAppigli(ponteggi, facciata, avanti, piani, ritorno, legno);
            return posti.CimaPonteggi;
        }

        static void CreaAppigli(Transform ponteggi, Vector3 facciata, Vector3 avanti, List<PianoPonteggio> piani,
            ConfigRitorno ritorno, Material legno)
        {
            var rotazione = Quaternion.LookRotation(avanti, Vector3.up);
            var appigli = PonteggiSanPetronio.Appigli(facciata, avanti, piani, ritorno);
            for (var i = 0; i < appigli.Count; i++)
            {
                var appiglio = appigli[i];
                var presa = Gruppo($"Appiglio dei ponteggi {i}", ponteggi);
                presa.SetPositionAndRotation(appiglio.Posizione, rotazione);
                presa.gameObject.AddComponent<Appiglio>().Imposta(appiglio.Larghezza, appiglio.Sommita);
                // La traversa che si vede: la presa è alla sua sommità.
                var traversa = Decoro("Traversa", presa,
                    appiglio.Posizione + Vector3.down * PonteggiSanPetronio.TraversaSottoIlBordo,
                    new Vector3(appiglio.Larghezza, PonteggiSanPetronio.SpessoreTraversa,
                        PonteggiSanPetronio.ProfonditaTraversa), legno);
                traversa.rotation = rotazione;
            }
        }

        /// <summary>Messer Ludovico Torrani, che ha cambiato bandiera: tabarro e cappello papali, non quelli dell'Ordine.</summary>
        static Guardia CreaTorrani(Transform genitore, PostiMissioneStatua posti, ConfigRitorno ritorno, ConfigGuardie guardie,
            ConfigCombattimento combattimento, ConfigAttrezzi attrezzi, ControlloreLucio lucio, LayerMask ostacoli, int livello,
            Vector3 facciata, Vector3 avanti)
        {
            var materiali = new CostruttoreGuardia.Materiali(guardie);
            var posto = posti.Torrani;
            var tappe = new[]
            {
                new TappaRonda
                {
                    Posizione = posto, Sosta = 0f, Orienta = true, Imbardata = MissioniRitorno.Imbardata(posto, facciata + avanti * 20f),
                },
            };
            var guardia = CostruttoreGuardia.Crea("Messer Ludovico Torrani", genitore, tappe, guardie, combattimento, materiali,
                lucio, ostacoli, livello, ritorno.SemeGuardie + 50, attrezzi);
            CambiaVesti(guardia.transform);
            guardia.gameObject.AddComponent<BersaglioGuardia>().Imposta(MissioniDelGioco.TorraniDeiPonteggi, guardia);
            return guardia;
        }

        static void CambiaVesti(Transform guardia)
        {
            var rosso = MaterialiPalestra.TintaUnita("Missione_TabarroPapale", new Color(0.5f, 0.11f, 0.1f));
            var ocra = MaterialiPalestra.TintaUnita("Missione_FeltroPapale", new Color(0.68f, 0.52f, 0.2f));
            var tabarro = guardia.Find("Figura/Tabarro");
            if (tabarro != null) tabarro.GetComponent<MeshRenderer>().sharedMaterial = rosso;
            var cappello = guardia.Find("Figura/Cappello");
            if (cappello != null) cappello.GetComponent<MeshRenderer>().sharedMaterial = ocra;
            Decoro("Fascia papale", guardia, guardia.position + Vector3.up * 1.0f,
                new Vector3(0.5f, 0.12f, 0.28f), MaterialiPalestra.TintaUnita("Missione_Oro", MaterialiPalestra.Ocra));
        }

        static void CreaGuardie(Transform genitore, Vector3 facciata, Vector3 avanti, Vector3 destra, ConfigRitorno ritorno,
            ConfigGuardie guardie, ConfigCombattimento combattimento, ConfigAttrezzi attrezzi, ControlloreLucio lucio,
            LayerMask ostacoli, int livello)
        {
            var materialiGuardia = new CostruttoreGuardia.Materiali(guardie);
            var gruppo = Gruppo("Guardie della piazza", genitore);
            for (var i = 0; i < ritorno.GuardieStatua; i++)
            {
                var frazione = (i + 0.5f) / Mathf.Max(1, ritorno.GuardieStatua);
                var centro = facciata + avanti * (10f + frazione * 18f) +
                             destra * ((frazione - 0.5f) * 2f * ritorno.PassoTappeGuardia);
                var traverso = destra * (ritorno.PassoTappeGuardia * 0.5f);
                var a = centro - traverso;
                var b = centro + traverso;
                var tappe = new[]
                {
                    new TappaRonda
                    {
                        Posizione = a, Sosta = ritorno.SostaGuardia, Orienta = true,
                        Imbardata = MissioniRitorno.Imbardata(a, b),
                    },
                    new TappaRonda
                    {
                        Posizione = b, Sosta = ritorno.SostaGuardia, Orienta = true,
                        Imbardata = MissioniRitorno.Imbardata(b, a),
                    },
                };
                CostruttoreGuardia.Crea($"Guardia della piazza {i}", gruppo, tappe, guardie, combattimento, materialiGuardia, lucio,
                    ostacoli, livello, ritorno.SemeGuardie + i + 1, attrezzi);
            }
        }

        static void CreaLuoghi(Transform genitore, PostiMissioneStatua posti, Missione missione)
        {
            MissioniRitorno.Luogo(genitore, "Piazza piena", posti.PiazzaPiena, MissioniDelGioco.PiazzaPiena,
                MissioniRitorno.Raggio(missione, MissioniDelGioco.PiazzaPiena));
            MissioniRitorno.Luogo(genitore, "Caduta della statua", posti.PuntoCadutaStatua, MissioniDelGioco.CadutaDellaStatua,
                MissioniRitorno.Raggio(missione, MissioniDelGioco.CadutaDellaStatua));
            MissioniRitorno.Luogo(genitore, "Cima dei ponteggi", posti.CimaPonteggi, MissioniDelGioco.CimaDeiPonteggi,
                MissioniRitorno.Raggio(missione, MissioniDelGioco.CimaDeiPonteggi));
            MissioniRitorno.Luogo(genitore, "Punto di fuga dalla piazza", posti.PuntoDiFuga, MissioniDelGioco.PuntoFugaStatua,
                MissioniRitorno.Raggio(missione, MissioniDelGioco.PuntoFugaStatua));
        }

        static void CreaNerina(Transform genitore, PostiMissioneStatua posti, Missione missione,
            FigureMissione.Materiali materiali, int livello, GestoreMissione gestore, RegistaDialoghi regista)
        {
            var go = new GameObject("Nerina sul tetto");
            go.transform.SetParent(genitore, false);
            go.transform.position = posti.Nerina;
            go.transform.rotation = Quaternion.Euler(0f, MissioniRitorno.Imbardata(posti.Nerina, posti.PuntoDiFuga), 0f);
            FigureMissione.Animato(FigureMissione.Nerina(go.transform, materiali), "nerina", regista);
            go.AddComponent<LuogoMissione>().Imposta(MissioniDelGioco.Nerina,
                MissioniRitorno.Raggio(missione, MissioniDelGioco.Nerina));
            var parla = go.AddComponent<ParlaCon>();
            parla.Imposta(MissioniDelGioco.Nerina, MissioniDelGioco.DialogoNerinaRitornoStatua, RaggioParlaNerina, gestore, regista);
            LivelliFisici.ImpostaRicorsivo(go, livello);
        }

        /// <summary>La NavMesh della piazza più quella sui ponteggi, perché Torrani stia in cima con un agente vero.</summary>
        static int CreaNavMesh(Transform genitore, List<Vector3> punti, Vector3 cima, ConfigRitorno ritorno)
        {
            var aree = new[] { (cima, LatoAreaPonteggi) };
            return MissioniRitorno.NavMesh(genitore, punti, ritorno.MargineNavMesh > 0f ? ritorno.MargineNavMesh : MargineNavMesh,
                PercorsoNavMesh, aree);
        }

        static Transform Scatola(Transform genitore, string nome, Vector3 centro, Vector3 dimensioni, Material materiale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nome;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = materiale;
            go.transform.SetParent(genitore, false);
            go.transform.position = centro;
            go.transform.localScale = dimensioni;
            return go.transform;
        }
    }
}
