using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Cursore = UnityEngine.Cursor;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>
    /// Le prove del passo 5.2 D: menu principale, pausa, opzioni, mappa, salvataggio e sottotitoli, in Play mode e senza
    /// finestre. Ogni caso legge i valori dal gioco e dal pannello, scrive una riga per ogni passo e scatta le foto con lo
    /// stesso meccanismo delle prove hud-* (camera e pannello in due RenderTexture, uniti in un PNG). La cartella dei dati è
    /// quella dell'argomento -cartella-dati: le prove non toccano la partita vera.
    /// </summary>
    public static partial class ProvaGuardie
    {
        const string PercorsoPalestra = "Assets/OmbreDiBologna/Scene/Palestra.unity";
        const string PercorsoMenu = "Assets/OmbreDiBologna/Scene/MenuPrincipale.unity";
        const string PercorsoBologna = "Assets/OmbreDiBologna/Scene/Bologna1506.unity";

        static readonly List<float> tempiCaso = new();
        static readonly List<Action> azioniCaso = new();
        static int prossimoPasso;
        static MenuPrincipale menuCaso;
        static SchermateGioco schermateCaso;
        static PannelloOpzioni pannelloCaso;
        static MappaLucio mappaLucioCaso;
        static MappaCitta mappaCittaCaso;
        static HudLucio hudCaso;
        static SalvataggioGioco salvataggioCaso;
        static ControlloreLucio lucioCaso;

        static void AggiungiProgrammiSchermate()
        {
            Programmi["menu"] = new Prova { Durata = 4f, Caso = "menu", Scena = PercorsoMenu };
            Programmi["pausa"] = new Prova
            {
                Durata = 5f, Caso = "pausa", Scena = PercorsoPalestra,
                Programma = new[] { Premi(1f, 1.1f, Key.Escape), Premi(3f, 3.1f, Key.Escape) },
            };
            Programmi["opzioni"] = new Prova
            {
                Durata = 7f, Caso = "opzioni", Scena = PercorsoPalestra,
                Programma = new[]
                {
                    Premi(1f, 1.1f, Key.Escape), Premi(2.4f, 2.5f, Key.Escape), Premi(3f, 3.1f, Key.Escape),
                    Premi(4.6f, 4.7f, Key.Escape), Premi(4.9f, 5f, Key.Escape),
                },
            };
            Programmi["mappa"] = new Prova
            {
                Durata = 6f, Caso = "mappa", Scena = PercorsoBologna,
                Programma = new[] { Premi(1f, 1.1f, Key.M), Premi(4f, 4.1f, Key.M) },
            };
            Programmi["salvataggio"] = new Prova { Durata = 12f, Caso = "salvataggio", Scena = PercorsoBologna };
            Programmi["sottotitoli"] = new Prova { Durata = 8f, Caso = "sottotitoli", Scena = PercorsoPalestra };
        }

        static void Pianifica(float quando, Action azione)
        {
            tempiCaso.Add(quando);
            azioniCaso.Add(azione);
        }

        /// <summary>Il primo passo del caso che è arrivato: le azioni non si perdono se un fotogramma salta.</summary>
        static void PassoCaso(Prova prova, float t)
        {
            while (prossimoPasso < tempiCaso.Count && t >= tempiCaso[prossimoPasso])
            {
                var azione = azioniCaso[prossimoPasso++];
                try
                {
                    azione();
                }
                catch (Exception errore)
                {
                    Segna($"errore nel passo a {t:0.00} s: {errore.Message}");
                }
            }
        }

        static void PreparaCaso(Prova prova)
        {
            tempiCaso.Clear();
            azioniCaso.Clear();
            prossimoPasso = 0;
            Directory.CreateDirectory(CartellaHud);
            lucioCaso = Object.FindAnyObjectByType<ControlloreLucio>();
            hudCaso = Object.FindAnyObjectByType<HudLucio>();
            Segna($"caso {prova.Caso}: cartella dati {PercorsiDati.Cartella}, scena {SceneManager.GetActiveScene().name}");
            switch (prova.Caso)
            {
                case "menu": PreparaMenu(); break;
                case "pausa": PreparaPausa(); break;
                case "opzioni": PreparaOpzioni(); break;
                case "mappa": PreparaMappa(); break;
                case "salvataggio": PreparaSalvataggio(); break;
                case "sottotitoli": PreparaSottotitoli(); break;
                case "capitoli": PreparaCapitoli(); break;
                case "comandi": PreparaComandi(); break;
                case CasoTaccuino: PreparaTaccuino(); break;
                case CasoTaccuinoPianta: PreparaTaccuinoPianta(); break;
                case CasoCaricamento: PreparaCaricamento(); break;
                default: Segna($"caso \"{prova.Caso}\" senza passi"); break;
            }
        }

        static void Segna(string testo) => righe.Add($"{SessionState.GetString(ChiaveProva, "")} {testo}");

        static void Foto(string nome) => FotografiaPannello(Path.Combine(CartellaFoto, $"{nome}.png"));

        static void PreparaMenu()
        {
            menuCaso = Object.FindAnyObjectByType<MenuPrincipale>();
            PreparaHudProva(menuCaso != null ? menuCaso.GetComponent<UIDocument>() : null);
            var percorso = PercorsiDati.Salvataggio;
            Directory.CreateDirectory(PercorsiDati.Cartella);
            foreach (var file in new[] { percorso, percorso + FileJson.SuffissoRotto, percorso + FileJson.SuffissoVecchio })
                if (File.Exists(file)) File.Delete(file);
            Pianifica(0.3f, () => Segna($"menu senza file: continua attiva {Continua()}"));
            Pianifica(0.6f, () => Foto("menu-1"));
            Pianifica(1.2f, () =>
            {
                new FileSalvataggio(percorso, menuCaso.Attrezzi).Salva(new DatiSalvataggio
                {
                    Progressi = new ProgressiPartita { Soldi = 12 },
                });
                menuCaso.AggiornaContinua();
                Segna($"menu con salvataggio valido: continua attiva {Continua()} file {File.Exists(percorso)}");
            });
            // La foto un filo dopo il cambio: il pannello si ridisegna nel fotogramma dopo, se no si fotografa lo stato di prima.
            Pianifica(1.6f, () =>
            {
                Segna($"alla foto del salvataggio valido: continua attiva {Continua()}");
                Foto("menu-2");
            });
            Pianifica(2.2f, () =>
            {
                File.WriteAllText(percorso, "{ questo non è un salvataggio");
                menuCaso.AggiornaContinua();
                Segna($"menu con file rotto: continua attiva {Continua()} rotto {File.Exists(percorso + FileJson.SuffissoRotto)}");
            });
            Pianifica(2.6f, () =>
            {
                Segna($"alla foto del file rotto: continua attiva {Continua()}");
                Foto("menu-3");
            });
        }

        static bool Continua() =>
            menuCaso != null && menuCaso.GetComponent<UIDocument>().rootVisualElement.Q<Button>("continua").enabledSelf;

        static void PreparaPausa()
        {
            schermateCaso = Object.FindAnyObjectByType<SchermateGioco>();
            PreparaHudProva(hudCaso != null ? hudCaso.GetComponent<UIDocument>() : null);
            Pianifica(1.3f, () =>
            {
                Segna($"pausa aperta: {StatoPausa()}");
                Foto("pausa-1");
            });
            Pianifica(3.3f, () =>
            {
                Segna($"pausa chiusa: {StatoPausa()}");
                Foto("pausa-2");
            });
        }

        static string StatoPausa() =>
            $"schermata {schermateCaso.Schermata} timeScale {Time.timeScale:0.00} cursore {Cursore.lockState} visibile {Cursore.visible} " +
            $"hud {(hudCaso != null && hudCaso.gameObject.activeSelf ? "acceso" : "nascosto")}";

        static void PreparaOpzioni()
        {
            schermateCaso = Object.FindAnyObjectByType<SchermateGioco>();
            pannelloCaso = Object.FindAnyObjectByType<PannelloOpzioni>();
            PreparaHudProva(hudCaso != null ? hudCaso.GetComponent<UIDocument>() : null);
            Pianifica(0.4f, () =>
            {
                Segna($"hud prima: barra {Barra():0.0} px scala {Scala():0.00} larghezza pannello {LarghezzaPannello():0}");
                Foto("hud-prima");
            });
            Pianifica(1.3f, () =>
            {
                schermateCaso.ApriOpzioni();
                Segna($"opzioni dalla pausa: schermata {schermateCaso.Schermata} timeScale {Time.timeScale:0.00}");
            });
            Pianifica(1.6f, () => Foto("opzioni-1"));
            Pianifica(2.0f, () =>
            {
                pannelloCaso.ImpostaDimensioneTesti(pannelloCaso.Gestore.Config.DimensioneTestiMassima);
                pannelloCaso.ImpostaVolume(0.3f);
                Segna($"opzioni al massimo dei testi e volume 0,3: scala {Scala():0.00} volume {AudioListener.volume:0.00} " +
                      $"testi {pannelloCaso.Gestore.Dati.DimensioneTesti:0.00}");
                Foto("opzioni-2");
            });
            Pianifica(2.7f, () => Segna($"esc da opzioni: schermata {schermateCaso.Schermata} (la pausa, non il gioco)"));
            Pianifica(3.3f, () =>
            {
                Segna($"di nuovo in gioco: schermata {schermateCaso.Schermata} timeScale {Time.timeScale:0.00} " +
                      $"hud {(hudCaso != null && hudCaso.gameObject.activeSelf ? "acceso" : "nascosto")} barra {Barra():0.0} px scala {Scala():0.00}");
                lucioCaso.Telecamera.Orienta(0f);
                lucioCaso.GetComponent<ComandiGiocatore>().ImpostaSguardoDiProva(new Vector2(10f, 0f));
            });
            Pianifica(3.6f, () => Segna($"mouse 10 px con sensibilità {lucioCaso.Telecamera.Sensibilita:0.00}: " +
                                        $"imbardata {lucioCaso.Telecamera.Imbardata:0.00}°"));
            Pianifica(4f, () => schermateCaso.ApriPausa());
            Pianifica(4.2f, () => schermateCaso.ApriOpzioni());
            Pianifica(4.4f, () =>
            {
                pannelloCaso.ImpostaSensibilita(2f);
                Segna($"sensibilità dal pannello: {lucioCaso.Telecamera.Sensibilita:0.00} nella telecamera");
            });
            Pianifica(5f, () =>
            {
                Segna($"tornato in gioco: schermata {schermateCaso.Schermata} timeScale {Time.timeScale:0.00}");
                lucioCaso.Telecamera.Orienta(0f);
                lucioCaso.GetComponent<ComandiGiocatore>().ImpostaSguardoDiProva(new Vector2(10f, 0f));
            });
            Pianifica(5.3f, () => Segna($"mouse 10 px con sensibilità {lucioCaso.Telecamera.Sensibilita:0.00}: " +
                                        $"imbardata {lucioCaso.Telecamera.Imbardata:0.00}°"));
            Pianifica(5.6f, () =>
            {
                Foto("hud-dopo");
                var file = new FileOpzioni(PercorsiDati.Opzioni, pannelloCaso.Gestore.Config);
                var letto = file.Carica(out var dati);
                Segna($"opzioni.json: percorso {file.Percorso} caricato {letto} sensibilità " +
                      $"{(dati != null ? dati.Sensibilita : -1f):0.00} volume {(dati != null ? dati.Volume : -1f):0.00} " +
                      $"testi {(dati != null ? dati.DimensioneTesti : -1f):0.00} sottotitoli {(dati != null && dati.Sottotitoli ? "accesi" : "spenti")}");
            });
        }

        static float Barra()
        {
            var radice = hudCaso != null ? hudCaso.GetComponent<UIDocument>().rootVisualElement : null;
            var barra = radice != null ? radice.Q("riempimento-salute") : null;
            return barra != null ? barra.resolvedStyle.width : -1f;
        }

        static float Scala() => hudCaso != null ? hudCaso.GetComponent<UIDocument>().panelSettings.scale : -1f;

        static float LarghezzaPannello() => hudCaso != null
            ? hudCaso.GetComponent<UIDocument>().rootVisualElement.resolvedStyle.width
            : -1f;

        static void PreparaMappa()
        {
            schermateCaso = Object.FindAnyObjectByType<SchermateGioco>();
            mappaLucioCaso = Object.FindAnyObjectByType<MappaLucio>();
            mappaCittaCaso = Object.FindAnyObjectByType<MappaCitta>();
            PreparaHudProva(hudCaso != null ? hudCaso.GetComponent<UIDocument>() : null);
            Pianifica(1.4f, () =>
            {
                Segna($"mappa aperta: schermata {schermateCaso.Schermata} timeScale {Time.timeScale:0.00} " +
                      $"nebbia {mappaLucioCaso.FrazioneCoperta() * 100f:0.0}% torri {mappaCittaCaso.Scoperte.Torri.Count}");
                Foto("mappa-1");
            });
            Pianifica(2.0f, () =>
            {
                var torre = TorreOsservazione.Attive.FirstOrDefault(t => t != null && !string.IsNullOrEmpty(t.Cima.Nome));
                if (torre == null)
                {
                    Segna("mappa: nessuna torre di osservazione");
                    return;
                }
                var cima = torre.Cima;
                var nuovi = mappaCittaCaso.Scoperte.Osserva(cima, mappaCittaCaso.Punti);
                mappaCittaCaso.Registra(cima, nuovi);
                Segna($"mappa: scoperta {cima.Nome}, punti nuovi {nuovi.Count} torri {mappaCittaCaso.Scoperte.Torri.Count} " +
                      $"punti {mappaCittaCaso.Scoperte.Punti.Count}");
            });
            Pianifica(2.6f, () =>
            {
                Segna($"mappa dopo la torre: nebbia {mappaLucioCaso.FrazioneCoperta() * 100f:0.0}%");
                Foto("mappa-2");
            });
            Pianifica(4.4f, () => Segna($"mappa chiusa: schermata {schermateCaso.Schermata} timeScale {Time.timeScale:0.00} " +
                                        $"cursore {Cursore.lockState} hud {(hudCaso != null && hudCaso.gameObject.activeSelf ? "acceso" : "nascosto")}"));
        }

        static void PreparaSalvataggio()
        {
            salvataggioCaso = Object.FindAnyObjectByType<SalvataggioGioco>();
            Pianifica(0.5f, () =>
            {
                var notorieta = lucioCaso.GetComponent<NotorietaLucio>();
                var attrezzi = lucioCaso.GetComponent<AttrezziLucio>();
                if (notorieta == null || attrezzi == null || salvataggioCaso == null)
                {
                    Segna($"salvataggio: mancano notorietà {notorieta != null}, attrezzi {attrezzi != null}, file {salvataggioCaso != null}");
                    return;
                }
                notorieta.ImpostaSoldi(321);
                attrezzi.Scorta.Imposta(TipoAttrezzo.Coltelli, 2);
                var riuscito = salvataggioCaso.Salva();
                Segna($"salvataggio: riuscito {riuscito} esito {salvataggioCaso.UltimoEsito} soldi {notorieta.Soldi} " +
                      $"coltelli {attrezzi.Scorta.Quanti(TipoAttrezzo.Coltelli)} file {File.Exists(PercorsiDati.Salvataggio)} " +
                      $"percorso {PercorsiDati.Salvataggio}");
            });
            Pianifica(0.9f, () => SceneManager.LoadScene("Bologna1506"));
            Pianifica(7f, () =>
            {
                var notorieta = Object.FindAnyObjectByType<NotorietaLucio>();
                var attrezzi = Object.FindAnyObjectByType<AttrezziLucio>();
                Segna($"dopo la ricarica: soldi {(notorieta != null ? notorieta.Soldi : -1)} " +
                      $"coltelli {(attrezzi != null && attrezzi.Scorta != null ? attrezzi.Scorta.Quanti(TipoAttrezzo.Coltelli) : -1)} " +
                      $"scena {SceneManager.GetActiveScene().name}");
            });
            Pianifica(7.5f, () =>
            {
                const string Vecchio = "{\"Versione\":1,\"TorriScoperte\":[\"Torre degli Asinelli\"],\"PuntiScoperti\":[]}";
                var config = Object.FindAnyObjectByType<AttrezziLucio>().Config;
                var esito = CodiceSalvataggio.Leggi(Vecchio, config);
                Segna($"v1: riuscito {esito.Riuscito} stato {esito.Stato} versione {esito.Dati.Versione} " +
                      $"torri {esito.Dati.TorriScoperte.Count} progressi {(esito.Dati.Progressi == null ? "nessuno" : "sì")}");
            });
        }

        static void PreparaSottotitoli()
        {
            hudCaso = Object.FindAnyObjectByType<HudLucio>();
            PreparaHudProva(hudCaso != null ? hudCaso.GetComponent<UIDocument>() : null);
            Pianifica(1.5f, () => hudCaso.MostraSottotitolo("Che fine ha fatto messer Bentivoglio?", 4f));
            Pianifica(1.9f, () =>
            {
                Segna($"sottotitoli accesi: visibile {hudCaso.SottotitoloVisibile} testo \"{hudCaso.SottotitoloInMostra}\" " +
                      $"etichetta {EtichettaSottotitolo()}");
                Foto("sottotitoli-1");
            });
            Pianifica(6.2f, () => Segna($"sottotitoli accesi dopo 4,7 s: visibile {hudCaso.SottotitoloVisibile} " +
                                        $"etichetta {EtichettaSottotitolo()}"));
            Pianifica(6.5f, () =>
            {
                hudCaso.SottotitoliAttivi = false;
                hudCaso.MostraSottotitolo("Non mi vedrai", 3f);
                Segna($"sottotitoli spenti: visibile {hudCaso.SottotitoloVisibile} etichetta {EtichettaSottotitolo()}");
                Foto("sottotitoli-2");
            });
        }

        static string EtichettaSottotitolo()
        {
            var radice = hudCaso != null ? hudCaso.GetComponent<UIDocument>().rootVisualElement : null;
            var etichetta = radice != null ? radice.Q<Label>("sottotitolo") : null;
            return etichetta == null ? "assente" : $"{etichetta.resolvedStyle.display} \"{etichetta.text}\"";
        }
    }
}
