using System.Globalization;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le foto della missione 7 per la prova <c>ritorno-foto</c>. La 01 e la 03 usano la telecamera di gioco; le altre una
    /// camera messa a mano (5 m di lato nel duello, 25 m dalla facciata per la statua, 12 m dai ponteggi, dietro Lucio in
    /// cima, di tre quarti su Nerina), perché da dietro le spalle di Lucio si finiva dentro il muro o nel buio.
    /// </summary>
    public static partial class ProvaMissione
    {
        const int FotoRitornoTotali = 8;
        const float AttesaFotoRitorno = 0.5f;
        /// <summary>La prima foto aspetta che la scena e il pannello abbiano disegnato (la 01 usciva bianca).</summary>
        const float AttesaInizialeFotoRitorno = 1.6f;
        const int FotogrammiMinimiFoto = 8;
        const float DistanzaFotoDuello = 3.6f;
        /// <summary>La camera della statua: 25 m dalla facciata di San Petronio, all'altezza di 3 m.</summary>
        const float DistanzaFotoCaduta = 25f;
        const float AltezzaFotoCaduta = 3f;
        /// <summary>Campo della statua: deve entrare tutta la facciata dal bronzo al punto d'impatto.</summary>
        const float CampoFotoStatua = 45f;
        /// <summary>La camera della statua mira a questa quota: statua e punto d'impatto restano tutti e due in quadro.</summary>
        const float AltezzaMiraFotoStatua = 9f;
        /// <summary>Quanto si aspetta il dialogo della caduta prima di farla partire a mano.</summary>
        const float AttesaAvvioCaduta = 40f;
        /// <summary>Quanto la camera sta di lato ai due che si guardano (duello, Nerina).</summary>
        const float DistanzaLatoFoto = 5f;
        /// <summary>Quanto la camera del duello si scosta dalla linea folla-Ferracane (gradi).</summary>
        const float AngoloFotoDuello = 45f;
        const float DistanzaLatoNerina = 3.5f;
        /// <summary>La camera dei ponteggi: 12 m fuori dalla facciata, con Lucio appeso a metà salita.</summary>
        const float DistanzaFotoPonteggi = 12f;
        /// <summary>In cima la camera sta 4 m dietro Lucio, sul piano dei ponteggi.</summary>
        const float DistanzaDietroCima = 4f;
        const float ScostamentoDietroCima = 1.8f;
        /// <summary>In cima la camera sta poco sopra il piano: così Torrani si stacca dai tetti.</summary>
        const float AltezzaFotoCima = 1.2f;
        const float AltezzaOcchiFoto = 1.7f;
        /// <summary>Una camera più alta per il duello e per Nerina: le rovine e il portico altrimenti tagliano le figure.</summary>
        const float AltezzaOcchiLaterale = 2.6f;
        /// <summary>Quanto la camera dei ponteggi si scosta lungo la facciata: davanti al portale il fondo è nero.</summary>
        const float ScostamentoFotoPonteggi = 4f;
        /// <summary>L'alto della piazza (08): quanti metri sopra e quanto indietro dalla facciata.</summary>
        const float AltezzaFotoDallAlto = 38f;
        const float IndietroFotoDallAlto = 12f;
        /// <summary>La telecamera si muove nel suo Update: dopo il teletrasporto serve un fotogramma prima dello scatto.</summary>
        const float AttesaAssestamentoFoto = 0.25f;
        const string NomeFotoDuello = "02-duello-ferracane";
        const string NomeFotoCaduta = "04-statua-che-cade";
        const string NomeFotoPonteggi = "05-ponteggi";
        const string NomeFotoCima = "06-cima-torrani";
        const string NomeFotoNerina = "07-nerina";

        static int fotoRitorno;
        static float tempoFotoRitorno = -1f;
        static bool orarioFotoRitorno;
        static bool attivataStatuaRitorno;
        static int fotogrammaInizioFoto;
        static float inizioFotoRitorno;
        static bool passaggioFotoRitorno;
        static bool cadutaFotoAvviata;
        static float inizioCadutaFoto;
        static float inizioAttesaCadutaFoto = -1f;
        static Vector3 centroStatuaFoto;
        static bool climbFotoAvviato;
        static bool climbFotoAssestata;
        static float inizioClimbFoto;
        static float prossimoSaltoFoto;
        static bool avvicinatoCimaFoto;
        static bool avvicinatoNerinaFoto;
        static bool fotoPreparata;

        /// <summary>Otto foto con l'HUD: rovine e folla, duello, piazza, statua che cade, ponteggi, cima, Nerina, dall'alto.</summary>
        static void EseguiRitornoFoto(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            PreparaRitorno(lucio);
            // Nella parte B il dialogo della caduta si manda avanti come farebbe il giocatore: è lui a staccare la statua.
            if (passaggioFotoRitorno) GuidaDialogoRitorno(t, gestore);
            if (!orarioFotoRitorno)
            {
                orarioFotoRitorno = true;
                inizioFotoRitorno = t;
                fotogrammaInizioFoto = Time.frameCount;
                tempoFotoRitorno = t;
                var ciclo = Object.FindAnyObjectByType<CicloGiornoNotte>();
                if (ciclo != null) ciclo.PortaAllOra(13f, true);
                return;
            }
            // La prima foto aspetta scena e pannello: prima rendevano zero pixel.
            if (fotoRitorno == 0 && (t - inizioFotoRitorno < AttesaInizialeFotoRitorno ||
                                     Time.frameCount - fotogrammaInizioFoto < FotogrammiMinimiFoto)) return;
            if (fotoRitorno == 2 && !passaggioFotoRitorno)
            {
                PassaAllaStatuaRitorno();
                tempoFotoRitorno = t;
                return;
            }
            if (fotoRitorno == 3)
            {
                EseguiFotoCaduta(t, lucio);
                return;
            }
            if (fotoRitorno == 4)
            {
                if (!EseguiFotoPonteggi(t, lucio, gestore)) return;
                fotoRitorno++;
                fotoPreparata = false;
                return;
            }
            if (t - tempoFotoRitorno < AttesaFotoRitorno || fotoRitorno >= FotoRitornoTotali) return;
            switch (fotoRitorno)
            {
                case 0:
                    if (!fotoPreparata)
                    {
                        if (follaRocca != null)
                        {
                            var centro = follaRocca.Posizione;
                            var verso = ferracane != null
                                ? Piatto(centro - ferracane.transform.position)
                                : capopopoloRocca != null ? Piatto(centro - capopopoloRocca.Posizione) : Vector3.forward;
                            var piedi = centro + verso * 5f;
                            Porta(lucio, new Vector3(piedi.x, centro.y, piedi.z), Imbardata(piedi, centro));
                            Orienta(lucio, centro + Vector3.up * 1.2f, 10f);
                        }
                        fotoPreparata = true;
                        tempoFotoRitorno = t;
                        return;
                    }
                    if (t - tempoFotoRitorno < AttesaAssestamentoFoto) return;
                    ScattaFotoRitorno("01-rovine-folla");
                    break;
                case 1:
                    if (!fotoPreparata)
                    {
                        var guardia = ferracane != null ? ferracane.GetComponent<Guardia>() : null;
                        if (guardia != null)
                        {
                            var versoFolla = follaRocca != null
                                ? Piatto(follaRocca.Posizione - guardia.transform.position)
                                : Vector3.forward;
                            var piedi = guardia.transform.position + Piatto(versoFolla).normalized * DistanzaFotoDuello;
                            Porta(lucio, new Vector3(piedi.x, guardia.transform.position.y, piedi.z),
                                Imbardata(piedi, guardia.transform.position));
                            if (lucio.Telecamera != null) lucio.Telecamera.Orienta(Imbardata(piedi, guardia.transform.position));
                        }
                        fotoPreparata = true;
                        tempoFotoRitorno = t;
                        return;
                    }
                    if (t - tempoFotoRitorno < AttesaAssestamentoFoto) return;
                    ScattaDuelloRitorno(lucio);
                    break;
                case 2:
                    if (!fotoPreparata)
                    {
                        if (piazzaPiena != null)
                        {
                            Porta(lucio, piazzaPiena.Posizione);
                            Orienta(lucio, cadutaStatua != null ? cadutaStatua.Posizione + Vector3.up * 8f : piazzaPiena.Posizione, 15f);
                        }
                        RinfrescaHudFoto();
                        fotoPreparata = true;
                        tempoFotoRitorno = t;
                        return;
                    }
                    if (t - tempoFotoRitorno < AttesaAssestamentoFoto) return;
                    ScattaFotoRitorno("03-piazza-piena");
                    break;
                case 5:
                    if (!EseguiFotoCima(t, lucio)) return;
                    break;
                case 6:
                    if (!EseguiFotoNerina(t, lucio)) return;
                    break;
                default:
                    if (!fotoPreparata)
                    {
                        if (piazzaPiena != null) Porta(lucio, piazzaPiena.Posizione);
                        fotoPreparata = true;
                        tempoFotoRitorno = t;
                        return;
                    }
                    if (t - tempoFotoRitorno < AttesaAssestamentoFoto) return;
                    ScattaDallAltoRitorno();
                    break;
            }
            fotoRitorno++;
            fotoPreparata = false;
        }

        /// <summary>
        /// La statua a metà caduta, dall'asse della facciata: 25 m fuori e 3 m d'altezza, mirando a 9 m perché si vedano il
        /// bronzo e il punto d'impatto. Prima Lucio resta nel raggio dell'Ascolta, così il dialogo parte da solo e la statua
        /// casca per davvero; poi si scosta dietro la camera, fuori di quadro.
        /// </summary>
        static void EseguiFotoCaduta(float t, ControlloreLucio lucio)
        {
            var caduta = cadutaStatua != null ? cadutaStatua.Posizione : lucio.transform.position;
            var fuori = VersoLaPiazza();
            if (!cadutaFotoAvviata)
            {
                if (inizioAttesaCadutaFoto < 0f) inizioAttesaCadutaFoto = t;
                // Dentro il raggio dell'Ascolta della caduta: il dialogo parte da solo e alla fine stacca la statua.
                var piedi = caduta + fuori * DistanzaDallaCaduta;
                if (InPianta(lucio.transform.position, piedi) > 1f)
                    Porta(lucio, new Vector3(piedi.x, caduta.y, piedi.z), Imbardata(piedi, caduta));
                var scaduta = t - inizioAttesaCadutaFoto > AttesaAvvioCaduta;
                if (statua == null || (!statua.CadutaAvviata && !scaduta)) return;
                cadutaFotoAvviata = true;
                centroStatuaFoto = statua != null ? statua.transform.position : caduta;
                if (statua != null && !statua.CadutaAvviata) statua.AvviaCaduta();
                // Lucio esce di quadro: dietro la camera della statua, se no passa davanti alla facciata.
                var dietro = caduta + fuori * (DistanzaFotoCaduta + 3f);
                Porta(lucio, new Vector3(dietro.x, caduta.y, dietro.z), Imbardata(dietro, caduta));
                return;
            }
            if (statua == null)
            {
                ScattaCadutaRitorno();
                fotoRitorno++;
                return;
            }
            if (statua.Fase == FaseCadutaStatua.Caduta && inizioCadutaFoto < 0f) inizioCadutaFoto = t;
            var meta = configRitorno != null ? configRitorno.CadutaStatua * 0.5f : 0.9f;
            if (!statua.ATerra && (inizioCadutaFoto < 0f || t - inizioCadutaFoto < meta)) return;
            ScattaCadutaRitorno();
            fotoRitorno++;
        }

        /// <summary>
        /// I ponteggi interi, dopo l'impatto: la statua è a terra, il dialogo è finito e l'HUD mostra l'obiettivo dei ponteggi;
        /// Lucio sale davvero sugli appigli e la camera lo prende appeso a metà facciata.
        /// </summary>
        static bool EseguiFotoPonteggi(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (statua != null && !statua.ATerra) return false;
            if (gestore.IndiceObiettivo < IndicePonteggi) return false;
            if (!climbFotoAvviato)
            {
                climbFotoAvviato = true;
                inizioClimbFoto = t;
                // Il messaggio dell'Ascolta appena chiusa resterebbe scritto nel riquadro della missione.
                Object.FindAnyObjectByType<HudLucio>()?.MostraMessaggioMissione("", 0f);
                RinfrescaHudFoto();
                var ponteggi = GameObject.Find(NomePonteggi);
                var appigli = ponteggi != null
                    ? ponteggi.GetComponentsInChildren<Appiglio>()
                    : Object.FindObjectsByType<Appiglio>(FindObjectsSortMode.None);
                var primo = appigli.OrderBy(a => a.transform.position.y).FirstOrDefault();
                if (primo == null)
                {
                    ScattaFotoRitorno(NomeFotoPonteggi);
                    return true;
                }
                var presa = primo.Presa;
                var piedi = presa.Centro + presa.Normale * DistanzaDalPernoPonteggi;
                var suolo = piedi + Vector3.up * 3f;
                if (Physics.Raycast(suolo, Vector3.down, out var colpito, 8f, ~0, QueryTriggerInteraction.Ignore))
                    piedi.y = colpito.point.y + 0.05f;
                Porta(lucio, piedi, Imbardata(piedi, presa.Centro));
                premiAvanti = true;
                premiSalto = true;
                prossimoSaltoFoto = t + 0.8f;
                return false;
            }
            premiAvanti = true;
            if ((lucio.StatoArrampicata == StatoArrampicata.Aggrappato || lucio.ATerra) && t >= prossimoSaltoFoto)
            {
                prossimoSaltoFoto = t + 0.7f;
                premiSalto = true;
            }
            var cima = cimaPonteggi != null ? cimaPonteggi.Posizione.y : 12f;
            if (lucio.transform.position.y < cima * 0.5f && t - inizioClimbFoto < 9f) return false;
            // Appeso a metà: se in quel momento sta saltando si aspetta la presa, ma non per sempre.
            if (lucio.StatoArrampicata != StatoArrampicata.Aggrappato && t - inizioClimbFoto < 14f) return false;
            premiAvanti = false;
            if (!climbFotoAssestata)
            {
                climbFotoAssestata = true;
                tempoFotoRitorno = t;
                return false;
            }
            if (t - tempoFotoRitorno < AttesaAssestamentoFoto) return false;
            ScattaPonteggiRitorno(lucio);
            return true;
        }

        static bool EseguiFotoCima(float t, ControlloreLucio lucio)
        {
            if (!avvicinatoCimaFoto)
            {
                avvicinatoCimaFoto = true;
                if (cimaPonteggi != null)
                {
                    Porta(lucio, cimaPonteggi.Posizione + Vector3.up * 0.1f,
                        Imbardata(cimaPonteggi.Posizione, torrani != null ? torrani.transform.position : cimaPonteggi.Posizione));
                }
                tempoFotoRitorno = t;
                return false;
            }
            if (t - tempoFotoRitorno < AttesaAssestamentoFoto) return false;
            ScattaCimaRitorno(lucio);
            return true;
        }

        static bool EseguiFotoNerina(float t, ControlloreLucio lucio)
        {
            if (!avvicinatoNerinaFoto)
            {
                avvicinatoNerinaFoto = true;
                if (nerinaStatua != null)
                {
                    var piedi = nerinaStatua.Posizione + Piatto(lucio.transform.position - nerinaStatua.Posizione) * 2.6f;
                    Porta(lucio, new Vector3(piedi.x, nerinaStatua.Posizione.y, piedi.z),
                        Imbardata(piedi, nerinaStatua.Posizione));
                    if (lucio.Telecamera != null)
                    {
                        // Di tre quarti: la telecamera non sta sulla linea Lucio-Nerina.
                        var imbardata = Imbardata(lucio.transform.position, nerinaStatua.Posizione) + 55f;
                        lucio.Telecamera.Orienta(imbardata, 18f);
                    }
                }
                tempoFotoRitorno = t;
                return false;
            }
            if (t - tempoFotoRitorno < AttesaAssestamentoFoto) return false;
            ScattaNerinaRitorno(lucio);
            return true;
        }

        /// <summary>La prova delle foto parte dalla 7A: si spegne e si accende la parte B, con il suo HUD.</summary>
        static void PassaAllaStatuaRitorno()
        {
            passaggioFotoRitorno = true;
            var rocca = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(t => t.name == NomeRadiceRocca);
            if (rocca != null && rocca.gameObject.activeSelf) rocca.gameObject.SetActive(false);
            AttivaLaStatuaRitorno();
            RinfrescaHudFoto();
            // Il messaggio "Obiettivo completato" della 7A ha il tempo non scalato e qui la scena non si ricarica (in gioco
            // la ricarica rifà l'HUD): senza spegnerlo resta scritto nel riquadro della 7B per tutte le foto.
            Object.FindAnyObjectByType<HudLucio>()?.MostraMessaggioMissione("", 0f);
            // Il dialogo della caduta serve: è la sua conclusione a staccare la statua e a chiudere l'obiettivo.
            regista = Object.FindAnyObjectByType<RegistaDialoghi>();
        }

        /// <summary>Accende la radice della parte B e cerca i suoi riferimenti.</summary>
        static void AttivaLaStatuaRitorno()
        {
            if (attivataStatuaRitorno) return;
            attivataStatuaRitorno = true;
            if (piazzaPiena != null) return;
            var radice = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(t => t.name == NomeRadiceStatua);
            if (radice != null && !radice.gameObject.activeSelf) radice.gameObject.SetActive(true);
            piazzaPiena = Luogo(MissioniDelGioco.PiazzaPiena);
            cadutaStatua = Luogo(MissioniDelGioco.CadutaDellaStatua);
            cimaPonteggi = Luogo(MissioniDelGioco.CimaDeiPonteggi);
            fugaStatua = Luogo(MissioniDelGioco.PuntoFugaStatua);
            nerinaStatua = piazzaPiena != null
                ? LuogoPiuVicino(MissioniDelGioco.Nerina, piazzaPiena.Posizione)
                : Luogo(MissioniDelGioco.Nerina);
            statua = Object.FindAnyObjectByType<StatuaCheCade>();
            torraniBersaglio = Object.FindObjectsByType<BersaglioGuardia>(FindObjectsSortMode.None)
                .FirstOrDefault(b => b.Id == MissioniDelGioco.TorraniDeiPonteggi);
            torrani = torraniBersaglio != null ? torraniBersaglio.Guardia : null;
            righe.Add($"foto: parte B accesa, piazza {piazzaPiena != null}, statua {statua != null}, Torrani {torrani != null}");
        }

        static void RinfrescaHudFoto()
        {
            foreach (var gestore in Object.FindObjectsByType<GestoreMissione>(FindObjectsSortMode.None))
                if (gestore != null && gestore.isActiveAndEnabled) gestore.RinfrescaHud();
        }

        /// <summary>Il duello visto di lato: la camera sta 5 m fuori dalla linea tra Lucio e Ferracane, all'altezza degli occhi.</summary>
        static void ScattaDuelloRitorno(ControlloreLucio lucio)
        {
            var guardia = ferracane != null ? ferracane.GetComponent<Guardia>() : null;
            if (guardia == null)
            {
                ScattaFotoRitorno(NomeFotoDuello);
                return;
            }
            var a = lucio.transform.position;
            var b = guardia.transform.position;
            var centro = (a + b) * 0.5f;
            // Di lato ma girata verso la folla: la perpendicolare secca cade dentro i ruderi (che sono facce da vedere, senza
            // collider, e a 1,7 m tagliavano le due figure a metà). Verso la folla il terreno è libero.
            var versoFolla = follaRocca != null ? Piatto(follaRocca.Posizione - centro) : Vector3.forward;
            var direzione = Quaternion.AngleAxis(AngoloFotoDuello, Vector3.up) * versoFolla;
            var occhi = centro + direzione * DistanzaLatoFoto + Vector3.up * AltezzaOcchiFoto;
            righe.Add($"foto {NomeFotoDuello}: camera {F(occhi)}, Lucio {F(a)}, Ferracane {F(b)}");
            ScattaDaCameraRitorno(NomeFotoDuello, occhi, centro + Vector3.up * 1.1f);
        }

        /// <summary>La statua a metà caduta, sull'asse della facciata: 25 m fuori, 3 m d'altezza, mirando a 9 m.</summary>
        static void ScattaCadutaRitorno()
        {
            var centro = centroStatuaFoto;
            if (centro.sqrMagnitude < 1e-4f) centro = cadutaStatua != null ? cadutaStatua.Posizione : Vector3.zero;
            var fuori = VersoLaPiazza();
            var occhi = new Vector3(centro.x, AltezzaFotoCaduta, centro.z) + fuori * DistanzaFotoCaduta;
            var mira = new Vector3(centro.x, AltezzaMiraFotoStatua, centro.z);
            righe.Add($"foto {NomeFotoCaduta}: camera {F(occhi)}, base {F(centro)}, " +
                      $"cima {(statua != null ? F(statua.Cima) : "-")}, angolo {(statua != null ? statua.Angolo : 0f):0}, " +
                      $"fase {(statua != null ? statua.Fase.ToString() : "-")}");
            ScattaDaCameraRitorno(NomeFotoCaduta, occhi, mira, CampoFotoStatua);
        }

        /// <summary>I ponteggi da 12 m: Lucio appeso a metà, la facciata dietro di lui.</summary>
        static void ScattaPonteggiRitorno(ControlloreLucio lucio)
        {
            var fuori = VersoLaPiazza();
            var destra = Vector3.Cross(Vector3.up, fuori).normalized;
            var occhi = lucio.transform.position + fuori * DistanzaFotoPonteggi +
                        destra * ScostamentoFotoPonteggi + Vector3.up * AltezzaOcchiFoto;
            righe.Add($"foto {NomeFotoPonteggi}: camera {F(occhi)}, Lucio {F(lucio.transform.position)} a {lucio.transform.position.y:0.0} m");
            ScattaDaCameraRitorno(NomeFotoPonteggi, occhi, lucio.transform.position + Vector3.up * 0.4f);
        }

        /// <summary>In cima: 4 m dietro Lucio sul piano dei ponteggi, con Torrani davanti a lui.</summary>
        static void ScattaCimaRitorno(ControlloreLucio lucio)
        {
            var verso = torrani != null ? Piatto(torrani.transform.position - lucio.transform.position) : Vector3.forward;
            // Un filo di fianco: sulla linea tra i due Torrani finiva dietro la schiena di Lucio.
            var destra = Vector3.Cross(Vector3.up, verso).normalized;
            var occhi = lucio.transform.position - verso * DistanzaDietroCima + destra * ScostamentoDietroCima;
            occhi.y = lucio.transform.position.y + AltezzaFotoCima;
            // Si mira alla testa di Torrani: bassa, la figura si stacca dai tetti invece di perdersi nel muro scuro.
            var mira = torrani != null ? torrani.transform.position + Vector3.up * 1.7f : lucio.transform.position + Vector3.up * 1f;
            righe.Add($"foto {NomeFotoCima}: camera {F(occhi)}, Lucio {F(lucio.transform.position)}, " +
                      $"Torrani {(torrani != null ? F(torrani.transform.position) : "assente")}");
            ScattaDaCameraRitorno(NomeFotoCima, occhi, mira);
        }

        /// <summary>Lucio e Nerina di tre quarti: la camera sta di lato alla linea tra i due.</summary>
        static void ScattaNerinaRitorno(ControlloreLucio lucio)
        {
            if (nerinaStatua == null)
            {
                ScattaFotoRitorno(NomeFotoNerina);
                return;
            }
            var a = lucio.transform.position;
            var b = nerinaStatua.Posizione;
            var centro = (a + b) * 0.5f;
            var occhi = PostoCamera(centro, Piatto(b - a), DistanzaLatoNerina, AltezzaOcchiLaterale, a, b);
            righe.Add($"foto {NomeFotoNerina}: camera {F(occhi)}, Lucio {F(a)}, Nerina {F(b)}");
            ScattaDaCameraRitorno(NomeFotoNerina, occhi, centro + Vector3.up * 1.1f);
        }

        /// <summary>La foto dall'alto: la piazza piena e la facciata di San Petronio, sopra i tetti dei ponteggi.</summary>
        static void ScattaDallAltoRitorno()
        {
            var centro = piazzaPiena != null ? piazzaPiena.Posizione : Vector3.zero;
            var occhi = centro - VersoLaPiazza() * IndietroFotoDallAlto + Vector3.up * AltezzaFotoDallAlto;
            righe.Add($"foto 08-dallalto: camera {F(occhi)}, piazza {F(centro)}");
            ScattaDaCameraRitorno("08-dallalto", occhi, centro);
        }

        /// <summary>
        /// Dove mettere la camera perché si vedano tutti e due: si provano le direzioni attorno alla coppia (partendo dalla
        /// perpendicolare) e resta quella con più linee di vista libere su gambe, busto e testa. Tra le rovine della rocca e
        /// sui tetti un muro o un camino tagliava una delle due figure a metà.
        /// </summary>
        static Vector3 PostoCamera(Vector3 centro, Vector3 asse, float distanza, float altezza, Vector3 primo, Vector3 secondo)
        {
            if (asse.sqrMagnitude < 1e-4f) asse = Vector3.forward;
            var lato = Vector3.Cross(Vector3.up, asse).normalized;
            var base_ = new Vector3(centro.x, Mathf.Min(primo.y, secondo.y), centro.z);
            var migliore = lato;
            var punteggioMigliore = -1;
            for (var i = 0; i < 24; i++)
            {
                var direzione = Quaternion.AngleAxis(i * 15f, Vector3.up) * lato;
                var occhi = base_ + direzione * distanza + Vector3.up * altezza;
                var punteggio = 0;
                var peggiore = QuoteDelCorpo.Length;
                foreach (var figura in new[] { primo, secondo })
                {
                    var libere = 0;
                    foreach (var quota in QuoteDelCorpo)
                        if (LineaDiVistaLibera(occhi, figura + Vector3.up * quota)) libere++;
                    punteggio += libere;
                    peggiore = Mathf.Min(peggiore, libere);
                }
                // Conta prima chi si vede peggio: se una delle due figure sparisce dietro un muro la foto non va.
                punteggio += peggiore * 10;
                if (!Physics.CheckSphere(occhi, 0.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) punteggio++;
                if (punteggio > punteggioMigliore)
                {
                    punteggioMigliore = punteggio;
                    migliore = direzione;
                }
            }
            return base_ + migliore * distanza + Vector3.up * altezza;
        }

        static readonly float[] QuoteDelCorpo = { 0.4f, 1f, 1.5f };

        static bool LineaDiVistaLibera(Vector3 a, Vector3 b) =>
            !Physics.Linecast(a, b, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        /// <summary>La direzione che va dalla facciata di San Petronio verso la piazza.</summary>
        static Vector3 VersoLaPiazza()
        {
            var caduta = cadutaStatua != null ? cadutaStatua.Posizione : Vector3.zero;
            var cima = cimaPonteggi != null ? cimaPonteggi.Posizione : caduta;
            var fuori = Piatto(caduta - cima);
            if (fuori.sqrMagnitude < 1e-4f) fuori = Piatto(piazzaPiena != null ? piazzaPiena.Posizione - caduta : Vector3.forward);
            return fuori;
        }

        /// <summary>Una camera di foto staccata, con cielo e strati della telecamera di gioco; la spegne e la muove a mano.</summary>
        static Camera CameraDiFotoRitorno(Vector3 occhi, Vector3 mira, float campo)
        {
            var go = new GameObject("Telecamera foto del ritorno");
            var camera = go.AddComponent<Camera>();
            camera.fieldOfView = campo;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 1500f;
            if (Camera.main != null)
            {
                camera.clearFlags = Camera.main.clearFlags;
                camera.backgroundColor = Camera.main.backgroundColor;
                camera.cullingMask = Camera.main.cullingMask;
            }
            camera.enabled = false;
            var avanti = mira - occhi;
            go.transform.SetPositionAndRotation(occhi,
                avanti.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(avanti.normalized, Vector3.up) : Quaternion.identity);
            return camera;
        }

        /// <summary>La foto con l'HUD da una camera messa a mano: il gioco rende in quella, poi il pannello si unisce.</summary>
        static void ScattaDaCameraRitorno(string nome, Vector3 occhi, Vector3 mira, float campo = 55f)
        {
            var camera = CameraDiFotoRitorno(occhi, mira, campo);
            righe.Add(ProvaGuardie.FotografiaHudDaCamera($"ritorno-{nome}", fotoRitorno + 1, camera));
            Object.Destroy(camera.gameObject);
        }

        static void Orienta(ControlloreLucio lucio, Vector3 punto, float beccheggio)
        {
            var verso = Piatto(punto - lucio.transform.position);
            if (verso.sqrMagnitude < 1e-4f) return;
            lucio.Telecamera?.Orienta(Imbardata(Vector3.zero, verso), beccheggio);
        }

        static void Orienta(ControlloreLucio lucio, Vector3 punto)
        {
            var verso = Piatto(punto - lucio.transform.position);
            if (verso.sqrMagnitude < 1e-4f) return;
            if (lucio.Telecamera != null) lucio.Telecamera.Orienta(Imbardata(Vector3.zero, verso));
        }

        static void ScattaFotoRitorno(string nome)
        {
            var hud = Object.FindAnyObjectByType<HudLucio>();
            righe.Add($"hud missione: {(hud != null ? hud.MissioneMostrata : "assente")} | " +
                      $"disegnato {(hud != null ? hud.MissioneDisegnata : "assente")}");
            righe.Add(ProvaGuardie.FotografiaHudProva($"ritorno-{nome}", fotoRitorno + 1));
        }
    }
}
