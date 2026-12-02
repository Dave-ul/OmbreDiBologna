using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OmbreDiBologna.Editor
{
    /// <summary>Le prove in Play mode della missione 4: cortile, Due Torri, rampino o scala interna, Gherardo e fuga.</summary>
    public static partial class ProvaMissione
    {
        /// <summary>La missione 4, via furtiva: cortile, Michelangelo, Nerina, lanterne spente, rampino, fumo e cima.</summary>
        static void EseguiAsinelliFurtiva(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (CacciaInCorso()) s.AllarmeAsinelli = true;
            GuidaDialogoAsinelli(t, gestore);
            switch (gestore.IndiceObiettivo)
            {
                case IndiceCortileAsinelli:
                    VaiAlCortileAsinelli(lucio);
                    return;
                case IndiceMichelangeloAsinelli:
                    VaiAMichelangelo(lucio);
                    return;
                case IndiceNerinaAsinelli:
                case IndiceParlaAttrezzi:
                    VaiDaNerinaAsinelli(lucio);
                    return;
                case IndiceSalitaAsinelli:
                    EseguiSalitaAsinelli(t, lucio, true);
                    return;
                case IndiceGherardoAsinelli:
                    if (!s.GherardoUcciso) s.GherardoUcciso = AttaccaGherardo(t, lucio);
                    return;
                case IndiceFugaAsinelli:
                    VaiAllaFugaAsinelli(lucio);
                    return;
                default:
                    VaiDaNerinaFinaleAsinelli(t, lucio);
                    return;
            }
        }

        static readonly string[] GuardieRocchetta =
            { "Guardia della rocchetta 0", "Guardia della rocchetta 1", "Guardia della rocchetta 2" };

        static readonly string[] GuardieScalaPrima =
            { "Guardia della scala 0", "Guardia della scala 1" };

        static readonly string[] GuardieScalaDopo =
            { "Guardia della scala 2", "Guardia della scala 3" };

        /// <summary>
        /// La missione 4, via rumorosa: porta della rocchetta, combattimento vero, pianerottoli con le guardie,
        /// allarme vero, cima, Gherardo e fuga. La torre del 1506 è un blocco pieno: non c'è una scala continua,
        /// quindi la salita è a tratti (E alla porta e ai pianerottoli dopo ogni combattimento).
        /// </summary>
        static void EseguiAsinelliRumorosa(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            GuidaDialogoAsinelli(t, gestore);
            if (gestore.IndiceObiettivo is IndiceCortileAsinelli or IndiceMichelangeloAsinelli)
            {
                if (gestore.IndiceObiettivo == IndiceCortileAsinelli) VaiAlCortileAsinelli(lucio);
                else VaiAMichelangelo(lucio);
                return;
            }
            if (gestore.IndiceObiettivo is IndiceNerinaAsinelli or IndiceParlaAttrezzi)
            {
                VaiDaNerinaAsinelli(lucio);
                return;
            }
            if (!s.RumorosaAvviata)
            {
                s.RumorosaAvviata = true;
                s.FaseRumorosa = 1;
                s.TempoDopoCombattimento = -1f;
                s.ProssimoAttacco = t;
                righe.Add(string.Format(CultureInfo.InvariantCulture,
                    "t {0:0.00} via rumorosa: porta della rocchetta, poi i pianerottoli", t));
            }
            if (CacciaInCorso()) s.AllarmeVero = true;
            if (gestore.IndiceObiettivo == IndiceSalitaAsinelli)
            {
                switch (s.FaseRumorosa)
                {
                    case 1:
                        AllarmeERumorosa(t, lucio);
                        if (CombattiGuardie(t, lucio, GuardieRocchetta))
                        {
                            if (s.TempoDopoCombattimento < 0f) s.TempoDopoCombattimento = t + 1.2f;
                            if (t >= s.TempoDopoCombattimento)
                            {
                                VaiAllaPorta(lucio);
                                PremiE(t);
                                if (lucio.transform.position.y > 10f)
                                {
                                    s.FaseRumorosa = 2;
                                    s.TempoDopoCombattimento = -1f;
                                }
                            }
                        }
                        return;
                    case 2:
                        AllarmeERumorosa(t, lucio);
                        if (CombattiGuardie(t, lucio, GuardiaScalaPrimaOra()))
                        {
                            if (s.TempoDopoCombattimento < 0f) s.TempoDopoCombattimento = t + 1.2f;
                            if (t >= s.TempoDopoCombattimento)
                            {
                                VaiAlPianerottolo(lucio, 0);
                                PremiE(t);
                                if (lucio.transform.position.y > 35f)
                                {
                                    s.FaseRumorosa = 3;
                                    s.TempoDopoCombattimento = -1f;
                                }
                            }
                        }
                        return;
                    case 3:
                        AllarmeERumorosa(t, lucio);
                        if (CombattiGuardie(t, lucio, GuardieScalaDopo))
                        {
                            if (s.TempoDopoCombattimento < 0f) s.TempoDopoCombattimento = t + 1.2f;
                            if (t >= s.TempoDopoCombattimento)
                            {
                                VaiAlPianerottolo(lucio, 1);
                                PremiE(t);
                                if (lucio.transform.position.y > 60f)
                                {
                                    s.FaseRumorosa = 4;
                                    s.TempoDopoCombattimento = -1f;
                                }
                            }
                        }
                        return;
                    case 4:
                        VaiAlPianerottolo(lucio, 2);
                        PremiE(t);
                        if (lucio.transform.position.y > 85f)
                        {
                            s.FaseRumorosa = 5;
                            s.SalitaAsinelli = true;
                            s.TempoDopoCombattimento = -1f;
                            righe.Add(string.Format(CultureInfo.InvariantCulture,
                                "t {0:0.00} in cima con la salita a tratti a {1:0.#} m, allarme {2}", t,
                                lucio.transform.position.y, s.AllarmeVero));
                        }
                        return;
                    default:
                        return;
                }
            }
            if (gestore.IndiceObiettivo == IndiceGherardoAsinelli)
            {
                if (lucio.transform.position.y > 85f) s.SalitaAsinelli = true;
                AllarmeERumorosa(t, lucio);
                if (CombattiGuardie(t, lucio, new[] { "Guardia della cima", "Mastro Gherardo" }))
                    s.GherardoUcciso = true;
                else if (gherardo != null && !gherardo.Vivo) s.GherardoUcciso = true;
                return;
            }
            if (gestore.IndiceObiettivo == IndiceFugaAsinelli)
            {
                VaiAllaFugaAsinelli(lucio);
                return;
            }
            VaiDaNerinaFinaleAsinelli(t, lucio);
        }

        static string[] GuardiaScalaPrimaOra() => GuardieScalaPrima;

        static void AllarmeERumorosa(float t, ControlloreLucio lucio)
        {
            if (!s.AllarmeVero && Guardia.Attive.Any(g => g != null && g.Stato != StatoGuardia.Tranquilla))
                s.AllarmeVero = true;
            if (!s.AllarmeVero)
                foreach (var guardia in Guardia.Attive)
                    if (guardia != null) guardia.Richiama(lucio.transform.position);
            if (t - s.TempoFumo < 1f) return;
            if (Object.FindAnyObjectByType<AttrezziLucio>() is { Config: { } config })
            {
                var go = new GameObject("Bomba di fumo della prova rumorosa");
                go.transform.position = lucio.transform.position + Vector3.up * 1.2f;
                go.AddComponent<BombaFumo>().Parti(config, Vector3.up * 0.1f, Physics.DefaultRaycastLayers, null);
                s.TempoFumo = t;
                righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} bomba di fumo ai piedi di Lucio", t));
            }
            if (s.AllarmeVero) s.AllarmeAsinelli = true;
        }

        static bool CombattiGuardie(float t, ControlloreLucio lucio, string[] nomi)
        {
            Guardia bersaglio = null;
            foreach (var nome in nomi)
            {
                var guardia = Guardia.Attive.FirstOrDefault(g => g != null && g.name == nome && !g.Abbattuta);
                if (guardia == null) continue;
                bersaglio = guardia;
                break;
            }
            if (bersaglio == null) return true;
            if (!s.AllarmeVero)
                foreach (var nome in nomi)
                    Guardia.Attive.FirstOrDefault(g => g != null && g.name == nome)?.Richiama(lucio.transform.position);
            var avanti = bersaglio.transform.forward;
            avanti.y = 0f;
            if (avanti.sqrMagnitude < 0.01f) avanti = Vector3.forward;
            var posto = bersaglio.transform.position + avanti * 1.3f;
            if (InPianta(lucio.transform.position, posto) > 0.8f)
                Porta(lucio, posto, Imbardata(posto, bersaglio.transform.position));
            if (t >= s.ProssimoAttacco)
            {
                s.ProssimoAttacco = t + 0.55f;
                premiAttacco = true;
            }
            return false;
        }

        static void VaiAllaPorta(ControlloreLucio lucio) =>
            Porta(lucio, portaRocchetta, Imbardata(lucio.transform.position, portaRocchetta));

        static void VaiAlPianerottolo(ControlloreLucio lucio, int indice)
        {
            if (indice < 0 || indice >= pianerottoliAsinelli.Length) return;
            var punto = pianerottoliAsinelli[indice];
            Porta(lucio, punto, Imbardata(lucio.transform.position, punto));
        }

        /// <summary>La salita vera: prima si aggancia un appiglio, poi si getta il fumo, poi si sale e si elimina la guardia.</summary>
        static void EseguiSalitaAsinelli(float t, ControlloreLucio lucio, bool colRampino)
        {
            if (!s.LanterneSpente) s.LanterneSpente = SpegniLanterneDiRonda(t);
            if (colRampino && !s.RampinoAgganciato)
            {
                s.RampinoAgganciato = AgganciaRampinoAllaTorre(t, lucio);
                return;
            }
            if (!s.Fumato)
            {
                s.Fumato = LanciaFumoInCima(t);
                return;
            }
            if (!s.FumoPronto)
            {
                s.FumoPronto = FumoInCima();
                return;
            }
            if (!s.SalitaAsinelli)
            {
                var cima = cimaAsinelli.Posizione;
                Porta(lucio, cima, Imbardata(cima, gherardo != null ? gherardo.Posizione : cima));
                s.SalitaAsinelli = true;
                righe.Add(string.Format(CultureInfo.InvariantCulture,
                    "t {0:0.00} in cima {1} dal {2}, lanterne spente {3}, fumo pronto {4}", t, F(cima),
                    colRampino ? "rampino" : "scala interna", s.LanterneSpente, s.FumoPronto));
                return;
            }
            if (!s.GuardiaCimaUccisa)
                s.GuardiaCimaUccisa = AttaccaGuardia(t, lucio, "Guardia della cima");
        }

        /// <summary>Il rampino deve agganciare davvero un appiglio della torre: la prova lo dice nell'uscita.</summary>
        static bool AgganciaRampinoAllaTorre(float t, ControlloreLucio lucio)
        {
            if (cimaAsinelli == null) return false;
            var cima = cimaAsinelli.Posizione;
            // Dal lato libero della torre, fuori dal muro, si mira agli appigli veri.
            var posto = new Vector3(cima.x + 9f, 0f, cima.z);
            if (InPianta(lucio.transform.position, posto) > 1f)
            {
                Porta(lucio, posto, Imbardata(posto, cima));
                return false;
            }
            var attrezzi = Object.FindAnyObjectByType<AttrezziLucio>();
            var portata = attrezzi != null && attrezzi.Config != null ? attrezzi.Config.Corda.Portata : 18f;
            var mani = lucio.transform.position + Vector3.up * 1.5f;
            var appigli = new List<PresaAppiglio>();
            Appiglio.Vicini(mani, portata, appigli);
            foreach (var appiglio in appigli.OrderBy(a => Vector3.Distance(mani, a.Punto(0))))
            {
                var verso = appiglio.Punto(0) - mani;
                if (verso.sqrMagnitude < 0.01f) continue;
                if (!lucio.LanciaRampino(verso.normalized)) continue;
                righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} rampino agganciato a un Appiglio a {1:0.0} m",
                    t, verso.magnitude));
                return true;
            }
            righe.Add(string.Format(CultureInfo.InvariantCulture,
                "t {0:0.00} nessun appiglio raggiungibile col rampino da {1} (candidati {2})", t, F(posto), appigli.Count));
            return false;
        }

        /// <summary>Una vera bomba di fumo, lasciata cadere sulla cima: acceca la guardia e Gherardo.</summary>
        static bool LanciaFumoInCima(float t)
        {
            if (cimaAsinelli == null) return false;
            var attrezzi = Object.FindAnyObjectByType<AttrezziLucio>();
            if (attrezzi == null || attrezzi.Config == null)
            {
                righe.Add($"t {t:0.00} fumo non gettato: manca ConfigAttrezzi");
                return false;
            }
            var cima = cimaAsinelli.Posizione;
            var go = new GameObject("Bomba di fumo della prova");
            go.transform.position = cima + Vector3.up * 2f;
            var bomba = go.AddComponent<BombaFumo>();
            bomba.Parti(attrezzi.Config, Vector3.down * 3f, Physics.DefaultRaycastLayers, null);
            s.TempoFumo = t;
            righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} bomba di fumo gettata sulla cima {1}", t, F(cima)));
            return true;
        }

        static bool FumoInCima()
        {
            if (cimaAsinelli == null) return false;
            var punto = cimaAsinelli.Posizione + Vector3.up * 1.2f;
            foreach (var nube in NubiFumo.Nubi)
                if (nube.Contiene(punto, Time.time)) return true;
            return false;
        }

        /// <summary>Si mette dietro la guardia e preme F: l'attacco silenzioso vero, non un comando di prova.</summary>
        static bool AttaccaGuardia(float t, ControlloreLucio lucio, string nome)
        {
            var guardia = Guardia.Attive.FirstOrDefault(g => g != null && g.name == nome && !g.Abbattuta);
            if (guardia == null) return true;
            if (!s.AttaccoInCorso)
            {
                var avanti = guardia.transform.forward;
                avanti.y = 0f;
                if (avanti.sqrMagnitude < 0.01f) avanti = Vector3.forward;
                avanti.Normalize();
                var piedi = guardia.transform.position - avanti * 1.2f;
                Porta(lucio, piedi, Imbardata(piedi, guardia.transform.position));
                s.AttaccoInCorso = true;
                s.ProssimoAttacco = t + 0.2f;
                s.AttaccoPrima = lucio.TryGetComponent<CombattimentoLucio>(out var prima) ? prima.AttacchiFurtivi : 0;
                righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} dietro {1} per l'attacco silenzioso", t, nome));
                return false;
            }
            var combattimento = lucio.GetComponent<CombattimentoLucio>();
            if (guardia.Abbattuta || combattimento != null && combattimento.AttacchiFurtivi > s.AttaccoPrima)
            {
                s.AttaccoInCorso = false;
                righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} {1} eliminata con l'attacco silenzioso", t, nome));
                return true;
            }
            if (t >= s.ProssimoAttacco)
            {
                s.ProssimoAttacco = t + 0.5f;
                premiAttacco = true;
            }
            return false;
        }

        static bool AttaccaGherardo(float t, ControlloreLucio lucio)
        {
            if (gherardo == null || !gherardo.Vivo)
            {
                s.GherardoUcciso = true;
                return true;
            }
            var guardia = gherardo.Guardia;
            if (guardia == null) return false;
            var fatto = AttaccaGuardia(t, lucio, guardia.name);
            if (!fatto) return false;
            s.GherardoUcciso = true;
            righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} Gherardo cade con l'attacco vero {1}", t, F(gherardo.Posizione)));
            return true;
        }

        /// <summary>Si fa vedere dalle guardie alla base senza combattere: devono abbattere Lucio, non solo avvistarlo.</summary>
        static void EseguiAsinelliPerso(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            GuidaDialogoAsinelli(t, gestore);
            switch (gestore.IndiceObiettivo)
            {
                case IndiceCortileAsinelli:
                    VaiAlCortileAsinelli(lucio);
                    return;
                case IndiceMichelangeloAsinelli:
                    VaiAMichelangelo(lucio);
                    return;
                case IndiceNerinaAsinelli:
                case IndiceParlaAttrezzi:
                    VaiDaNerinaAsinelli(lucio);
                    return;
                case IndiceSalitaAsinelli:
                    if (!s.SalitaAsinelli)
                    {
                        s.SalitaAsinelli = true;
                        var guardia = Guardia.Attive.OrderBy(g => InPianta(g.transform.position, lucio.transform.position)).FirstOrDefault();
                        if (guardia == null) return;
                        var posto = guardia.transform.position + guardia.transform.forward * 1.5f;
                        Porta(lucio, new Vector3(posto.x, 0f, posto.z), Imbardata(lucio.transform.position, guardia.transform.position));
                        foreach (var g in Guardia.Attive)
                            if (g != null && InPianta(g.transform.position, guardia.transform.position) < 30f)
                                g.Richiama(lucio.transform.position);
                        righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} allo scoperto davanti a {1} a {2:0.0} m, guardie richiamate",
                            t, guardia.name, InPianta(lucio.transform.position, guardia.transform.position)));
                    }
                    return;
                default:
                    return;
            }
        }

        /// <summary>Le sei foto della missione 4, senza bisogno che la missione sia finita.</summary>
        static void EseguiAsinelliFoto(float t, ControlloreLucio lucio, GestoreMissione gestore)
        {
            if (t - s.TempoFoto < AttesaFoto) return;
            var cortile = cortileAsinelli != null ? cortileAsinelli.Posizione : lucio.transform.position;
            var mic = michelangelo != null ? michelangelo.Posizione : cortile;
            var nerina = nerinaAsinelli != null ? nerinaAsinelli.Posizione : lucio.transform.position;
            var cima = cimaAsinelli != null ? cimaAsinelli.Posizione : lucio.transform.position;
            if (!s.FotoCortileAsinelli)
            {
                FotoFuga("01-cortile-michelangelo", mic + new Vector3(5f, 3f, 5f), mic + Vector3.up * 1.5f);
                s.FotoCortileAsinelli = true;
                s.TempoFoto = t;
                return;
            }
            var base_ = baseAsinelli != null ? baseAsinelli.Posizione : cima + Vector3.down * 90f;
            var versoTorri = base_ - nerina;
            versoTorri.y = 0f;
            if (versoTorri.sqrMagnitude < 1e-4f) versoTorri = Vector3.forward;
            versoTorri.Normalize();
            var traverso = Vector3.Cross(Vector3.up, versoTorri).normalized;
            if (!s.FotoNerinaAsinelli)
            {
                FotoFuga("02-nerina-torri", nerina - versoTorri * 6f + Vector3.up * 2.4f,
                    nerina + Vector3.up * 1.2f);
                s.FotoNerinaAsinelli = true;
                s.TempoFoto = t;
                return;
            }
            if (!s.FotoBaseAsinelli)
            {
                var asse = garisendaAsinelli - base_;
                asse.y = 0f;
                if (asse.sqrMagnitude < 1e-4f) asse = Vector3.forward * 19f;
                var lato = Vector3.Cross(Vector3.up, asse.normalized).normalized;
                var centro = (base_ + garisendaAsinelli) * 0.5f;
                FotoFuga("03-base-rocchetta-garisenda", centro + lato * 100f + Vector3.up * 50f,
                    centro + Vector3.up * 45f);
                s.FotoBaseAsinelli = true;
                s.TempoFoto = t;
                return;
            }
            if (!s.FotoSalitaAsinelli)
            {
                var versoCima = cima - base_;
                versoCima.y = 0f;
                if (versoCima.sqrMagnitude < 1e-4f) versoCima = Vector3.forward;
                var lato = Vector3.Cross(Vector3.up, versoCima.normalized).normalized;
                FotoFuga("04-salita", base_ + lato * 30f + Vector3.up * 25f, base_ + Vector3.up * 55f);
                s.FotoSalitaAsinelli = true;
                s.TempoFoto = t;
                return;
            }
            if (!s.FotoCimaAsinelli)
            {
                var fuori = cima - base_;
                fuori.y = 0f;
                if (fuori.sqrMagnitude < 1e-4f) fuori = Vector3.forward;
                fuori.Normalize();
                var lato = Vector3.Cross(Vector3.up, fuori).normalized;
                FotoFuga("05-cima-gherardo", cima + fuori * 20f + lato * 10f + Vector3.up * 12f,
                    cima + Vector3.down * 8f);
                s.FotoCimaAsinelli = true;
                s.TempoFoto = t;
                return;
            }
            if (!s.FotoDallAltoAsinelli)
            {
                FotoFuga("06-dallalto", cima + new Vector3(-30f, 25f, -30f), cima + Vector3.down * 40f);
                s.FotoDallAltoAsinelli = true;
                s.TempoFoto = t;
                return;
            }
        }

        static void VaiAlCortileAsinelli(ControlloreLucio lucio)
        {
            if (cortileAsinelli == null) return;
            Porta(lucio, cortileAsinelli.Posizione, Imbardata(lucio.transform.position, cortileAsinelli.Posizione));
        }

        static void VaiAMichelangelo(ControlloreLucio lucio)
        {
            if (michelangelo == null) return;
            var punto = michelangelo.Posizione + michelangelo.transform.forward * 2f;
            Porta(lucio, punto, Imbardata(punto, michelangelo.Posizione));
        }

        static void VaiDaNerinaAsinelli(ControlloreLucio lucio)
        {
            if (nerinaAsinelli == null) return;
            var punto = nerinaAsinelli.Posizione + nerinaAsinelli.transform.forward * 1.5f;
            Porta(lucio, punto, Imbardata(punto, nerinaAsinelli.Posizione));
        }

        static void VaiAllaFugaAsinelli(ControlloreLucio lucio)
        {
            if (fugaAsinelli == null) return;
            Porta(lucio, fugaAsinelli.Posizione);
        }

        static void VaiDaNerinaFinaleAsinelli(float t, ControlloreLucio lucio)
        {
            if (nerinaAsinelli != null && !s.DaNerinaFinaleAsinelli)
            {
                s.DaNerinaFinaleAsinelli = true;
                var punto = nerinaAsinelli.Posizione + nerinaAsinelli.transform.forward * 1.5f;
                Porta(lucio, punto, Imbardata(punto, nerinaAsinelli.Posizione));
            }
            if (!regista.InCorso) PremiE(t);
        }

        static bool SpegniLanterneDiRonda(float t)
        {
            var spente = 0;
            foreach (var lanterna in LanternaRonda.Attive.ToArray())
            {
                if (lanterna == null || !lanterna.Accesa) continue;
                if (lanterna.Spegni(TipoSpegnimento.AMano, lanterna.Posizione + Vector3.down) != EsitoSpegnimento.Spenta) continue;
                spente++;
            }
            righe.Add(string.Format(CultureInfo.InvariantCulture, "t {0:0.00} lanterne di ronda spente: {1}", t, spente));
            return spente > 0;
        }

        /// <summary>E salta le battute della missione 4; a Nerina E fa partire il dialogo giusto.</summary>
        static void GuidaDialogoAsinelli(float t, GestoreMissione gestore)
        {
            if (regista == null) return;
            if (!regista.InCorso)
            {
                if (gestore.IndiceObiettivo is IndiceParlaAttrezzi or IndiceParlaFinaleAsinelli) PremiE(t);
                return;
            }
            var corrente = regista.Corrente;
            if (!corrente.HasValue) return;
            if (corrente.Value.Scelte.Count > 0) premiUno = true;
            else PremiE(t);
        }

    }
}
