using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static OmbreDiBologna.Editor.BlocchiPalestra;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Mette in scena la parte A del ritorno: il 27 maggio 1511 la folla abbatte la rocca di Galliera (la variante "Rovine" è
    /// già accesa dalla città), il capopopolo grida davanti ai ruderi, il capitano Ferracane sfida Lucio in duello aperto tra
    /// le macerie e le guardie papali combattono attorno. Poi la fuga verso la strada e Nerina sul tetto della casa vicina.
    /// </summary>
    public static class MissioneRitornoRocca
    {
        const string PercorsoNavMesh = MissioniRitorno.CartellaNavMesh + "/Bologna1506_RitornoRocca.asset";
        const string NomeRadice = "Missione: Il ritorno, la rocca";
        const int NumeroDemolitori = 6;
        const float AltezzaRialzoCapopopolo = 0.4f;
        const float LatoRialzoCapopopolo = 1.6f;
        const float RaggioParlaNerina = 3f;
        const float MargineNavMesh = 14f;

        public static string Costruisci(Transform radice, PostiMissioneRocca posti, ImprontaLuogo rocca, Missione missione,
            ControlloreLucio lucio, HudLucio hud, NotorietaLucio notorieta, ConfigMissioni config, ConfigNotorieta configNotorieta,
            ConfigAttrezzi attrezzi, ConfigGuardie guardie, ConfigCombattimento combattimento, ConfigFolla folla,
            ConfigRitorno ritorno, MaterialiCitta materiali, int livelloGuardie, int livelloFolla, LayerMask ostacoli,
            ArchivioMeshUnite archivio, out Transform radiceMissione)
        {
            if (posti == null) throw new ArgumentNullException(nameof(posti));
            if (missione == null) throw new ArgumentNullException(nameof(missione));
            if (ritorno == null) throw new ArgumentNullException(nameof(ritorno));
            var errori = missione.Valida();
            errori.AddRange(PianoMissioneRitorno.VerificaRocca(missione, posti));
            if (errori.Count > 0) throw new InvalidOperationException("Missione 7A: " + string.Join(" ", errori));

            var materialiFigure = new FigureMissione.Materiali();
            var materialiPopolani = new CostruttorePopolano.Materiali();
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
            // Le guardie del papa combattono: senza i turni restano a DistanzaAttesa e non attaccano mai.
            Gruppo("Combattimento", radiceMissione).gameObject.AddComponent<GestoreCombattimento>()
                .Imposta(combattimento);

            var avanti = MissioniRitorno.Piatto(MissioniRitorno.Verso(rocca.Avanti));
            var destra = MissioniRitorno.Piatto(MissioniRitorno.Verso(rocca.Destra));
            var versoRuderi = MissioniRitorno.Piatto(posti.CentroRuderi - posti.Folla);

            var follaFerma = MissioniRitorno.FollaFerma(radiceMissione, "Folla alla rocca", posti.Folla, avanti, destra,
                versoRuderi, ritorno.FigureRocca, ritorno, folla, materialiPopolani, livelloFolla, archivio, "RitornoRoccaFolla",
                posti.Ferracane, ritorno.RaggioLiberoRuderi);
            var gruppi = MissioniRitorno.Gruppi(radiceMissione, "Gruppi davanti ai ruderi", posti.Folla, avanti, destra,
                ritorno, folla, materialiPopolani, livelloFolla, new System.Random(ritorno.SemeFolla + 1));
            CreaDemolitori(radiceMissione, posti, materialiPopolani, livelloFolla, destra, avanti);
            CreaCapopopolo(radiceMissione, posti, missione, materialiFigure, livelloFolla, destra, avanti);
            var ferracane = CreaFerracane(radiceMissione, posti, missione, ritorno, guardie, combattimento, attrezzi, lucio,
                ostacoli, livelloGuardie, materiali);
            var papali = CreaGuardiePapali(radiceMissione, posti, rocca, guardie, combattimento, attrezzi, lucio, ostacoli,
                livelloGuardie, ritorno);
            CreaLuoghi(radiceMissione, posti, missione);
            CreaNerina(radiceMissione, posti, missione, materialiFigure, livelloFolla, gestore, regista);
            var punti = new List<Vector3>
            {
                posti.PartenzaLucio, posti.Folla, posti.Capopopolo, posti.Ferracane, posti.CentroRuderi, posti.PuntoDiFuga,
            };
            var vertici = MissioniRitorno.NavMesh(radiceMissione, punti, ritorno.MargineNavMesh > 0f ? ritorno.MargineNavMesh : MargineNavMesh,
                PercorsoNavMesh);

            return $"missione 7A: folla ({posti.Folla.x:0.#}, {posti.Folla.z:0.#}) con {follaFerma.Figure} figure ferme in " +
                   $"{follaFerma.DrawCall} mesh e {gruppi} popolani mobili, capopopolo ({posti.Capopopolo.x:0.#}, " +
                   $"{posti.Capopopolo.z:0.#}), Ferracane ({posti.Ferracane.x:0.#}, {posti.Ferracane.z:0.#}), {papali} guardie " +
                   $"papali, Nerina a {posti.Nerina.y:0.#} m, NavMesh {vertici} vertici";
        }

        /// <summary>Chi picchia sui ruderi: figure con il piccone, senza agente, perché la rocca cade da sola.</summary>
        static void CreaDemolitori(Transform genitore, PostiMissioneRocca posti, CostruttorePopolano.Materiali materiali,
            int livello, Vector3 destra, Vector3 avanti)
        {
            var gruppo = Gruppo("Demolitori della rocca", genitore);
            var caso = new System.Random(0x1511);
            // A metà tra la folla e i ruderi: picchiano i muri senza stare in mezzo alla gente.
            var davanti = Vector3.Lerp(posti.Folla, posti.CentroRuderi, 0.55f);
            for (var i = 0; i < NumeroDemolitori; i++)
            {
                var lato = i % 2 == 0 ? -1f : 1f;
                var fila = i / 2;
                var piedi = davanti + destra * (lato * (4f + fila * 3f)) + avanti * (fila * 2.5f);
                var go = new GameObject($"Demolitore {i}");
                go.transform.SetParent(gruppo, false);
                go.transform.SetPositionAndRotation(piedi, Quaternion.Euler(0f, MissioniRitorno.Imbardata(piedi, posti.CentroRuderi), 0f));
                CostruttorePopolano.CreaFigura(go.transform, MissioniRitorno.Aspetto(caso), materiali);
                Piccone(go.transform, lato);
                LivelliFisici.ImpostaRicorsivo(go, livello);
            }
        }

        static void Piccone(Transform figura, float lato)
        {
            var legno = MaterialiPalestra.TintaUnita("Missione_Legno", MaterialiPalestra.Legno);
            var ferro = MaterialiPalestra.TintaUnita("Arma_Ferro", MaterialiPalestra.Ferro);
            var manico = Decoro("Manico del piccone", figura, Vector3.up * 1.1f + Vector3.right * (lato * 0.35f),
                new Vector3(0.06f, 0.9f, 0.06f), legno);
            manico.localRotation = Quaternion.Euler(0f, 0f, lato * 35f);
            var testa = Decoro("Testa del piccone", figura, Vector3.up * 1.45f + Vector3.right * (lato * 0.55f),
                new Vector3(0.5f, 0.12f, 0.12f), ferro);
            testa.localRotation = Quaternion.Euler(0f, 0f, lato * 35f);
        }

        /// <summary>Il capopopolo sul rialzo, girato verso la rocca: è il luogo dell'Ascolta.</summary>
        static void CreaCapopopolo(Transform genitore, PostiMissioneRocca posti, Missione missione,
            FigureMissione.Materiali materiali, int livello, Vector3 destra, Vector3 avanti)
        {
            var gruppo = Gruppo("Capopopolo", genitore);
            var rialzo = Appoggiato("Rialzo del capopopolo", gruppo, posti.Capopopolo,
                new Vector3(LatoRialzoCapopopolo, AltezzaRialzoCapopopolo, LatoRialzoCapopopolo),
                MaterialiPalestra.TintaUnita("Citta_Pietra", MaterialiPalestra.BloccoChiaro));
            var figura = new GameObject("Figura");
            figura.transform.SetParent(gruppo, false);
            figura.transform.position = rialzo.position + Vector3.up * (AltezzaRialzoCapopopolo * 0.5f);
            figura.transform.rotation = Quaternion.Euler(0f,
                MissioniRitorno.Imbardata(figura.transform.position, posti.CentroRuderi), 0f);
            FigureMissione.Gentiluomo(figura.transform, materiali);
            MissioniRitorno.Luogo(gruppo, "Capopopolo alla rocca", figura.transform.position, MissioniDelGioco.CapopopoloRocca,
                MissioniRitorno.Raggio(missione, MissioniDelGioco.CapopopoloRocca));
            LivelliFisici.ImpostaRicorsivo(gruppo.gameObject, livello);
        }

        /// <summary>
        /// Il capitano Ferracane tra le rovine: una guardia vera con il <see cref="DuellanteFerracane"/>, che para i colpi
        /// fuori dall'apertura, rifiuta l'attacco silenzioso e cade dopo i contrattacchi.
        /// </summary>
        static Guardia CreaFerracane(Transform genitore, PostiMissioneRocca posti, Missione missione, ConfigRitorno ritorno,
            ConfigGuardie guardie, ConfigCombattimento combattimento, ConfigAttrezzi attrezzi, ControlloreLucio lucio,
            LayerMask ostacoli, int livello, MaterialiCitta materiali)
        {
            var materialiGuardia = new CostruttoreGuardia.Materiali(guardie);
            var tappe = new[]
            {
                new TappaRonda
                {
                    Posizione = posti.Ferracane, Sosta = 0f, Orienta = true,
                    Imbardata = MissioniRitorno.Imbardata(posti.Ferracane, posti.PartenzaLucio),
                },
            };
            var guardia = CostruttoreGuardia.Crea("Giovanni Ferracane", genitore, tappe, guardie, combattimento, materialiGuardia,
                lucio, ostacoli, livello, ritorno.SemeGuardie, attrezzi);
            // La fascia rossa del capitano, per riconoscerlo tra le guardie.
            Decoro("Fascia del capitano", guardia.transform, guardia.transform.position + Vector3.up * 1.0f + Vector3.right * 0.06f,
                new Vector3(0.5f, 0.12f, 0.28f), MaterialiPalestra.TintaUnita("Missione_Robbia", MaterialiPalestra.Robbia));
            guardia.gameObject.AddComponent<BersaglioGuardia>().Imposta(MissioniDelGioco.Ferracane, guardia);
            var duellante = guardia.gameObject.AddComponent<DuellanteFerracane>();
            duellante.Imposta(ritorno, guardia);
            return guardia;
        }

        /// <summary>Le guardie papali attorno ai ruderi: quando il duello comincia, lo circondano e combattono.</summary>
        static int CreaGuardiePapali(Transform genitore, PostiMissioneRocca posti, ImprontaLuogo rocca, ConfigGuardie guardie,
            ConfigCombattimento combattimento, ConfigAttrezzi attrezzi, ControlloreLucio lucio, LayerMask ostacoli, int livello,
            ConfigRitorno ritorno)
        {
            var materiali = new CostruttoreGuardia.Materiali(guardie);
            var gruppo = Gruppo("Guardie papali", genitore);
            var avanti = MissioniRitorno.Piatto(MissioniRitorno.Verso(rocca.Avanti));
            var destra = MissioniRitorno.Piatto(MissioniRitorno.Verso(rocca.Destra));
            for (var i = 0; i < ritorno.GuardieRocca; i++)
            {
                var frazione = (i + 0.5f) / Mathf.Max(1, ritorno.GuardieRocca);
                var centro = posti.CentroRuderi + avanti * (10f - frazione * 6f) +
                             destra * ((frazione - 0.5f) * 2f * (posti.Folla - posti.CentroRuderi).magnitude * 0.35f);
                var traverso = destra * (ritorno.PassoTappeGuardia * 0.5f);
                var tappe = new[]
                {
                    new TappaRonda
                    {
                        Posizione = centro - traverso, Sosta = ritorno.SostaGuardia, Orienta = true,
                        Imbardata = MissioniRitorno.Imbardata(centro - traverso, centro + traverso),
                    },
                    new TappaRonda
                    {
                        Posizione = centro + traverso, Sosta = ritorno.SostaGuardia, Orienta = true,
                        Imbardata = MissioniRitorno.Imbardata(centro + traverso, centro - traverso),
                    },
                };
                CostruttoreGuardia.Crea($"Guardia papale {i}", gruppo, tappe, guardie, combattimento, materiali, lucio, ostacoli,
                    livello, ritorno.SemeGuardie + i + 1, attrezzi);
            }
            return ritorno.GuardieRocca;
        }

        static void CreaLuoghi(Transform genitore, PostiMissioneRocca posti, Missione missione)
        {
            MissioniRitorno.Luogo(genitore, "Folla alla rocca", posti.Folla, MissioniDelGioco.FollaAllaRocca,
                MissioniRitorno.Raggio(missione, MissioniDelGioco.FollaAllaRocca));
            MissioniRitorno.Luogo(genitore, "Punto di fuga dai ruderi", posti.PuntoDiFuga, MissioniDelGioco.PuntoFugaRocca,
                MissioniRitorno.Raggio(missione, MissioniDelGioco.PuntoFugaRocca));
        }

        static void CreaNerina(Transform genitore, PostiMissioneRocca posti, Missione missione,
            FigureMissione.Materiali materiali, int livello, GestoreMissione gestore, RegistaDialoghi regista)
        {
            var go = new GameObject("Nerina sul tetto");
            go.transform.SetParent(genitore, false);
            go.transform.position = posti.Nerina;
            go.transform.rotation = Quaternion.Euler(0f, MissioniRitorno.Imbardata(posti.Nerina, posti.PuntoDiFuga), 0f);
            FigureMissione.Nerina(go.transform, materiali);
            go.AddComponent<LuogoMissione>().Imposta(MissioniDelGioco.Nerina,
                MissioniRitorno.Raggio(missione, MissioniDelGioco.Nerina));
            var parla = go.AddComponent<ParlaCon>();
            parla.Imposta(MissioniDelGioco.Nerina, MissioniDelGioco.DialogoNerinaRitornoRocca, RaggioParlaNerina, gestore, regista);
            LivelliFisici.ImpostaRicorsivo(go, livello);
        }
    }
}
