using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le prove in Play mode della missione 7 "Il ritorno": il duello di Ferracane tra le rovine, la caduta della statua di
    /// Giulio II, la salita vera sui ponteggi fino a Torrani, il salvataggio all'obiettivo dei ponteggi e i due passaggi
    /// (missione 6 → 7A, 7A → 7B), più le foto delle due parti.
    /// </summary>
    public static partial class ProvaMissione
    {
        const string RitornoRocca = "ritorno-rocca";
        const string RitornoFurtivoRifiutato = "ritorno-furtivo-rifiutato";
        const string RitornoSconfitta = "ritorno-sconfitta";
        const string RitornoStatua = "ritorno-statua";
        const string RitornoSalvataggio = "ritorno-salvataggio";
        const string PassaggioRitorno = "passaggio-ritorno";
        const string RitornoFoto = "ritorno-foto";
        const string IdRitornoRocca = "il-ritorno-rocca";
        const string IdRitornoStatua = "il-ritorno-statua";

        const int IndiceFollaRocca = 0;
        const int IndiceAscoltaRocca = 1;
        const int IndiceFerracaneRocca = 2;
        const int IndiceFugaRocca = 3;
        const int IndiceNerinaRocca = 4;
        const int IndicePiazzaStatua = 0;
        const int IndiceCadutaStatua = 1;
        const int IndicePonteggi = 2;
        const int IndiceTorraniStatua = 3;
        const int IndiceFugaStatua = 4;
        const int IndiceNerinaStatua = 5;

        const string NomeRadiceRocca = "Missione: Il ritorno, la rocca";
        const string NomeRadiceStatua = "Missione: Il ritorno, la statua";
        const string NomePonteggi = "Ponteggi di San Petronio";
        const float DistanzaDalPernoPonteggi = 0.35f;
        const float PassoDeiSaltiPonteggi = 0.5f;
        const float RaggioDelLuogoStatua = 11f;
        const float DistanzaDallaCaduta = 8f;
        /// <summary>Ogni quanto il registro segna la quota della cima mentre la statua casca.</summary>
        const float PassoRegistroCaduta = 0.25f;
        static LuogoMissione follaRocca;
        static LuogoMissione capopopoloRocca;
        static LuogoMissione fugaRocca;
        static LuogoMissione nerinaRocca;
        static LuogoMissione piazzaPiena;
        static LuogoMissione cadutaStatua;
        static LuogoMissione cimaPonteggi;
        static LuogoMissione fugaStatua;
        static LuogoMissione nerinaStatua;
        static DuellanteFerracane ferracane;
        static StatuaCheCade statua;
        static Guardia torrani;
        static BersaglioGuardia torraniBersaglio;
        static AvvioMissione avvioRitorno;
        static bool preparatoRitorno;

        static bool duelloAvviatoRitorno;
        static bool duelloVintoRitorno;
        static bool vittoriaRoccaRitorno;
        static bool scenaRicaricataRitorno;
        static int parateRitorno;
        static int bloccatiRitorno;
        static int furtiviRitorno;
        static int attacchiPrimaRitorno;
        static int bloccatiPrimaRitorno;
        static float prossimaParataRitorno;
        static float prossimoAttaccoRitorno;
        static float prossimoSaltoDialogoRitorno;

        static bool furtivoRifiutatoRitorno;
        static bool furtivoControllatoRitorno;
        static bool torraniAvvicinatoRitorno;
        static bool attaccoGuardiaRitorno;
        static float prossimoTastoRitorno;

        static bool cadutaAvviataRitorno;
        static bool impattoRitorno;
        static float prossimoRegistroCadutaRitorno;
        static int popolaniViciniRitorno = -1;
        static bool climbIniziatoRitorno;
        static bool salitaFattaRitorno;
        static bool torraniCadutoRitorno;
        static float prossimoSaltoPonteggiRitorno;

        static int fasePassaggioRitorno;
        static int avvioPrimaPassaggioRitorno;
        static bool passaggioARoccaRitorno;
        static string idRipresoPassaggioRitorno = "";

        static bool faseRitorno;
        static int indiceRipresoRitorno = -1;
        static float inizioCadutaRitorno = -1f;

        static ConfigRitorno configRitorno;

        static bool EUnaRitornoRocca(string prova) =>
            prova is RitornoRocca or RitornoFurtivoRifiutato or RitornoSconfitta;

        static bool EUnaRitornoStatua(string prova) => prova is RitornoStatua or RitornoSalvataggio;

        static bool EUnaRitorno(string prova) =>
            EUnaRitornoRocca(prova) || EUnaRitornoStatua(prova) || prova == RitornoFoto;

        static bool EUnPassaggioRitorno(string prova) => prova == PassaggioRitorno;

        static bool EUnSalvataggioRitorno(string prova) =>
            prova == RitornoSalvataggio || prova == PassaggioRitorno;

        /// <summary>Riferimenti delle due parti e costanti; una volta per prova.</summary>
        static void PreparaRitorno(ControlloreLucio lucio)
        {
            if (preparatoRitorno) return;
            preparatoRitorno = true;
            configRitorno = configRitorno != null ? configRitorno : AssetGenerati.Configurazione<ConfigRitorno>("ConfigRitorno");
            follaRocca = Luogo(MissioniDelGioco.FollaAllaRocca);
            capopopoloRocca = Luogo(MissioniDelGioco.CapopopoloRocca);
            fugaRocca = Luogo(MissioniDelGioco.PuntoFugaRocca);
            nerinaRocca = follaRocca != null
                ? LuogoPiuVicino(MissioniDelGioco.Nerina, follaRocca.Posizione)
                : Luogo(MissioniDelGioco.Nerina);
            piazzaPiena = Luogo(MissioniDelGioco.PiazzaPiena);
            cadutaStatua = Luogo(MissioniDelGioco.CadutaDellaStatua);
            cimaPonteggi = Luogo(MissioniDelGioco.CimaDeiPonteggi);
            fugaStatua = Luogo(MissioniDelGioco.PuntoFugaStatua);
            nerinaStatua = piazzaPiena != null
                ? LuogoPiuVicino(MissioniDelGioco.Nerina, piazzaPiena.Posizione)
                : Luogo(MissioniDelGioco.Nerina);
            ferracane = Object.FindObjectsByType<DuellanteFerracane>(FindObjectsSortMode.None).FirstOrDefault();
            statua = Object.FindAnyObjectByType<StatuaCheCade>();
            torraniBersaglio = Object.FindObjectsByType<BersaglioGuardia>(FindObjectsSortMode.None)
                .FirstOrDefault(b => b.Id == MissioniDelGioco.TorraniDeiPonteggi);
            torrani = torraniBersaglio != null && torraniBersaglio.Guardia != null
                ? torraniBersaglio.Guardia
                : Guardia.Attive.FirstOrDefault(g => g != null && g.name.Contains("Torrani", StringComparison.Ordinal));
            avvioRitorno = Object.FindAnyObjectByType<AvvioMissione>();
            righe.Add(string.Format(CultureInfo.InvariantCulture,
                "missione 7: folla ({0}), capopopolo ({1}), Ferracane {2}, piazza ({3}), caduta ({4}), cima ({5}), " +
                "Torrani {6}, Nerina rocca ({7}), Nerina statua ({8})",
                follaRocca != null ? F(follaRocca.Posizione) : "-", capopopoloRocca != null ? F(capopopoloRocca.Posizione) : "-",
                ferracane != null ? F(ferracane.transform.position) : "-", piazzaPiena != null ? F(piazzaPiena.Posizione) : "-",
                cadutaStatua != null ? F(cadutaStatua.Posizione) : "-", cimaPonteggi != null ? F(cimaPonteggi.Posizione) : "-",
                torrani != null ? torrani.name : "-", nerinaRocca != null ? F(nerinaRocca.Posizione) : "-",
                nerinaStatua != null ? F(nerinaStatua.Posizione) : "-"));
        }

        static void AzzeraRitorno()
        {
            preparatoRitorno = false;
            duelloAvviatoRitorno = false;
            duelloVintoRitorno = false;
            vittoriaRoccaRitorno = false;
            scenaRicaricataRitorno = false;
            parateRitorno = 0;
            bloccatiRitorno = 0;
            furtiviRitorno = 0;
            attacchiPrimaRitorno = 0;
            bloccatiPrimaRitorno = 0;
            prossimaParataRitorno = 0f;
            prossimoAttaccoRitorno = 0f;
            prossimoSaltoDialogoRitorno = 0f;
            furtivoRifiutatoRitorno = false;
            furtivoControllatoRitorno = false;
            attaccoGuardiaRitorno = false;
            prossimoTastoRitorno = 0f;
            cadutaAvviataRitorno = false;
            impattoRitorno = false;
            prossimoRegistroCadutaRitorno = 0f;
            popolaniViciniRitorno = -1;
            climbIniziatoRitorno = false;
            salitaFattaRitorno = false;
            torraniCadutoRitorno = false;
            prossimoSaltoPonteggiRitorno = 0f;
            fasePassaggioRitorno = 0;
            avvioPrimaPassaggioRitorno = 0;
            passaggioARoccaRitorno = false;
            idRipresoPassaggioRitorno = "";
            faseRitorno = false;
            indiceRipresoRitorno = -1;
            fotoRitorno = 0;
            tempoFotoRitorno = -1f;
            orarioFotoRitorno = false;
            attivataStatuaRitorno = false;
            fotogrammaInizioFoto = 0;
            inizioFotoRitorno = -1f;
            passaggioFotoRitorno = false;
            cadutaFotoAvviata = false;
            inizioCadutaFoto = -1f;
            inizioAttesaCadutaFoto = -1f;
            centroStatuaFoto = Vector3.zero;
            climbFotoAvviato = false;
            climbFotoAssestata = false;
            inizioClimbFoto = -1f;
            prossimoSaltoFoto = 0f;
            avvicinatoCimaFoto = false;
            avvicinatoNerinaFoto = false;
            fotoPreparata = false;
            inizioCadutaRitorno = -1f;
            follaRocca = null;
            capopopoloRocca = null;
            fugaRocca = null;
            nerinaRocca = null;
            piazzaPiena = null;
            cadutaStatua = null;
            cimaPonteggi = null;
            fugaStatua = null;
            nerinaStatua = null;
            ferracane = null;
            statua = null;
            torrani = null;
            torraniBersaglio = null;
            avvioRitorno = null;
            s.TempoFoto = -1f;
        }

        /// <summary>La nuova scena dopo un passaggio: i riferimenti vecchi sono distrutti, si cercano di nuovo.</summary>
        static void DopoIlPassaggioRitorno()
        {
            preparatoRitorno = false;
            // Il regista della scena vecchia è distrutto: senza ritrovarlo la guida non preme E sui dialoghi.
            regista = Object.FindAnyObjectByType<RegistaDialoghi>();
            ferracane = null;
            statua = null;
            torrani = null;
            torraniBersaglio = null;
            cadutaAvviataRitorno = false;
            impattoRitorno = false;
            prossimoRegistroCadutaRitorno = 0f;
            popolaniViciniRitorno = -1;
            climbIniziatoRitorno = false;
            salitaFattaRitorno = false;
            torraniCadutoRitorno = false;
            duelloAvviatoRitorno = false;
            duelloVintoRitorno = false;
            vittoriaRoccaRitorno = false;
            prossimoSaltoPonteggiRitorno = 0f;
            furtivoControllatoRitorno = false;
            furtivoRifiutatoRitorno = false;
            attaccoGuardiaRitorno = false;
            prossimoTastoRitorno = 0f;
            torraniAvvicinatoRitorno = false;
        }

        /// <summary>E salta le battute; sull'obiettivo Parla preme E sulla figura; l'Ascolta parte da sola nel raggio.</summary>
        static void GuidaDialogoRitorno(float t, GestoreMissione gestore)
        {
            if (regista == null) return;
            if (regista.InCorso)
            {
                if (t < prossimoSaltoDialogoRitorno) return;
                prossimoSaltoDialogoRitorno = t + PassoTraBattute;
                var corrente = regista.Corrente;
                if (corrente.HasValue && corrente.Value.Scelte.Count > 0) premiUno = true;
                else premiE = true;
                return;
            }
            var obiettivo = gestore.ObiettivoCorrente;
            if (obiettivo == null || obiettivo.Tipo != TipoObiettivo.Parla || t < prossimoSaltoDialogoRitorno) return;
            prossimoSaltoDialogoRitorno = t + PassoTraBattute;
            premiE = true;
        }

        /// <summary>La parte A da capo a fine: folla, capopopolo, duello, fuga e Nerina.</summary>
        static void EseguiRitornoRocca(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            PreparaRitorno(lucio);
            GuidaDialogoRitorno(t, gestore);
            // La missione avanza nello stesso fotogramma in cui Ferracane cade: il duello si legge prima dello switch.
            RegistraDuelloRitorno(lucio);
            // Dopo la 7A la scena si ricarica sulla 7B: la vittoria va ricordata anche quando il gestore è quello nuovo.
            if (gestore.Stato == StatoMissione.Riuscita) vittoriaRoccaRitorno = true;
            switch (gestore.IndiceObiettivo)
            {
                case IndiceFollaRocca:
                    if (follaRocca != null) Porta(lucio, follaRocca.Posizione);
                    return;
                case IndiceAscoltaRocca:
                    if (capopopoloRocca != null)
                        Porta(lucio, capopopoloRocca.Posizione,
                            Imbardata(lucio.transform.position, capopopoloRocca.Posizione));
                    return;
                case IndiceFerracaneRocca:
                    EseguiDuelloRitorno(t, lucio);
                    return;
                case IndiceFugaRocca:
                    if (fugaRocca != null) Porta(lucio, fugaRocca.Posizione);
                    return;
                default:
                    if (nerinaRocca != null)
                    {
                        var piedi = nerinaRocca.Posizione + Piatto(lucio.transform.position - nerinaRocca.Posizione) * 1.2f;
                        Porta(lucio, new Vector3(piedi.x, nerinaRocca.Posizione.y, piedi.z),
                            Imbardata(piedi, nerinaRocca.Posizione));
                    }
                    return;
            }
        }

        static void GiraVersoRitorno(ControlloreLucio lucio, Vector3 bersaglio)
        {
            var imbardata = Imbardata(lucio.transform.position, bersaglio);
            if (lucio.Telecamera != null) lucio.Telecamera.Orienta(imbardata);
            lucio.Gira(imbardata);
        }

        static Vector3 Piatto(Vector3 direzione)
        {
            direzione.y = 0f;
            return direzione.sqrMagnitude > 1e-4f ? direzione.normalized : Vector3.forward;
        }

        /// <summary>Quando Ferracane cade, legge i contatori una volta sola, anche se l'obiettivo è già passato avanti.</summary>
        static void RegistraDuelloRitorno(ControlloreLucio lucio)
        {
            if (duelloVintoRitorno || ferracane == null) return;
            var guardia = ferracane.GetComponent<Guardia>();
            if (guardia == null || !guardia.Abbattuta) return;
            duelloVintoRitorno = true;
            var combattimento = lucio.GetComponent<CombattimentoLucio>();
            parateRitorno = combattimento != null ? combattimento.Parate : 0;
            bloccatiRitorno = combattimento != null ? combattimento.ColpiBloccati : 0;
            furtiviRitorno = combattimento != null ? combattimento.AttacchiFurtivi : 0;
            righe.Add(string.Format(CultureInfo.InvariantCulture,
                "Ferracane cade: contrattacchi {0}, parate di Lucio {1}, colpi parati da lui {2}, furtivi {3}, salute {4:0}",
                ferracane.Contrattacchi, parateRitorno, bloccatiRitorno, furtiviRitorno, lucio.SaluteAttuale));
        }

        /// <summary>
        /// Il duello: Lucio para i colpi a tempo (l'anticipo dell'arma delle guardie meno metà della finestra di parata) e
        /// contrattacca appena Ferracane si apre. Niente attacchi furtivi: il capitano li rifiuta.
        /// </summary>
        static void EseguiDuelloRitorno(float t, ControlloreLucio lucio)
        {
            if (ferracane == null) return;
            var guardia = ferracane.GetComponent<Guardia>();
            var combattimento = lucio.GetComponent<CombattimentoLucio>();
            if (guardia == null || combattimento == null) return;
            if (guardia.Abbattuta)
            {
                RegistraDuelloRitorno(lucio);
                return;
            }
            var distanza = InPianta(lucio.transform.position, guardia.transform.position);
            if (!duelloAvviatoRitorno || distanza > 3.2f)
            {
                duelloAvviatoRitorno = true;
                var avanti = Piatto(guardia.transform.forward);
                var piedi = guardia.transform.position + avanti * 2.2f;
                Porta(lucio, new Vector3(piedi.x, guardia.transform.position.y, piedi.z),
                    Imbardata(piedi, guardia.transform.position));
                if (lucio.Telecamera != null) lucio.Telecamera.Orienta(Imbardata(piedi, guardia.transform.position));
                // Si avvicina al capitano quel tanto che basta perché lo provochi a duello.
                foreach (var g in Guardia.Attive)
                    if (g != null && InPianta(g.transform.position, guardia.transform.position) < 12f &&
                        g != guardia)
                        g.Richiama(lucio.transform.position);
            }
            // Un attacco di guardia appena partito: la parata va data prima che il colpo arrivi.
            var attacchi = Guardia.Attive.Where(g => g != null && !g.Abbattuta).Sum(g => g.Attacchi);
            if (attacchi > attacchiPrimaRitorno)
            {
                attacchiPrimaRitorno = attacchi;
                var anticipo = combattimento.Config.ArmaGuardia.Anticipo;
                var finestra = combattimento.Config.Parametri(combattimento.Combattente.Arma).FinestraParata;
                prossimaParataRitorno = t + Mathf.Max(0.05f, anticipo - finestra * 0.5f);
            }
            if (ferracane.Aperto)
            {
                if (t >= prossimoAttaccoRitorno)
                {
                    prossimoAttaccoRitorno = t + 0.3f;
                    premiAttacco = true;
                }
                return;
            }
            if (t >= prossimaParataRitorno)
            {
                prossimaParataRitorno = t + 0.15f;
                premiParata = true;
            }
            if (lucio.SaluteAttuale <= 0f) return;
        }

        /// <summary>La parte B da capo a fine: piazza, caduta, ponteggi, Torrani, fuga e Nerina.</summary>
        static void EseguiRitornoStatua(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            PreparaRitorno(lucio);
            GuidaDialogoRitorno(t, gestore);
            AggiornaStatuaRitorno(t);
            RegistraSalitaRitorno(t, lucio);
            RegistraTorraniRitorno(t);
            switch (gestore.IndiceObiettivo)
            {
                case IndicePiazzaStatua:
                    if (piazzaPiena != null) Porta(lucio, piazzaPiena.Posizione);
                    return;
                case IndiceCadutaStatua:
                    if (cadutaStatua != null)
                    {
                        var verso = Piatto((piazzaPiena != null ? piazzaPiena.Posizione : lucio.transform.position) -
                                           cadutaStatua.Posizione);
                        var piedi = cadutaStatua.Posizione + verso * DistanzaDallaCaduta;
                        piedi.y = cadutaStatua.Posizione.y;
                        if (InPianta(lucio.transform.position, cadutaStatua.Posizione) > RaggioDelLuogoStatua)
                            Porta(lucio, piedi, Imbardata(piedi, cadutaStatua.Posizione));
                    }
                    return;
                case IndicePonteggi:
                    SaliSuiPonteggiRitorno(t, lucio);
                    return;
                case IndiceTorraniStatua:
                    EliminaTorraniRitorno(t, lucio);
                    return;
                case IndiceFugaStatua:
                    if (fugaStatua != null) Porta(lucio, fugaStatua.Posizione);
                    return;
                default:
                    if (nerinaStatua != null)
                    {
                        var piedi = nerinaStatua.Posizione + Piatto(lucio.transform.position - nerinaStatua.Posizione) * 1.2f;
                        Porta(lucio, new Vector3(piedi.x, nerinaStatua.Posizione.y, piedi.z),
                            Imbardata(piedi, nerinaStatua.Posizione));
                    }
                    return;
            }
        }

        /// <summary>La cima si tocca anche appesi all'ultimo appiglio: l'obiettivo può già essere passato avanti.</summary>
        static void RegistraSalitaRitorno(float t, ControlloreLucio lucio)
        {
            if (salitaFattaRitorno || cimaPonteggi == null) return;
            if (lucio.transform.position.y < cimaPonteggi.Posizione.y - 0.35f) return;
            salitaFattaRitorno = true;
            premiAvanti = false;
            righe.Add(string.Format(CultureInfo.InvariantCulture,
                "t {0:0.00} in cima ai ponteggi a {1:0.0} m, salito sugli appigli veri", t, lucio.transform.position.y));
        }

        /// <summary>Anche Torrani cade nello stesso fotogramma in cui l'obiettivo passa avanti: si legge prima dello switch.</summary>
        static void RegistraTorraniRitorno(float t)
        {
            if (torraniCadutoRitorno) return;
            var caduto = (torraniBersaglio != null && !torraniBersaglio.Vivo) || (torrani != null && torrani.Abbattuta);
            if (!caduto) return;
            torraniCadutoRitorno = true;
            righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} Torrani è a terra sui ponteggi", t));
        }

        /// <summary>Segna l'inizio della caduta e l'impatto, e conta chi è troppo vicino al punto d'arrivo.</summary>
        static void AggiornaStatuaRitorno(float t)
        {
            if (statua == null) return;
            if (statua.CadutaAvviata && !cadutaAvviataRitorno)
            {
                cadutaAvviataRitorno = true;
                inizioCadutaRitorno = t;
                prossimoRegistroCadutaRitorno = t;
                righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} InizioCaduta: la statua si stacca dalla facciata", t));
            }
            // La quota della cima e l'angolo ogni quarto di secondo: così si vede che scende davvero fino a terra.
            if (statua.CadutaAvviata && !statua.ATerra && t >= prossimoRegistroCadutaRitorno)
            {
                prossimoRegistroCadutaRitorno = t + PassoRegistroCaduta;
                righe.Add(string.Format(CultureInfo.InvariantCulture,
                    "t {0:0.00} caduta ({1}): cima a {2:0.00} m, angolo {3:0} gradi", t, statua.Fase, statua.Cima.y,
                    statua.Angolo));
            }
            if (!statua.ATerra || impattoRitorno) return;
            impattoRitorno = true;
            var margine = configRitorno != null ? configRitorno.MargineCadutaDallaFolla : 0f;
            var punto = cadutaStatua != null ? cadutaStatua.Posizione : statua.transform.position;
            var vicini = Object.FindObjectsByType<Popolano>(FindObjectsSortMode.None)
                .Where(p => InPianta(p.transform.position, punto) < margine).ToArray();
            popolaniViciniRitorno = vicini.Length;
            righe.Add(string.Format(CultureInfo.InvariantCulture,
                "t {0:0.00} Impatto dopo {1:0.0} s: {2} popolani entro {3:0.0} m da {4}", t,
                inizioCadutaRitorno >= 0f ? t - inizioCadutaRitorno : 0f, vicini.Length, margine, F(punto)));
            var cima = statua.Cima;
            righe.Add(string.Format(CultureInfo.InvariantCulture,
                "statua a terra: cima {0} rispetto a PuntoCadutaStatua {1}: {2:0.00} m (gruppo {3}, angolo {4:0} gradi)",
                F(cima), F(punto), Vector3.Distance(cima, punto), F(statua.transform.position), statua.Angolo));
            foreach (var popolano in vicini.Take(5))
                righe.Add($"  popolano vicino alla caduta: {popolano.name} a {F(popolano.transform.position)}");
        }

        /// <summary>
        /// La salita vera: ci si mette sotto il primo appiglio, si salta e si tiene W; a ogni appiglio si salta al successivo
        /// (sono più distanti di un passo), e in cima W fa scavalcare sul piano.
        /// </summary>
        static void SaliSuiPonteggiRitorno(float t, ControlloreLucio lucio)
        {
            if (cimaPonteggi == null) return;
            // In cima ci si arriva appesi all'ultimo appiglio: la salita è fatta anche se non si è ancora scavalcato.
            if (lucio.transform.position.y >= cimaPonteggi.Posizione.y - 0.35f)
            {
                if (!salitaFattaRitorno)
                {
                    salitaFattaRitorno = true;
                    premiAvanti = false;
                    righe.Add(string.Format(CultureInfo.InvariantCulture,
                        "t {0:0.00} in cima ai ponteggi a {1:0.0} m, salito sugli appigli veri", t, lucio.transform.position.y));
                }
                return;
            }
            if (!climbIniziatoRitorno)
            {
                climbIniziatoRitorno = true;
                var ponteggi = GameObject.Find(NomePonteggi);
                var appigli = ponteggi != null
                    ? ponteggi.GetComponentsInChildren<Appiglio>()
                    : Object.FindObjectsByType<Appiglio>(FindObjectsSortMode.None);
                var primo = appigli.OrderBy(a => a.transform.position.y).FirstOrDefault();
                if (primo == null)
                {
                    righe.Add($"t {t:0.00} nessun appiglio dei ponteggi: non si può salire");
                    return;
                }
                var presa = primo.Presa;
                var piedi = presa.Centro + presa.Normale * DistanzaDalPernoPonteggi;
                var suolo = piedi + Vector3.up * 3f;
                if (Physics.Raycast(suolo, Vector3.down, out var colpito, 8f, ~0, QueryTriggerInteraction.Ignore))
                    piedi.y = colpito.point.y + 0.05f;
                var imbardata = Imbardata(piedi, presa.Centro);
                Porta(lucio, piedi, imbardata);
                if (lucio.Telecamera != null) lucio.Telecamera.Orienta(imbardata);
                premiAvanti = true;
                premiSalto = true;
                prossimoSaltoPonteggiRitorno = t + 0.8f;
                righe.Add(string.Format(CultureInfo.InvariantCulture,
                    "t {0:0.00} salita dai ponteggi: primo appiglio {1}, piedi {2} a {3:0.00} m, imbardata {4:0}",
                    t, F(presa.Centro), F(piedi), presa.Centro.y, imbardata));
                return;
            }
            premiAvanti = true;
            if (lucio.StatoArrampicata == StatoArrampicata.Aggrappato && t >= prossimoSaltoPonteggiRitorno)
            {
                prossimoSaltoPonteggiRitorno = t + PassoDeiSaltiPonteggi;
                premiSalto = true;
            }
            else if (lucio.StatoArrampicata == StatoArrampicata.ATerra &&
                     lucio.transform.position.y < cimaPonteggi.Posizione.y - 0.35f &&
                     t >= prossimoSaltoPonteggiRitorno)
            {
                prossimoSaltoPonteggiRitorno = t + PassoDeiSaltiPonteggi;
                premiSalto = true;
            }
        }

        /// <summary>Torrani: prima l'attacco silenzioso da dietro (se è ignaro), poi i colpi normali alle spalle.</summary>
        static void EliminaTorraniRitorno(float t, ControlloreLucio lucio)
        {
            if (torraniBersaglio != null && !torraniBersaglio.Vivo)
            {
                torraniCadutoRitorno = true;
                return;
            }
            if (torrani == null)
            {
                torrani = Guardia.Attive.FirstOrDefault(g => g != null && g.name.Contains("Torrani", StringComparison.Ordinal));
                if (torrani == null) return;
            }
            if (torrani.Abbattuta)
            {
                if (!torraniCadutoRitorno)
                {
                    torraniCadutoRitorno = true;
                    righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} Torrani è a terra sui ponteggi", t));
                }
                return;
            }
            if (lucio.InAttaccoFurtivo) return;
            // In cima il pianerottolo è stretto: alle spalle di Torrani si finisce nel vuoto. Ci si mette una volta sola al
            // centro dell'asse, poi si aspetta l'appoggio: teletrasportare a ogni colpo impedisce di toccare terra.
            if (!torraniAvvicinatoRitorno)
            {
                torraniAvvicinatoRitorno = true;
                var piedi = cimaPonteggi != null ? cimaPonteggi.Posizione : torrani.transform.position;
                // Un filo sopra l'asse: dentro il collider il CharacterController non si appoggia.
                Porta(lucio, new Vector3(piedi.x, piedi.y + 0.1f, piedi.z),
                    Imbardata(piedi, torrani.transform.position));
                if (lucio.Telecamera != null) lucio.Telecamera.Orienta(Imbardata(piedi, torrani.transform.position));
                return;
            }
            if (!lucio.ATerra || t < prossimoTastoRitorno) return;
            prossimoTastoRitorno = t + 0.6f;
            GiraVersoRitorno(lucio, torrani.transform.position);
            premiAttacco = true;
        }

        static int SommaAttacchiRitorno() =>
            Guardia.Attive.Where(g => g != null && !g.Abbattuta).Sum(g => g.Attacchi);

        /// <summary>F alle spalle di Ferracane: il capitano rifiuta il silenzioso, le guardie papali combattono davvero.</summary>
        static void EseguiRitornoFurtivoRifiutato(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            PreparaRitorno(lucio);
            GuidaDialogoRitorno(t, gestore);
            if (ferracane == null) return;
            var combattimento = lucio.GetComponent<CombattimentoLucio>();
            var guardia = ferracane.GetComponent<Guardia>();
            if (combattimento == null || guardia == null) return;
            if (!furtivoControllatoRitorno)
            {
                bloccatiPrimaRitorno = combattimento.ColpiBloccati;
                if (t < 1f) return;
                var avanti = Piatto(guardia.transform.forward);
                var dietro = guardia.transform.position - avanti * 1.1f;
                Porta(lucio, new Vector3(dietro.x, guardia.transform.position.y, dietro.z),
                    Imbardata(dietro, guardia.transform.position));
                if (lucio.Telecamera != null) lucio.Telecamera.Orienta(Imbardata(dietro, guardia.transform.position));
                if (t >= prossimoTastoRitorno)
                {
                    prossimoTastoRitorno = t + 0.6f;
                    premiAttacco = true;
                }
                if (t < 4f) return;
                furtivoControllatoRitorno = true;
                furtivoRifiutatoRitorno = combattimento.AttacchiFurtivi == 0 && !guardia.Abbattuta &&
                                          combattimento.Sequenza == null;
                righe.Add(string.Format(CultureInfo.InvariantCulture,
                    "t {0:0.00} F alle spalle di Ferracane: furtivi {1}, sequenza {2}, abbattuto {3}, colpi parati da lui {4}",
                    t, combattimento.AttacchiFurtivi, combattimento.Sequenza != null, guardia.Abbattuta,
                    combattimento.ColpiBloccati - bloccatiPrimaRitorno));
                // Le guardie papali devono entrarci: si richiamano sul posto come farebbe un allarme visto.
                foreach (var g in Guardia.Attive)
                    if (g != null && g.name.StartsWith("Guardia papale", StringComparison.Ordinal))
                        g.Richiama(lucio.transform.position);
                attacchiPrimaRitorno = SommaAttacchiRitorno();
                return;
            }
            var somma = SommaAttacchiRitorno();
            if (somma > attacchiPrimaRitorno)
            {
                attaccoGuardiaRitorno = true;
                righe.Add(string.Format(CultureInfo.InvariantCulture,
                    "t {0:0.00} le guardie papali combattono: attacchi partiti {1}, salute di Lucio {2:0}", t, somma,
                    lucio.SaluteAttuale));
            }
        }

        /// <summary>Fermo nel duello finché le guardie non lo abbattono.</summary>
        static void EseguiRitornoSconfitta(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            PreparaRitorno(lucio);
            GuidaDialogoRitorno(t, gestore);
            if (ferracane == null || duelloAvviatoRitorno) return;
            duelloAvviatoRitorno = true;
            var guardia = ferracane.GetComponent<Guardia>();
            if (guardia == null) return;
            var avanti = Piatto(guardia.transform.forward);
            var piedi = guardia.transform.position + avanti * 2.2f;
            Porta(lucio, new Vector3(piedi.x, guardia.transform.position.y, piedi.z));
            foreach (var g in Guardia.Attive)
                if (g != null) g.Richiama(lucio.transform.position);
            righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} fermo davanti a Ferracane: salute {1:0}", t,
                lucio.SaluteAttuale));
        }

    }
}
